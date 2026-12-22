using System;
using System.Collections.Generic;
using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Vfx;
using MegaCrit.Sts2.Core.Nodes.Vfx.Utilities;
using VegetaMod.VegetaCode.Cards;
using VegetaMod.VegetaCode.Presentation;

namespace VegetaMod.VegetaCode.Monsters.Cell
{
    // The Cell redesign's new effects.
    public static class VegetaCellMoveEffects
    {
        private static GradientTexture2D s_glow;
        private static GradientTexture2D s_ring;

        // the inflation state, so Explode can stop it (one Cell at a time)
        private static Tween s_pulse;
        private static Sprite2D s_heat;

        // ------------------------------------------------------------ shared pieces
        private static Node Layer()
        {
            NCombatRoom room = NCombatRoom.Instance;
            return room == null ? null : room.CombatVfxContainer;
        }

        private static NCreature NodeOf(Creature c)
        {
            NCombatRoom room = NCombatRoom.Instance;
            return room == null || c == null ? null : room.GetCreatureNode(c);
        }

        private static GradientTexture2D Radial(float[] offsets, Color[] colors)
        {
            Gradient g = new Gradient();
            g.Offsets = offsets;
            g.Colors = colors;
            GradientTexture2D t = new GradientTexture2D();
            t.Gradient = g;
            t.Fill = GradientTexture2D.FillEnum.Radial;
            t.FillFrom = new Vector2(0.5f, 0.5f);
            t.FillTo = new Vector2(1f, 0.5f);
            t.Width = 256;
            t.Height = 256;
            return t;
        }

        private static float[] Stops(float a, float b, float c, float d, int count)
        {
            float[] o = new float[count];
            o[0] = a; o[1] = b;
            if (count > 2) { o[2] = c; }
            if (count > 3) { o[3] = d; }
            return o;
        }

        private static GradientTexture2D GlowTex()
        {
            if (s_glow == null || !GodotObject.IsInstanceValid(s_glow)) { s_glow = Radial(Stops(0f, 1f, 0f, 0f, 2), new Color[] { new Color(1f, 1f, 1f, 1f), new Color(1f, 1f, 1f, 0f) }); }
            return s_glow;
        }

        private static GradientTexture2D RingTex()
        {
            if (s_ring == null || !GodotObject.IsInstanceValid(s_ring))
            {
                s_ring = Radial(Stops(0f, 0.62f, 0.8f, 1f, 4),
                    new Color[] { new Color(1f, 1f, 1f, 0f), new Color(1f, 0.8f, 0.4f, 0f), new Color(1f, 0.95f, 0.8f, 1f), new Color(1f, 0.5f, 0.1f, 0f) });
            }
            return s_ring;
        }

        // one shared additive material
        private static CanvasItemMaterial s_additive;

        private static CanvasItemMaterial Additive()
        {
            if (s_additive == null) { s_additive = new CanvasItemMaterial(); s_additive.BlendMode = CanvasItemMaterial.BlendModeEnum.Add; }
            return s_additive;
        }

        private static Sprite2D Glow(Node layer, Vector2 at, float scale, Color col, int z)
        {
            Sprite2D g = new Sprite2D();
            g.Texture = GlowTex();
            g.Material = Additive();
            g.Modulate = col;
            g.Scale = new Vector2(scale, scale);
            g.ZIndex = z;
            layer.AddChildSafely(g);
            g.GlobalPosition = at;
            return g;
        }

        // a point on Cell's standing picture (centred, 1086 x 1448), as a screen position
        private static Vector2 OnBody(Sprite2D s, float x, float y)
        {
            Vector2 local = new Vector2(s.FlipH ? -x : x, y) + s.Offset;
            return s.ToGlobal(local);
        }

        private static Vector2 BodyCenter(Creature c)
        {
            NCreature n = NodeOf(c);
            return n == null ? Vector2.Zero : n.VfxSpawnPosition;
        }

        private static void FreeAfter(Tween t, Node n)
        {
            t.TweenCallback(Callable.From(new Action(n.QueueFreeSafely)));
        }

        // white flash on a sprite: x3 for 0.1 s back to white
        private static void HitFlash(Sprite2D s)
        {
            if (s == null) { return; }
            s.Modulate = new Color(3f, 3f, 3f, s.Modulate.A);
            Tween t = s.CreateTween();
            t.TweenProperty(s, "modulate", new Color(1f, 1f, 1f, s.Modulate.A), 0.1);
        }

        // a full-screen colour flash that never takes clicks
        private static void ScreenFlash(Node layer, Color col, float rise, float hold, float fall)
        {
            ColorRect r = new ColorRect();
            r.Color = new Color(col.R, col.G, col.B, 0f);
            r.MouseFilter = Control.MouseFilterEnum.Ignore;
            r.ZIndex = 100;
            layer.AddChildSafely(r);
            r.GlobalPosition = new Vector2(-2000f, -2000f);
            r.Size = new Vector2(8000f, 8000f);
            Tween t = r.CreateTween();
            if (rise > 0f) { t.TweenProperty(r, "color:a", col.A, rise).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out); }
            else { r.Color = col; }
            if (hold > 0f) { t.TweenInterval(hold); }
            t.TweenProperty(r, "color:a", 0f, fall).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
            FreeAfter(t, r);
        }

        // ------------------------------------------------------------ Tail Drain
        public static void TailDrain(Creature boss, Creature from)
        {
            try
            {
                Node layer = Layer();
                Sprite2D s = VegetaCellStage.ModelSprite(boss);
                if (layer == null || s == null || NodeOf(from) == null) { return; }
                Vector2 a = BodyCenter(from), b = BodyCenter(boss);
                Vector2 ctrl = (a + b) / 2f + new Vector2(0f, -240f);
                for (int i = 0; i < 8; i++)
                {
                    int k = i;
                    Sprite2D orb = Glow(layer, a, 0.22f, new Color(1f, 0.3f, 0.3f, 0f), 30);
                    Tween t = orb.CreateTween();
                    t.TweenInterval(0.05f * k);
                    t.TweenMethod(Callable.From<float>(delegate (float u)
                    {
                        if (!GodotObject.IsInstanceValid(orb)) { return; }
                        Vector2 p = a.Lerp(ctrl, u).Lerp(ctrl.Lerp(b, u), u);
                        orb.GlobalPosition = p + new Vector2(0f, (float)Math.Sin(u * Math.PI * 2.0 + k) * 16f);
                        float sc = 0.22f - 0.08f * u;
                        orb.Scale = new Vector2(sc, sc);
                        Color c = new Color(1f, 0.3f, 0.3f).Lerp(new Color(0.4f, 1f, 0.45f), u);
                        orb.Modulate = new Color(c.R, c.G, c.B, u < 1f ? 1f : 0f);
                    }), 0f, 1f, 0.5);
                    FreeAfter(t, orb);
                }
                // green pulse when the orbs arrive (0.5 s after the first one left)
                Sprite2D aura = Glow(layer, b, 3.8f, new Color(0.3f, 1f, 0.35f, 0f), -1);
                Tween at = aura.CreateTween();
                at.TweenInterval(0.5f);
                at.TweenProperty(aura, "modulate:a", 0.55f, 0.2);
                at.TweenProperty(aura, "modulate:a", 0f, 0.2);
                FreeAfter(at, aura);
                Tween st = s.CreateTween();
                st.TweenInterval(0.5f);
                st.TweenProperty(s, "modulate", new Color(0.75f, 1.45f, 0.75f), 0.2);
                st.TweenProperty(s, "modulate", Colors.White, 0.2);
            }
            catch (Exception ex) { GD.PrintErr("[Vegeta][Cell] Tail Drain fx failed: " + ex.Message); }
        }

        // ------------------------------------------------------------ Solar Flare
        public static void SolarFlare(Creature boss)
        {
            try
            {
                Node layer = Layer();
                Sprite2D s = VegetaCellStage.ModelSprite(boss);
                if (layer == null || s == null) { return; }
                Sprite2D g = Glow(layer, OnBody(s, -20f, -500f), 0.25f, new Color(1f, 1f, 0.92f, 1f), 40);
                Tween t = g.CreateTween();
                t.SetParallel(true);
                t.TweenProperty(g, "scale", new Vector2(3.25f, 3.25f), 0.35).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
                t.TweenProperty(g, "modulate:a", 0f, 0.55).SetDelay(0.35);
                t.Chain();
                FreeAfter(t, g);
                ScreenFlash(layer, new Color(1f, 1f, 1f, 0.85f), 0.15f, 0f, 0.65f);
            }
            catch (Exception ex) { GD.PrintErr("[Vegeta][Cell] Solar Flare fx failed: " + ex.Message); }
        }

        // ------------------------------------------------------------ Self-Destruct His real sprite is hidden and a stand-in with
        // the inflated picture takes its place: feet on the same spot, 0.72 of his standing height, growing to 1.06x (turn 1) and
        // 1.16x (turn 2) with a hot pulse.
        private const string FatArt = "res://Vegeta/Images/Cell/cell_self_destruct.png";
        private const float FatHeight = 0.72f;
        private static Sprite2D s_fat;
        private static Vector2 s_fatBase = Vector2.Zero;

        public static void Inflate(Creature boss, int stage)
        {
            try
            {
                Node layer = Layer();
                Node2D root = VegetaCellStage.ModelRoot(boss);
                Sprite2D s = VegetaCellStage.ModelSprite(boss);
                Texture2D fatTex = Load(FatArt);
                if (layer == null || root == null || s == null || fatTex == null) { return; }
                if (s_fat == null || !GodotObject.IsInstanceValid(s_fat))
                {
                    // his standing picture's feet, in the model root's space (the sprite is centred)
                    float standH = (s.Texture == null ? 1448f : s.Texture.GetHeight()) * Math.Abs(s.Scale.Y);
                    Vector2 center = s.Position + VegetaCellSemiMoves.RestOffset(s) * s.Scale;
                    float k = standH * FatHeight / fatTex.GetHeight();
                    s_fatBase = new Vector2(k, k);
                    s_fat = new Sprite2D();
                    s_fat.Texture = fatTex;
                    s_fat.Centered = false;
                    s_fat.Offset = new Vector2(-fatTex.GetWidth() / 2f, -fatTex.GetHeight());   // origin = bottom middle, so it grows upward
                    s_fat.ZIndex = s.ZIndex;
                    s_fat.Scale = s_fatBase;
                    root.AddChild(s_fat);
                    s_fat.Position = new Vector2(center.X, center.Y + standH / 2f);
                    s.Visible = false;
                    ScreenFlash(layer, new Color(1f, 1f, 1f, 0.9f), 0f, 0f, 0.25f);
                }
                float grow = stage <= 1 ? 1.06f : 1.16f;
                Tween gt = s_fat.CreateTween();
                gt.TweenProperty(s_fat, "scale", s_fatBase * grow, 1.2).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
                // the hot pulse loops until Explode: 3 Hz orange, then 6 Hz red-white
                if (s_pulse != null && s_pulse.IsValid()) { s_pulse.Kill(); }
                float half = stage <= 1 ? 1f / 6f : 1f / 12f;
                Color hot = stage <= 1 ? new Color(1f, 0.72f, 0.5f) : new Color(1.35f, 0.85f, 0.7f);
                s_pulse = s_fat.CreateTween().SetLoops();
                s_pulse.TweenProperty(s_fat, "modulate", hot, half).SetTrans(Tween.TransitionType.Sine);
                s_pulse.TweenProperty(s_fat, "modulate", Colors.White.Lerp(hot, 0.35f), half).SetTrans(Tween.TransitionType.Sine);
                if (s_heat == null || !GodotObject.IsInstanceValid(s_heat))
                {
                    s_heat = Glow(layer, BodyCenter(boss), 2.8f, new Color(1f, 0.55f, 0.15f, 0f), -1);
                }
                float size = stage <= 1 ? 4.4f : 6.2f;
                Tween ht = s_heat.CreateTween();
                ht.SetParallel(true);
                ht.TweenProperty(s_heat, "scale", new Vector2(size, size), 1.2).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
                ht.TweenProperty(s_heat, "modulate:a", stage <= 1 ? 0.5f : 0.6f, 1.2);
            }
            catch (Exception ex) { GD.PrintErr("[Vegeta][Cell] Self-Destruct inflate fx failed: " + ex.Message); }
        }

        public static void Explode(Creature boss)
        {
            try
            {
                Node layer = Layer();
                Sprite2D s = VegetaCellStage.ModelSprite(boss);
                if (s_pulse != null && s_pulse.IsValid()) { s_pulse.Kill(); }
                s_pulse = null;
                if (s_heat != null && GodotObject.IsInstanceValid(s_heat)) { s_heat.QueueFreeSafely(); }
                s_heat = null;
                if (s_fat != null && GodotObject.IsInstanceValid(s_fat)) { s_fat.QueueFreeSafely(); }
                s_fat = null;
                if (s != null) { s.Visible = false; }
                if (layer == null) { return; }
                Vector2 at = BodyCenter(boss);
                ScreenFlash(layer, new Color(1f, 1f, 1f, 1f), 0f, 0f, 0.6f);
                Sprite2D ring = new Sprite2D();
                ring.Texture = RingTex(); ring.Material = Additive(); ring.ZIndex = 45;
                ring.Modulate = new Color(1f, 1f, 1f, 0.8f); ring.Scale = new Vector2(0.4f, 0.4f);
                layer.AddChildSafely(ring);
                ring.GlobalPosition = at;
                Tween t = ring.CreateTween();
                t.SetParallel(true);
                t.TweenProperty(ring, "scale", new Vector2(9f, 9f), 0.6).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
                t.TweenProperty(ring, "modulate:a", 0f, 0.45).SetDelay(0.15);
                t.Chain();
                FreeAfter(t, ring);
                NGame game = NGame.Instance;
                if (game != null) { game.ScreenShake(ShakeStrength.Strong, ShakeDuration.Normal, 180f); }
            }
            catch (Exception ex) { GD.PrintErr("[Vegeta][Cell] Self-Destruct explosion fx failed: " + ex.Message); }
        }

        public static void Reform(Creature boss)
        {
            try
            {
                Node layer = Layer();
                Sprite2D s = VegetaCellStage.ModelSprite(boss);
                if (s_fat != null && GodotObject.IsInstanceValid(s_fat)) { s_fat.QueueFreeSafely(); }
                s_fat = null;
                if (s == null) { return; }
                s.Visible = true;
                s.Modulate = new Color(1f, 1f, 1f, 0f);
                Tween t = s.CreateTween();
                t.TweenProperty(s, "modulate:a", 1f, 0.6);
                if (layer == null) { return; }
                Sprite2D g = Glow(layer, BodyCenter(boss), 4.4f, new Color(0.3f, 1f, 0.4f, 0f), 30);
                Tween gt = g.CreateTween();
                gt.TweenProperty(g, "modulate:a", 0.7f, 0.3).SetTrans(Tween.TransitionType.Sine);
                gt.TweenProperty(g, "modulate:a", 0f, 0.3).SetTrans(Tween.TransitionType.Sine);
                FreeAfter(gt, g);
            }
            catch (Exception ex) { GD.PrintErr("[Vegeta][Cell] Self-Destruct reform fx failed: " + ex.Message); }
        }

        // ------------------------------------------------------------ Regeneration
        private static readonly Vector2[] CrossAt = { new Vector2(-90f, -80f), new Vector2(80f, -140f), new Vector2(-40f, 40f), new Vector2(110f, 20f), new Vector2(-120f, -200f), new Vector2(20f, -260f) };

        public static void Regeneration(Creature boss)
        {
            try
            {
                Node layer = Layer();
                Sprite2D s = VegetaCellStage.ModelSprite(boss);
                if (layer == null || s == null) { return; }
                Vector2 c = BodyCenter(boss);
                Sprite2D g = Glow(layer, c, 4.4f, new Color(0.3f, 1f, 0.45f, 0f), -1);
                Tween gt = g.CreateTween();
                gt.TweenProperty(g, "modulate:a", 0.7f, 0.5).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.Out);
                gt.TweenProperty(g, "modulate:a", 0f, 0.5).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.In);
                FreeAfter(gt, g);
                Tween st = s.CreateTween();
                st.TweenProperty(s, "modulate", Colors.White.Lerp(new Color(0.8f, 1.35f, 0.85f), 0.8f), 0.5).SetTrans(Tween.TransitionType.Sine);
                st.TweenProperty(s, "modulate", Colors.White, 0.5).SetTrans(Tween.TransitionType.Sine);
                for (int i = 0; i < CrossAt.Length; i++)
                {
                    Node2D cross = Cross(layer, c + CrossAt[i], 2f * (16f + 4f * (i % 3)));
                    Vector2 from = cross.GlobalPosition;
                    Tween t = cross.CreateTween();
                    t.TweenInterval(0.05f * i);
                    t.TweenMethod(Callable.From<float>(delegate (float u)
                    {
                        if (!GodotObject.IsInstanceValid(cross)) { return; }
                        float e = 1f - (1f - u) * (1f - u);
                        cross.GlobalPosition = from + new Vector2(0f, -120f * e);
                        cross.Modulate = new Color(1f, 1f, 1f, (float)Math.Sin(u * Math.PI));
                    }), 0f, 1f, 0.9);
                    FreeAfter(t, cross);
                }
            }
            catch (Exception ex) { GD.PrintErr("[Vegeta][Cell] Regeneration fx failed: " + ex.Message); }
        }

        private static Node2D Cross(Node layer, Vector2 at, float size)
        {
            Node2D n = new Node2D();
            n.ZIndex = 41;
            n.Modulate = new Color(1f, 1f, 1f, 0f);
            Rect2[] bars = { new Rect2(-size * 0.5f, -size * 0.16f, size, size * 0.32f), new Rect2(-size * 0.16f, -size * 0.5f, size * 0.32f, size) };
            foreach (Rect2 r in bars)
            {
                Polygon2D p = new Polygon2D();
                p.Color = new Color(0.55f, 1f, 0.6f, 1f);
                p.Polygon = VegetaShapePool.Quad(r.Position, new Vector2(r.End.X, r.Position.Y), r.End, new Vector2(r.Position.X, r.End.Y));
                n.AddChild(p);
            }
            layer.AddChildSafely(n);
            n.GlobalPosition = at;
            return n;
        }

        // ------------------------------------------------------------ Solar Kamehameha pushed back Cell in his fire pose fires his
        // real Solar Kamehameha picture; each player's beam is the same picture mirrored and recoloured purple.
        private const string BeamArt = "res://Vegeta/Images/Cell/solar_kamehameha_beam.png";
        private const string ClashArt = "res://Vegeta/Images/Cell/solar_clash_beam_purple.png";
        private const string FireArt = "res://Vegeta/Images/Cell/cell_kame_fire.png";
        private const float ClashHeight = 1.9f;

        private static Texture2D Load(string path)
        {
            return ResourceLoader.Exists(path, "") ? ResourceLoader.Load<Texture2D>(path, null, ResourceLoader.CacheMode.Reuse) : null;
        }

        // the beam picture runs from its start (x 885, at the node) to its head (x 15) along -x; mirrored = negative x scale
        private static Sprite2D BeamSprite(Node layer, Texture2D tex, int z)
        {
            Sprite2D b = new Sprite2D();
            b.Texture = tex; b.Centered = false; b.Offset = new Vector2(-885f, -225f); b.ZIndex = z;
            layer.AddChildSafely(b);
            b.GlobalPosition = Vector2.Zero;
            return b;
        }

        private static void Stretch(Sprite2D b, Vector2 from, Vector2 to, bool mirrored, float height)
        {
            if (!GodotObject.IsInstanceValid(b)) { return; }
            float len = Math.Max(1f, from.DistanceTo(to));
            b.GlobalPosition = from;
            b.GlobalRotation = mirrored ? (to - from).Angle() : (from - to).Angle();
            b.GlobalScale = new Vector2((mirrored ? -1f : 1f) * len / 870f, height);
        }

        public static void PushBack(Creature boss, IEnumerable<Creature> players)
        {
            try
            {
                Node layer = Layer();
                Node2D root = VegetaCellStage.ModelRoot(boss);
                Sprite2D s = VegetaCellStage.ModelSprite(boss);
                Texture2D beamTex = Load(BeamArt), clashTex = Load(ClashArt), fire = Load(FireArt);
                if (layer == null || root == null || s == null || beamTex == null || clashTex == null || fire == null) { return; }
                List<Vector2> mouths = new List<Vector2>();
                foreach (Creature p in players) { if (p != null && p.IsAlive && NodeOf(p) != null) { mouths.Add(BodyCenter(p) + new Vector2(36f, -12f)); } }
                if (mouths.Count == 0) { return; }
                Vector2 mid = Vector2.Zero;
                foreach (Vector2 m in mouths) { mid += m; }
                mid /= mouths.Count;
                // fire pose for the whole clash, then back to standing
                Texture2D stand = VegetaCellSemiMoves.Standing(s);
                s.Texture = fire;
                Sprite2D body = new Sprite2D();
                body.Texture = fire; body.Centered = s.Centered; body.Offset = s.Offset; body.FlipH = s.FlipH; body.ZIndex = 26;
                layer.AddChildSafely(body);
                Vector2 home = root.Position;
                Sprite2D cellBeam = BeamSprite(layer, beamTex, 24);
                List<Sprite2D> ours = new List<Sprite2D>();
                foreach (Vector2 m in mouths) { ours.Add(BeamSprite(layer, clashTex, 24)); }
                Sprite2D clash = Glow(layer, mid, 1.1f, Colors.White, 27);
                bool flashed = false;
                Tween t = layer.CreateTween();
                t.TweenMethod(Callable.From<float>(delegate (float time)
                {
                    if (!GodotObject.IsInstanceValid(s) || !GodotObject.IsInstanceValid(root)) { return; }
                    float r = Mathf.Clamp((time - 1f) / 0.15f, 0f, 1f);
                    float back = Mathf.Clamp((time - 1.15f) / 0.25f, 0f, 1f);
                    float push = (1f - (1f - r) * (1f - r)) - back * back * (3f - 2f * back);
                    root.Position = home + new Vector2(60f * push, 0f);
                    if (GodotObject.IsInstanceValid(body))
                    {
                        body.GlobalPosition = s.GlobalPosition; body.GlobalScale = s.GlobalScale; body.GlobalRotation = s.GlobalRotation;
                        body.Modulate = s.Modulate;
                    }
                    Vector2 hands = OnBody(s, -181f, -19f);
                    Vector2 start = mid.Lerp(hands, 0.35f);
                    float u = Mathf.Clamp((time - 0.3f) / 0.7f, 0f, 1f);
                    u = u * u * (3f - 2f * u);
                    Vector2 contact = start.Lerp(hands, u);
                    if (GodotObject.IsInstanceValid(cellBeam))
                    {
                        cellBeam.Visible = time < 1f && hands.DistanceTo(contact) > 8f;
                        Stretch(cellBeam, hands, contact, false, ClashHeight + 0.24f * (float)Math.Sin(time * 30f));
                    }
                    Vector2 reach = time < 1f ? contact : hands;
                    float a = 1f - Mathf.Clamp((time - 1f) / 0.3f, 0f, 1f);
                    for (int i = 0; i < ours.Count; i++)
                    {
                        Stretch(ours[i], mouths[i], reach, true, ClashHeight * 0.9f + 0.24f * (float)Math.Sin(time * 33f + 1f));
                        if (GodotObject.IsInstanceValid(ours[i])) { ours[i].Modulate = new Color(1f, 1f, 1f, a); }
                    }
                    if (GodotObject.IsInstanceValid(clash))
                    {
                        clash.GlobalPosition = contact;
                        float cs = 1.1f + 0.2f * (float)Math.Sin(time * 40f);
                        clash.Scale = new Vector2(cs, cs);
                        clash.Modulate = new Color(1f, 1f, 1f, time < 1f ? 1f : 1f - Mathf.Clamp((time - 1f) / 0.2f, 0f, 1f));
                    }
                    if (!flashed && time >= 1f) { flashed = true; HitFlash(s); }
                }), 0f, 1.7f, 1.7);
                t.TweenCallback(Callable.From(new Action(delegate
                {
                    if (GodotObject.IsInstanceValid(root)) { root.Position = home; }
                    if (GodotObject.IsInstanceValid(s) && s.Texture == fire && stand != null) { s.Texture = stand; }
                    if (GodotObject.IsInstanceValid(body)) { body.QueueFreeSafely(); }
                    if (GodotObject.IsInstanceValid(cellBeam)) { cellBeam.QueueFreeSafely(); }
                    foreach (Sprite2D o in ours) { if (GodotObject.IsInstanceValid(o)) { o.QueueFreeSafely(); } }
                    if (GodotObject.IsInstanceValid(clash)) { clash.QueueFreeSafely(); }
                })));
            }
            catch (Exception ex) { GD.PrintErr("[Vegeta][Cell] beam push-back fx failed: " + ex.Message); }
        }
    }
}
