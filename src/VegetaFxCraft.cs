using System;
using System.Collections.Generic;
using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Vfx.Utilities;
using VegetaMod.VegetaCode.Characters;
using VegetaMod.VegetaCode.Cards;

namespace VegetaMod.VegetaCode.Presentation
{
    // Vegeta's effect craft: the texture painters, the sound player, target picking, the punch / burst / spark pieces and the sprite
    // breathing / freeze / throw moves, written around a few shared steps: one pixel rasteriser driven by a per-pixel function, one
    // enemy ranking pass, one "new holder" / "new tween" / "tween a property" / "grow then fade" set.
    public static class VegetaFxCraft
    {
        private const Tween.TransitionType Sine = Tween.TransitionType.Sine;
        private const Tween.TransitionType Quad = Tween.TransitionType.Quad;
        private const Tween.TransitionType Expo = Tween.TransitionType.Expo;
        private const Tween.TransitionType Back = Tween.TransitionType.Back;
        private const Tween.EaseType In = Tween.EaseType.In;
        private const Tween.EaseType Out = Tween.EaseType.Out;
        private const Tween.EaseType InOut = Tween.EaseType.InOut;

        // ================================================================ shared steps

        private static float Sign(bool flipped)
        {
            return flipped ? -1f : 1f;
        }

        private static Vector2 Square(float v)
        {
            return new Vector2(v, v);
        }

        private static bool Usable(GodotObject o)
        {
            return o != null && GodotObject.IsInstanceValid(o);
        }

        private static void Report(string what, Exception ex)
        {
            GD.PrintErr("[Vegeta][Vfx] " + what + " failed: " + ex.Message);
        }

        // an empty, named, layered node hung under `parent`
        private static Node2D Holder(Node parent, string name, int z)
        {
            Node2D h = new Node2D();
            h.Name = name;
            h.ZIndex = z;
            parent.AddChild(h);
            return h;
        }

        // keeps the tween running through hit-stop
        private static Tween Unpaused(Tween t)
        {
            t.SetPauseMode(Tween.TweenPauseMode.Process);
            return t;
        }

        // a tween on `owner` whose steps run side by side, through hit-stop
        private static Tween Side(Node owner)
        {
            Tween t = owner.CreateTween();
            t.SetParallel(true);
            return Unpaused(t);
        }

        private static void Ease(PropertyTweener step, Tween.TransitionType trans, Tween.EaseType ease)
        {
            step.SetTrans(trans);
            step.SetEase(ease);
        }

        private static void Prop(Tween t, GodotObject target, string path, Variant to, double secs, Tween.TransitionType trans, Tween.EaseType ease)
        {
            Ease(t.TweenProperty(target, path, to, secs), trans, ease);
        }

        private static void FadeOut(Tween t, GodotObject target, double secs)
        {
            Prop(t, target, "modulate:a", 0f, secs, Sine, In);
        }

        // grow `growPath` (eased out) and fade the alpha to nothing (sine, eased in) side by side
        private static void GrowFade(Tween t, GodotObject target, string growPath, Variant growTo, double growSecs, Tween.TransitionType growTrans, double fadeSecs)
        {
            Prop(t, target, growPath, growTo, growSecs, growTrans, Out);
            FadeOut(t, target, fadeSecs);
        }

        private static void FreeAfter(Node node, double seconds)
        {
            SceneTree tree = node.GetTree();
            if (tree == null)
            {
                return;
            }
            SceneTreeTimer timer = tree.CreateTimer(seconds, true, false, false);
            timer.Timeout += delegate { VegetaFxKit.FreeLater(node); };
        }

        private static Sprite2D Bare(Texture2D tex)
        {
            Sprite2D s = new Sprite2D();
            s.Texture = tex;
            s.Centered = true;
            return s;
        }

        private static void Settle(Sprite2D s, Vector2 pos, Vector2 scale)
        {
            s.Position = pos;
            s.Scale = scale;
        }

        // ================================================================ pixels

        // paints width x height, row by row, left to right, asking `pixel` for each colour
        private static ImageTexture Rasterize(int width, int height, Func<int, int, Color> pixel)
        {
            Image img = Image.CreateEmpty(width, height, false, Image.Format.Rgba8);
            int total = (width > 0 && height > 0) ? width * height : 0;
            for (int n = 0; n < total; n++)
            {
                int col = n % width;
                int row = n / width;
                img.SetPixel(col, row, pixel(col, row));
            }
            return ImageTexture.CreateFromImage(img);
        }

        // n values of ((k + shift) - centre) / span, k = 0 .. n-1 (folded: the distance |..| / span); all 0 when `flat`
        private static float[] Table(int n, float shift, float centre, float span, bool folded, bool flat)
        {
            float[] v = new float[Math.Max(n, 0)];
            if (flat)
            {
                return v;
            }
            for (int k = v.Length - 1; k >= 0; k--)
            {
                float off = k + shift - centre;
                v[k] = (folded ? Math.Abs(off) : off) / span;
            }
            return v;
        }

        // each column's / row's offset from the centre, -1 .. 1 (pixel centres)
        private static float[] Centred(int size)
        {
            float half = size * 0.5f;
            return Table(size, 0.5f, half, half, false, false);
        }

        // 0 .. 1 across n steps (all 0 when n <= 1)
        private static float[] Ramp(int n)
        {
            return Table(n, 0f, 0f, n - 1, false, n <= 1);
        }

        // distance of each row from the middle row, 0 middle .. 1 top / bottom
        private static float[] Edges(int rows)
        {
            float mid = (rows - 1) * 0.5f;
            return Table(rows, 0f, mid, mid, true, rows <= 1);
        }

        public static ImageTexture PaintRound(int size, int kindValue, Color inner, Color outer, float a, float b, float c)
        {
            VegetaFxKit.Paint kind = (VegetaFxKit.Paint)kindValue;   // an int: the caller is VegetaFxKit itself
            float[] axis = Centred(size);
            bool hollow = kind == VegetaFxKit.Paint.Crescent;
            return Rasterize(size, size, delegate(int col, int row)
            {
                float dx = axis[col];
                float dy = axis[row];
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                if (d >= 1f || (hollow && d < 0.02f))
                {
                    return new Color(0f, 0f, 0f, 0f);
                }
                return VegetaFxKit.Shade(kind, d, dx, dy, inner, outer, a, b, c);
            });
        }

        private static Color ShardPixel(Color inner, Color outer, float along, float edge)
        {
            Color px = inner.Lerp(outer, along);
            float body = Mathf.Pow(Mathf.Clamp(1f - along, 0f, 1f), 0.6f) - edge * 0.9f;
            px.A = Mathf.Pow(Mathf.Clamp(body, 0f, 1f), 1.4f);
            return px;
        }

        public static ImageTexture ShardTexture(int width, int height, Color inner, Color outer)
        {
            float[] along = Ramp(width);
            float[] edge = Edges(height);
            return Rasterize(width, height, delegate(int col, int row) { return ShardPixel(inner, outer, along[col], edge[row]); });
        }

        public static ImageTexture SizeCurve(int kindValue)
        {
            VegetaFxBursts.Life kind = (VegetaFxBursts.Life)kindValue;
            float[] life = Ramp(64);
            return Rasterize(64, 1, delegate(int col, int row)
            {
                float v = VegetaFxBursts.SizeAt(kind, life[col]);
                return new Color(v, v, v, 1f);
            });
        }

        public static ImageTexture ColourCurve(int kindValue, Color from, Color to)
        {
            VegetaFxBursts.Life kind = (VegetaFxBursts.Life)kindValue;
            float[] life = Ramp(64);
            return Rasterize(64, 1, delegate(int col, int row)
            {
                Color px = from.Lerp(to, Mathf.Pow(life[col], 0.7f));
                px.A = VegetaFxBursts.AlphaAt(kind, life[col]);
                return px;
            });
        }

        // ================================================================ sound

        private static readonly Dictionary<string, AudioStream> Clips = new Dictionary<string, AudioStream>();

        private static AudioStream Known(string path)
        {
            AudioStream clip;
            Clips.TryGetValue(path, out clip);
            return clip;
        }

        private static AudioStream Keep(string path, AudioStream clip)
        {
            Clips[path] = clip;
            return clip;
        }

        public static AudioStream Sound(string path)
        {
            AudioStream known = Known(path);
            if (known != null)
            {
                return known;
            }
            return ResourceLoader.Exists(path, "") ? Keep(path, ResourceLoader.Load<AudioStream>(path, null, ResourceLoader.CacheMode.Reuse)) : null;
        }

        private static AudioStreamPlayer2D NewSpeaker(Node root, string name, float db)
        {
            AudioStreamPlayer2D p = new AudioStreamPlayer2D();
            p.Bus = "SFX";
            p.Attenuation = 0f;
            p.MaxDistance = 100000f;
            p.Name = name;
            p.VolumeDb = db;
            root.AddChild(p);
            return p;
        }

        private static void Voice(AudioStreamPlayer2D speaker, AudioStream clip, float db, bool wobble)
        {
            speaker.Stream = clip;
            speaker.VolumeDb = db;
            speaker.PitchScale = wobble ? (float)GD.RandRange(0.97, 1.03) : 1f;
            speaker.Play();
        }

        public static void Play(Node visualsRoot, string playerName, string path, float volumeDb, bool varyPitch)
        {
            AudioStream clip = Sound(path);
            if (clip == null)
            {
                return;
            }
            AudioStreamPlayer2D speaker = visualsRoot.GetNodeOrNull<AudioStreamPlayer2D>(playerName) ?? NewSpeaker(visualsRoot, playerName, volumeDb);
            Voice(speaker, clip, volumeDb, varyPitch);
        }

        // ================================================================ targets

        // ranks the enemies by their distance from `me` (wider is better when `far`, else narrower), over all of them and
        // over those in front of him; -1 when none qualifies
        private static void Rank(List<Creature> foes, NCreature me, float facing, bool far, out int front, out int overall, out float frontX, out float overallX)
        {
            front = -1;
            overall = -1;
            frontX = 0f;
            overallX = 0f;
            float frontBest = float.MinValue;
            float overallBest = float.MinValue;
            float myX = me.GlobalPosition.X;
            for (int k = 0; k < foes.Count; k++)
            {
                NCreature n = VegetaFxKit.NodeOf(foes[k]);
                if (n == null)
                {
                    continue;
                }
                float at = n.GlobalPosition.X;
                float off = at - myX;
                float score = far ? Math.Abs(off) : -Math.Abs(off);
                if (score > overallBest)
                {
                    overallBest = score;
                    overall = k;
                    overallX = at;
                }
                if (score > frontBest && off * facing >= 0f)
                {
                    frontBest = score;
                    front = k;
                    frontX = at;
                }
            }
        }

        private static bool AimsOne(CardPlay play)
        {
            return (int)play.Card.TargetType != 3;
        }

        private static Creature Closest(Player player, List<Creature> foes)
        {
            if (foes.Count == 0)
            {
                return null;
            }
            NCreature me = VegetaFxKit.NodeOf(player.Creature);
            if (me == null)
            {
                return foes[0];
            }
            Sprite2D model = VegetaFxKit.ModelOf(me);
            int front, overall;
            float unusedA, unusedB;
            Rank(foes, me, Sign(model != null && model.FlipH), false, out front, out overall, out unusedA, out unusedB);
            return foes[front >= 0 ? front : Math.Max(overall, 0)];
        }

        public static Creature MainTarget(Player player, CardPlay cardPlay)
        {
            ICombatState combat = VegetaFxKit.CombatOf(player);
            if (combat == null)
            {
                return null;
            }
            Creature chosen = cardPlay.Target;
            bool keep = AimsOne(cardPlay) && VegetaFxKit.Alive(chosen) && VegetaFxKit.IsHittable(combat, chosen);
            return keep ? chosen : Closest(player, VegetaFxKit.LivingEnemies(combat));
        }

        public static bool FarthestEnemyX(Player player, Sprite2D model, out float x)
        {
            x = 0f;
            ICombatState combat = VegetaFxKit.CombatOf(player);
            NCreature me = combat == null ? null : VegetaFxKit.NodeOf(player.Creature);
            if (me == null)
            {
                return false;
            }
            float facing = Sign(model.FlipH);
            int front, overall;
            float frontX, overallX;
            Rank(VegetaFxKit.LivingEnemies(combat), me, facing, true, out front, out overall, out frontX, out overallX);
            if (front < 0 && overall < 0)
            {
                return false;
            }
            x = front >= 0 ? frontX : overallX;
            return true;
        }

        // ================================================================ punches

        private static void Shake(NGame game, ShakeStrength strength, ShakeDuration duration, bool stop)
        {
            if (game == null)
            {
                return;
            }
            game.ScreenShake(strength, duration, -1f);
            if (stop)
            {
                game.DoHitStop(strength, duration);
            }
        }

        public static void Feedback(ShakeStrength strength, ShakeDuration duration, bool hitStop)
        {
            try
            {
                Shake(NGame.Instance, strength, duration, hitStop);
            }
            catch (Exception ex)
            {
                Report("impact feedback", ex);
            }
        }

        // one wind streak lane (-1 above, 0 middle, 1 below)
        private static void WindLane(Node2D holder, GradientTexture2D tex, int lane, float dir)
        {
            bool middle = lane == 0;
            Sprite2D s = Bare(tex);
            s.Offset = new Vector2(64f, 0f);
            s.Position = new Vector2(0f, lane * 13f);
            s.Scale = new Vector2(0.1f * dir, 0.3f);
            s.Modulate = new Color(1f, 1f, 1f, middle ? 0.9f : 0.45f);
            s.Material = VegetaFxKit.Additive();
            holder.AddChild(s);
            Tween t = Side(s);
            Prop(t, s, "scale:x", 1.5f * (middle ? 1f : 0.7f) * dir, 0.09, Quad, Out);
            Ease(t.TweenProperty(s, "modulate:a", 0f, 0.14).SetDelay(0.05), Sine, In);
        }

        public static void WindStreak(Node2D anchor, Sprite2D model, float dir)
        {
            try
            {
                Node2D holder = Holder(anchor, "VegetaPunchWind", 23);
                Vector2 start = model.GlobalPosition + new Vector2(54f * dir, -72f);
                holder.GlobalPosition = start;
                GradientTexture2D tex = VegetaFxKit.StreakTexture();
                for (int lane = -1; lane <= 1; lane++)
                {
                    WindLane(holder, tex, lane, dir);
                }
                Prop(Unpaused(holder.CreateTween()), holder, "global_position", start + new Vector2(210f * dir, 0f), 0.13, Quad, Out);
                FreeAfter(holder, 0.3);
            }
            catch (Exception __caught1) { VegetaMod.VegetaCode.Characters.VegetaLog.Caught(__caught1, "VegetaFxCraft");
            }
        }

        private static Node2D HitVisuals(Creature enemy)
        {
            if (enemy == null || enemy.CurrentHp <= 0)
            {
                return null;
            }
            NCreature node = VegetaFxKit.NodeOf(enemy);
            return node != null ? node.Visuals : null;
        }

        private static void HitFlash(Node2D holder)
        {
            Sprite2D flash = VegetaFxKit.WhiteGlowSprite(0f);
            flash.Scale = Square(0.45f);
            flash.Modulate = new Color(1f, 1f, 1f, 0f);
            holder.AddChild(flash);
            Tween t = Side(flash);
            Prop(t, flash, "scale", Square(1.45f), 0.1, Quad, Out);
            Prop(t, flash, "modulate:a", 1f, 0.04, Sine, Out);
            FadeOut(t.Chain(), flash, 0.14);
        }

        private static void HitRing(Node2D holder)
        {
            Sprite2D ring = VegetaFxKit.RingSprite(new Color(1f, 0.95f, 0.82f, 0.5f));
            ring.Scale = Square(0.25f);
            holder.AddChild(ring);
            GrowFade(Side(ring), ring, "scale", Square(2.5f), 0.12, Expo, 0.16);
        }

        // one crossing streak (-1 tilted up, 0 level, 1 tilted down)
        private static void HitLane(Node2D holder, GradientTexture2D tex, int lane)
        {
            Sprite2D s = Bare(tex);
            s.Material = VegetaFxKit.Additive();
            s.Rotation = lane * 0.4f;
            s.Scale = new Vector2(0.2f, 0.18f);
            s.Modulate = new Color(1f, 1f, 1f, 0.9f);
            holder.AddChild(s);
            GrowFade(Side(s), s, "scale:x", 1f, 0.14, Quad, 0.2);
        }

        public static void Impact(Creature enemy)
        {
            try
            {
                Node2D visuals = HitVisuals(enemy);
                if (visuals == null)
                {
                    return;
                }
                Sprite2D model = visuals.GetNodeOrNull<Sprite2D>("StaticModel");
                Node2D holder = Holder(visuals, "VegetaMeleeImpactFx", 33);
                holder.GlobalPosition = (model != null ? model.GlobalPosition : visuals.GlobalPosition) + new Vector2(0f, -40f);
                HitFlash(holder);
                HitRing(holder);
                GradientTexture2D tex = VegetaFxKit.StreakTexture();
                for (int lane = -1; lane <= 1; lane++)
                {
                    HitLane(holder, tex, lane);
                }
                FreeAfter(holder, 0.5);
            }
            catch (Exception __caught2) { VegetaMod.VegetaCode.Characters.VegetaLog.Caught(__caught2, "VegetaFxCraft");
            }
        }

        // ================================================================ bursts

        // the motes' cone and speed travel as (from, to) pairs; their sizes span 0.9 .. 1.8 x `size`
        private static void AddMotes(Node2D holder, Color core, Color ki, int amount, float life, Vector2 speed, float size, Vector2 cone, float gravityY)
        {
            Vector2 fall = new Vector2(0f, gravityY);
            float least = size * 0.9f;
            float most = size * 1.8f;
            holder.AddChild(VegetaFxBursts.Burst(VegetaFxKit.Dot(), core, ki, amount, life, speed.X, speed.Y, least, most, cone.X, cone.Y, fall, 0f));
        }

        public static void KiMotes(Node2D holder, int amount, float size, Color core, Color ki, float baseAngle, float halfSpread, float speedMin, float speedMax, float life, float gravityY)
        {
            Vector2 cone = new Vector2(baseAngle, halfSpread);
            Vector2 speed = new Vector2(speedMin, speedMax);
            AddMotes(holder, core, ki, amount, life, speed, size, cone, gravityY);
        }

        public static void RadialBurst(Node2D anchor, Vector2 world, float maxScale, float duration)
        {
            Node2D burst = Holder(anchor, "VegetaRadialBurst", 31);
            burst.GlobalPosition = world;
            Sprite2D glow = VegetaFxKit.BlueGlowSprite(0.95f, 0f);
            glow.Scale = Square(0.4f);
            burst.AddChild(glow);
            Tween t = Side(burst);
            GrowFade(t, glow, "scale", Square(maxScale), duration, Back, duration);
            t.Chain().TweenCallback(Callable.From(new Action(delegate { VegetaFxKit.FreeLater(burst); })));
        }

        private static float FanPoint(int i, int count)
        {
            return count <= 1 ? 0.5f : (float)i / (count - 1);
        }

        private static float Jitter()
        {
            return (GD.Randf() - 0.5f) * 0.18f;
        }

        private static void Spark(Node2D holder, Texture2D tex, Color tint, float angle, float speed, float size, float life)
        {
            Vector2 heading = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle) * 0.78f);
            Sprite2D s = VegetaFxBursts.Glowing(tex, tint, new Vector2(size, size * 0.8f), 1, angle);
            holder.AddChild(s);
            VegetaFxBursts.FlyAndFade(s, heading * speed, life);
        }

        public static void KiSparks(Node2D holder, int count, float scale, Color core, float baseAngle, float halfSpread, float minSpeed, float maxSpeed, float life)
        {
            ImageTexture tex = VegetaFxKit.KiShard();
            Color tint = new Color(core.R, core.G, core.B, 1f);
            for (int i = 0; i < count; i++)
            {
                float angle = baseAngle + Mathf.Lerp(-halfSpread, halfSpread, FanPoint(i, count)) + Jitter();
                float speed = Mathf.Lerp(minSpeed, maxSpeed, GD.Randf());
                float size = scale * Mathf.Lerp(0.7f, 1.25f, GD.Randf());
                Spark(holder, tex, tint, angle, speed, size, life);
            }
        }

        // ================================================================ sprite motion

        private static bool Busy(ulong id)
        {
            Tween acting;
            return VegetaFxMotion.Acting.TryGetValue(id, out acting) && GodotObject.IsInstanceValid(acting) && acting.IsRunning();
        }

        // half a breath: rise / sink to `y` while the size eases to `size`
        private static void Swing(Tween t, Sprite2D s, float y, Vector2 size, double secs)
        {
            Prop(t, s, "position:y", y, secs, Sine, InOut);
            Prop(t.Parallel(), s, "scale", size, secs, Sine, InOut);
        }

        private static Tween BreathLoop(Sprite2D s, Vector2 rest, Vector2 restScale, float grow, float lift, float half)
        {
            Tween t = s.CreateTween();
            t.SetLoops(0);
            Unpaused(t);
            Swing(t, s, rest.Y - lift, restScale * grow, half);
            Swing(t, s, rest.Y, restScale, half);
            return t;
        }

        public static void Breathe(Sprite2D s, Vector2 rest, Vector2 restScale, float grow, float lift, float half)
        {
            if (!Usable(s))
            {
                return;
            }
            ulong id = s.GetInstanceId();
            if (Busy(id))
            {
                return;
            }
            VegetaFxMotion.Kill(VegetaFxMotion.Idling, id);
            Settle(s, rest, restScale);
            try
            {
                VegetaFxMotion.Idling[id] = BreathLoop(s, rest, restScale, grow, lift, half);
            }
            catch (Exception __caught3) { VegetaMod.VegetaCode.Characters.VegetaLog.Caught(__caught3, "VegetaFxCraft");
            }
        }

        public static void Freeze(Sprite2D s, Vector2 rest, Vector2 restScale)
        {
            if (!Usable(s))
            {
                return;
            }
            VegetaFxMotion.StopBreathing(s);
            ulong id = s.GetInstanceId();
            VegetaFxMotion.Kill(VegetaFxMotion.Acting, id);
            VegetaFxMotion.Acting.Remove(id);
            VegetaFxKit.FreeLater(s.GetNodeOrNull<Sprite2D>("VegetaPoseCrossfade"));
            Settle(s, rest, restScale);
        }

        private static void ThrowPose(Sprite2D s)
        {
            Texture2D tex = ResourceLoader.Load<Texture2D>(VegetaGreatApeBeamPoses.ThrowPoseFor(s), null, ResourceLoader.CacheMode.Reuse);
            if (tex != null && GodotObject.IsInstanceValid(s))
            {
                VegetaFxMotion.Crossfade(s, tex, 0.1f);
            }
        }

        // lean back, (swap to the throw pose), lunge, settle
        private static void ThrowSteps(Sprite2D s, Vector2 rest, float f)
        {
            Vector2[] marks = { rest + new Vector2(-14f * f, 0f), rest + new Vector2(30f * f, 0f), rest };
            Tween t = s.CreateTween();
            t.SetParallel(false);
            for (int k = 0; k < marks.Length; k++)
            {
                bool lunge = k == 1;
                Prop(t, s, "position", marks[k], lunge ? 0.09 : (k == 0 ? 0.18 : 0.34), lunge ? Back : Sine, Out);
                if (k == 0)
                {
                    t.TweenCallback(Callable.From(new Action(delegate { ThrowPose(s); })));
                }
            }
        }

        public static void ThrowMotion(Creature creature, Sprite2D s)
        {
            try
            {
                if (creature == null || !GodotObject.IsInstanceValid(s))
                {
                    return;
                }
                ThrowSteps(s, VegetaFormVisuals.GetRestTransform(creature).Item1, Sign(s.FlipH));
            }
            catch (Exception ex)
            {
                Report("Final Flash throw motion", ex);
            }
        }
    }
}
