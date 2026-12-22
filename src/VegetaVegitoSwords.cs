using System;
using System.Collections.Generic;
using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using VegetaMod.VegetaCode.Presentation;

namespace VegetaMod.VegetaCode.Cards.Token
{
    // Vegito's sword moves.
    // - Spirit Sword: his current form's frames (base / Super / Blue 9, SSJ4 10), hits on frames 3, 5, 8
    // - Super Bajit Sword (Blue): frames 1-6, 8, 7, 9; hits on 3, 4, 6, 8, then the ALL-enemies hit on the ground smash (7)
    // - Galaxy Spirit Sword (SSJ4): frames 1-10, the ALL-enemies hit on the spiral (9) Frames last 0.11 s, hit frames 0.18 s; each
    //   dissolves from the last (0.08 s, the old one on top) and the two before linger as body-only afterimages (0.16 s).
    // A copy of his sprite on the combat effects layer plays it while his real sprite is held invisible (safety net).
    public static class VegetaVegitoSwords
    {
        public const int SpiritSword = 0;
        public const int SuperBajit = 1;
        public const int Galaxy = 2;

        private const string Frames = "res://Vegeta/Images/Charui/vegeta_combat_model_frame_";
        private const float StandH = 200f;
        private const float Start = 0.05f;
        private const float Step = 0.11f;
        private const float HoldHit = 0.18f;
        private const float Dash = 0.12f;
        private const float Ret = 0.16f;
        private const float Settle = 0.10f;
        private const float Lift = 26f;
        private const float NearGap = 155f;     // his torso this far from the target's middle
        private const int Near = 4;             // the frames from this place in the order on play next to the target
        private const float Fade = 0.08f;
        private const float Trail = 0.16f;
        private const float Grow = 0.07f;
        private const float SafetyNet = 6f;
        private const string HiddenMeta = "vegeta_vegito_sword_hidden";
        private static long s_token;

        // ------------------------------------------------------------ the sets' numbers
        private static string Prefix(int set) { return set == 1 ? "vegito_ssj" : (set == 2 ? "vegito_blue" : (set == 3 ? "vegito_ssj4" : "vegito")); }
        private static int Count(int set) { return set == 3 ? 10 : 9; }
        private static float K(int set) { return set == 1 ? 5.7022f : (set == 2 ? 5.6742f : (set == 3 ? 5.8651f : 5.5899f)); }   // frame px -> his canvas px
        private static Vector2 StandAnchor(int set) { return set == 1 ? new Vector2(997f, 2034f) : (set == 2 ? new Vector2(993f, 2030f) : (set == 3 ? new Vector2(1062f, 2045f) : new Vector2(951f, 2047f))); }
        private static float StandUsedH(int set) { return K(set) * (set == 3 ? 341f : 356f); }

        private static Vector2 Heel(int set, int n)
        {
            if (set == 3)
            {
                switch (n)
                {
                    case 1: return new Vector2(120f, 337f);
                    case 2: return new Vector2(162f, 295f);
                    case 3: return new Vector2(156f, 288f);
                    case 4: return new Vector2(257f, 257f);
                    case 5: return new Vector2(165f, 333f);
                    case 6: return new Vector2(164f, 263f);
                    case 7: return new Vector2(138f, 321f);
                    case 8: return new Vector2(177f, 249f);
                    case 9: return new Vector2(188f, 210f);
                    default: return new Vector2(126f, 290f);
                }
            }
            if (set == 1)
            {
                switch (n)
                {
                    case 1: return new Vector2(114f, 353f);
                    case 2: return new Vector2(144f, 350f);
                    case 3: return new Vector2(120f, 300f);
                    case 4: return new Vector2(226f, 226f);
                    case 5: return new Vector2(184f, 343f);
                    case 6: return new Vector2(173f, 247f);
                    case 7: return new Vector2(138f, 342f);
                    case 8: return new Vector2(168f, 263f);
                    default: return new Vector2(97f, 313f);
                }
            }
            // base and Blue (the same drawing; Blue's frame 4 and 7 one px apart)
            switch (n)
            {
                case 1: return new Vector2(112f, 353f);
                case 2: return new Vector2(152f, 350f);
                case 3: return new Vector2(127f, 300f);
                case 4: return new Vector2(set == 2 ? 236f : 237f, 226f);
                case 5: return new Vector2(185f, 343f);
                case 6: return new Vector2(182f, 247f);
                case 7: return new Vector2(set == 2 ? 142f : 143f, 342f);
                case 8: return new Vector2(184f, 263f);
                default: return new Vector2(101f, 313f);
            }
        }

        // a thrust's blade: point (frame px), angle, strip height and the strip row of the blade's centre line; false = no blade
        private static bool Blade(int set, int n, out Vector2 at, out float ang, out float h, out float dy)
        {
            at = Vector2.Zero; ang = 0f; h = 0f; dy = 0f;
            if (n != 3 && n != 8) { return false; }
            if (set == 3)
            {
                if (n == 3) { at = new Vector2(415f, 75f); ang = 0.0270f; h = 85f; dy = 35f; }
                else { at = new Vector2(478f, 81f); ang = 0.0345f; h = 87f; dy = 50f; }
            }
            else
            {
                if (n == 3) { at = new Vector2(404f, 69f); ang = 0.0141f; h = 50f; dy = 28f; }
                else { at = new Vector2(525f, 75f); ang = 0.0505f; h = 61f; dy = 28f; }
            }
            return true;
        }

        // the playing order (0 = his standing picture before / after)
        private static int Order(int move, int set, int j)
        {
            if (move == SuperBajit) { switch (j) { case 7: return 8; case 8: return 7; default: return j; } }
            return j;
        }

        private static bool IsHit(int move, int n)
        {
            if (move == SpiritSword) { return n == 3 || n == 5 || n == 8; }
            if (move == SuperBajit) { return n == 3 || n == 4 || n == 6 || n == 8; }
            return false;
        }

        private static bool IsAoe(int move, int n)
        {
            return (move == SuperBajit && n == 7) || (move == Galaxy && n == 9);
        }

        private static Color Colour(int move, int set)
        {
            if (move == SuperBajit || (move == SpiritSword && set == 2)) { return new Color(0.45f, 0.85f, 1f); }
            if (set == 3) { return new Color(1f, 0.8f, 0.3f); }
            return new Color(1f, 0.85f, 0.35f);
        }

        // his form's set: 0 base, 1 Super, 2 Blue, 3 SSJ4
        public static int SetOf(Creature me)
        {
            if (me == null) { return 0; }
            if (me.HasPower<VegetaMod.VegetaCode.Powers.VegetaSuperSaiyan4GogetaPower>()) { return 3; }
            if (me.HasPower<VegetaMod.VegetaCode.Powers.VegetaGogetaBluePower>()) { return 2; }
            if (me.HasPower<VegetaMod.VegetaCode.Powers.VegetaSuperSaiyanGogetaPower>()) { return 1; }
            return 0;
        }

        // ------------------------------------------------------------ the timeline
        // segment j of the sequence (0 = standing, 1..count = the frames in order, count + 1 = standing again)
        private static bool NearAt(int j, int last) { return j >= Near && j < last; }

        private static float Duration(int move, int set, int j, int last)
        {
            if (j == 0) { return Start; }
            if (j == last) { return Ret + Settle; }
            int n = Order(move, set, j);
            float d = IsHit(move, n) || IsAoe(move, n) ? HoldHit : Step;
            if (NearAt(j, last) != NearAt(j - 1, last)) { d += Dash; }
            return d;
        }

        // when segment j starts
        private static float SegStart(int move, int set, int j)
        {
            int last = Count(set) + 1;
            float t = 0f;
            for (int i = 0; i < j; i++) { t += Duration(move, set, i, last); }
            return t;
        }

        public static float Length(int move, int set) { int last = Count(set) + 1; return SegStart(move, set, last) + Duration(move, set, last, last); }

        // the time of the i-th single-target hit (in playing order), or of the ALL hit; -1 when there is none
        public static float HitTime(int move, int set, int i)
        {
            int last = Count(set) + 1, seen = 0;
            for (int j = 1; j < last; j++)
            {
                int n = Order(move, set, j);
                bool arrive = NearAt(j, last) != NearAt(j - 1, last);
                if ((i < 0 && IsAoe(move, n)) || (i >= 0 && IsHit(move, n) && seen++ == i)) { return SegStart(move, set, j) + (arrive ? Dash : 0f); }
            }
            return -1f;
        }

        public static int Hits(int move) { return move == SpiritSword ? 3 : (move == SuperBajit ? 4 : 0); }

        private static void KiSounds(Creature me, int move, int set)
        {
            if (move == SpiritSword)
            {
                VegetaKiSfx.PlayOn(me, "vegito_blade_ignite", 1);
                for (int i = 0; i < 3; i++) { VegetaKiSfx.PlayAfter(me, i == 2 ? "vegito_swing2" : "vegito_swing", HitTime(move, set, i), 2 + i % 2); }
            }
            else if (move == SuperBajit)
            {
                for (int i = 0; i < 4; i++) { VegetaKiSfx.PlayAfter(me, i % 2 == 1 ? "vegito_swing2" : "vegito_swing", HitTime(move, set, i), 1 + i % 2); }
                float smash = HitTime(move, set, -1);
                if (smash > 0f) { VegetaKiSfx.PlayAfter(me, "vegito_blade_blast", smash, 3); }
            }
            else if (move == Galaxy)
            {
                float spiral = HitTime(move, set, -1);
                if (spiral > 0f)
                {
                    VegetaKiSfx.PlayAfter(me, "vegito_galaxy_roll", Math.Max(0f, spiral - 0.30f), 1);
                    VegetaKiSfx.PlayAfter(me, "vegito_galaxy_beam", spiral, 2);
                }
            }
        }

        // ------------------------------------------------------------ playing it
        private sealed class Run
        {
            public Sprite2D Real;
            public Sprite2D Cur, Prev, Flash, Ext;
            public Sprite2D[] Ghosts;
            public Sprite2D[] AoeFlash;
            public Texture2D[] Pics, Ghost;
            public Texture2D[] Strips;
            public Texture2D Stand;
            public int Move, Set, Last;
            public float Side, G, Kf, Ks;
            public Vector2 Home, Near, FoeAt;
            public Vector2[] AllAt;
            public float EdgeX;
            public Node2D Root;
            public long Token;
            public bool Done;
        }

        // starts the move on his sprite; returns false (and nothing plays) if his pictures are missing
        public static bool Play(Creature me, Creature focus, List<Creature> all, int move, int set)
        {
            try
            {
                NCombatRoom room = NCombatRoom.Instance;
                NCreature meNode = room == null || me == null ? null : room.GetCreatureNode(me);
                Sprite2D real = meNode == null || meNode.Visuals == null ? null : meNode.Visuals.GetNodeOrNull<Sprite2D>("StaticModel");
                Node layer = room == null ? null : room.CombatVfxContainer;
                if (real == null || real.Texture == null || layer == null || !real.IsInsideTree()) { return false; }
                Run r = new Run();
                r.Move = move; r.Set = set; r.Last = Count(set) + 1; r.Real = real; r.Stand = real.Texture;
                int c = Count(set);
                r.Pics = new Texture2D[c]; r.Ghost = new Texture2D[c]; r.Strips = new Texture2D[c];
                for (int n = 1; n <= c; n++)
                {
                    string p = Frames + Prefix(set) + "_sword_" + n;
                    if (!ResourceLoader.Exists(p + ".png", "") || !ResourceLoader.Exists(p + "_ghost.png", "")) { return false; }
                    r.Pics[n - 1] = ResourceLoader.Load<Texture2D>(p + ".png", null, ResourceLoader.CacheMode.Reuse);
                    r.Ghost[n - 1] = ResourceLoader.Load<Texture2D>(p + "_ghost.png", null, ResourceLoader.CacheMode.Reuse);
                    if (ResourceLoader.Exists(p + "_blade.png", "")) { r.Strips[n - 1] = ResourceLoader.Load<Texture2D>(p + "_blade.png", null, ResourceLoader.CacheMode.Reuse); }
                }
                float scale = Mathf.Abs(real.GlobalScale.Y);
                r.Ks = scale;
                r.Kf = K(set) * scale;
                r.G = StandUsedH(set) * scale / StandH;
                r.Home = Local(real, StandAnchor(set));
                NCreature foeNode = focus == null ? null : room.GetCreatureNode(focus);
                r.FoeAt = foeNode != null ? foeNode.VfxSpawnPosition : r.Home + new Vector2(600f, -150f);
                r.Side = r.FoeAt.X >= r.Home.X ? 1f : -1f;
                r.Near = new Vector2(r.FoeAt.X - NearGap * r.G * r.Side, r.Home.Y);
                r.AllAt = new Vector2[all == null ? 0 : all.Count];
                for (int i = 0; i < r.AllAt.Length; i++)
                {
                    NCreature n = room.GetCreatureNode(all[i]);
                    r.AllAt[i] = n != null ? n.VfxSpawnPosition : r.FoeAt;
                }
                Rect2 view = real.GetViewportRect();
                r.EdgeX = r.Side > 0f ? view.End.X + 80f : view.Position.X - 80f;
                r.Root = new Node2D(); r.Root.Name = "VegetaVegitoSwords"; r.Root.ZIndex = 30;
                layer.AddChild(r.Root);
                r.Ghosts = new Sprite2D[2];
                for (int i = 0; i < 2; i++) { r.Ghosts[i] = Piece(r.Root); }
                r.Cur = Piece(r.Root);
                r.Prev = Piece(r.Root);
                r.Ext = Piece(r.Root); r.Ext.Centered = false; r.Ext.RegionEnabled = true; r.Ext.TextureRepeat = CanvasItem.TextureRepeatEnum.Enabled;
                r.Flash = Piece(r.Root); r.Flash.Texture = Radial(); r.Flash.Material = Additive();
                r.AoeFlash = new Sprite2D[r.AllAt.Length];
                for (int i = 0; i < r.AoeFlash.Length; i++) { r.AoeFlash[i] = Piece(r.Root); r.AoeFlash[i].Texture = Radial(); r.AoeFlash[i].Material = Additive(); }
                // his real sprite held invisible meanwhile (safety net)
                r.Token = ++s_token;
                long token = r.Token;
                s_runs[me] = r;
                real.SetMeta(HiddenMeta, token);
                real.Modulate = new Color(real.Modulate.R, real.Modulate.G, real.Modulate.B, 0f);
                SceneTree tree = Engine.GetMainLoop() as SceneTree;
                if (tree != null)
                {
                    tree.CreateTimer(SafetyNet, true, false, false).Timeout += delegate
                    {
                        if (!GodotObject.IsInstanceValid(real) || !real.HasMeta(HiddenMeta) || (long)real.GetMeta(HiddenMeta) != token) { return; }
                        real.RemoveMeta(HiddenMeta);
                        real.Modulate = new Color(real.Modulate.R, real.Modulate.G, real.Modulate.B, 1f);
                        GD.PrintErr("[Vegeta] Vegito sword move never showed his sprite again; shown by the safety net");
                    };
                }
                float length = Length(move, set);
                Draw(r, 0f);
                Tween tw = r.Root.CreateTween();
                tw.TweenMethod(Callable.From<float>(t => Draw(r, t)), 0f, length, length);
                tw.Finished += delegate { Stop(r); };
                KiSounds(me, move, set);
                return true;
            }
            catch (Exception ex)
            {
                GD.PrintErr("[Vegeta] Vegito sword move skipped: " + ex.Message);
                return false;
            }
        }

        // a point on his sprite's canvas (2048 px picture) -> the combat layer, as his sprite draws it
        private static Vector2 Local(Sprite2D real, Vector2 p)
        {
            Vector2 size = real.Texture != null ? real.Texture.GetSize() : new Vector2(2048f, 2048f);
            Vector2 q = real.Centered ? p - size / 2f : p;
            if (real.FlipH) { q.X = real.Centered ? -q.X : size.X - q.X; }
            return real.GlobalTransform * (q + real.Offset);
        }

        private static Sprite2D Piece(Node parent)
        {
            Sprite2D s = new Sprite2D();
            s.Centered = true;
            s.Visible = false;
            parent.AddChild(s);
            return s;
        }

        private static CanvasItemMaterial s_additive;

        private static CanvasItemMaterial Additive()
        {
            if (s_additive == null) { s_additive = new CanvasItemMaterial(); s_additive.BlendMode = CanvasItemMaterial.BlendModeEnum.Add; }
            return s_additive;
        }

        private static Texture2D s_radial;

        private static Texture2D Radial()
        {
            if (s_radial != null) { return s_radial; }
            Gradient g = new Gradient();
            g.SetColor(0, new Color(1f, 1f, 1f, 1f)); g.SetOffset(0, 0f);
            g.SetColor(1, new Color(1f, 1f, 1f, 0f)); g.SetOffset(1, 1f);
            g.AddPoint(0.35f, new Color(1f, 1f, 1f, 0.55f));
            GradientTexture2D t = new GradientTexture2D();
            t.Gradient = g; t.Fill = GradientTexture2D.FillEnum.Radial;
            t.FillFrom = new Vector2(0.5f, 0.5f); t.FillTo = new Vector2(1f, 0.5f); t.Width = 128; t.Height = 128;
            s_radial = t;
            return t;
        }

        private static float Smooth(float x) { x = Mathf.Clamp(x, 0f, 1f); return x * x * (3f - 2f * x); }

        // where segment j stands (his anchor): next to the target from the Near-th frame to the last one, else at home
        private static Vector2 Spot(Run r, int j) { return NearAt(j, r.Last) ? r.Near : r.Home; }

        private static void Put(Run r, Sprite2D s, int n, bool ghost, float alpha, Vector2 at, float lift)
        {
            Texture2D tex; Vector2 anchor; float k;
            if (n == 0) { tex = r.Stand; anchor = StandAnchor(r.Set); k = r.Ks; }
            else { tex = ghost ? r.Ghost[n - 1] : r.Pics[n - 1]; anchor = Heel(r.Set, n); k = r.Kf; }
            if (tex == null) { s.Visible = false; return; }
            Vector2 half = tex.GetSize() / 2f;
            Vector2 d = (anchor - half) * k;
            bool flip = r.Side < 0f;
            if (flip) { d.X = -d.X; }
            s.Texture = tex;
            s.FlipH = flip;
            s.Scale = new Vector2(k, k);
            s.Position = at + new Vector2(0f, -lift * r.G) - d;
            s.Modulate = new Color(1f, 1f, 1f, alpha);
            s.Visible = alpha > 0f;
        }

        private static void Draw(Run r, float t)
        {
            if (r.Done || !GodotObject.IsInstanceValid(r.Root)) { return; }
            try
            {
                // the current segment and the time into it
                int ci = r.Last; float tt = 0f, since = t;
                for (int j = 0; j <= r.Last; j++)
                {
                    float d = Duration(r.Move, r.Set, j, r.Last);
                    if (j == r.Last || t < tt + d) { ci = j; since = t - tt; break; }
                    tt += d;
                }
                int cur = ci == 0 || ci == r.Last ? 0 : Order(r.Move, r.Set, ci);
                // flying: this segment starts somewhere else than the last one ended
                Vector2 x1 = Spot(r, ci);
                Vector2 x0 = ci > 0 ? Spot(r, ci - 1) : x1;
                float mt = x0 == x1 ? 0f : (ci == r.Last ? Ret : Dash);
                float u = mt == 0f ? 1f : Mathf.Clamp(since / mt, 0f, 1f);
                Vector2 at = x0.Lerp(x1, Smooth(u));
                float lift = mt > 0f ? Mathf.Sin(Mathf.Pi * u) * Lift : 0f;
                float eff = since - mt;   // time since he arrived (the hits and the blade wait for it)
                Put(r, r.Cur, cur, false, 1f, at, lift);
                // dissolve from the previous frame where it was (on top, fading out)
                float fade = 1f - Smooth(since / Fade);
                int prevN = ci > 0 && ci - 1 > 0 ? Order(r.Move, r.Set, ci - 1) : 0;
                if (ci > 0 && fade > 0f) { Put(r, r.Prev, prevN, false, fade, x0, 0f); }
                else { r.Prev.Visible = false; }
                // afterimages, body only: streaking behind him while he flies, else the two frames before fading over Trail s
                for (int k = 0; k < 2; k++)
                {
                    Sprite2D gs = r.Ghosts[k];
                    if (mt > 0f && u < 1f)
                    {
                        float uk = Mathf.Clamp(u - 0.22f * (k + 1), 0f, 1f);
                        Put(r, gs, cur, cur != 0, (0.38f - 0.14f * k) * (1f - u * 0.5f), x0.Lerp(x1, Smooth(uk)), Mathf.Sin(Mathf.Pi * uk) * Lift);
                        continue;
                    }
                    int gi = ci - 1 - k;
                    float ga = (0.32f - 0.14f * k) * (1f - Smooth(since / Trail));
                    if (gi >= 1 && gi < r.Last && cur != 0 && ga > 0f) { Put(r, gs, Order(r.Move, r.Set, gi), true, ga, Spot(r, gi), 0f); }
                    else { gs.Visible = false; }
                }
                // the blade off the screen on a thrust (the current frame's once he stands, or the previous one's while it dissolves)
                int bn = 0; float ba = 0f, grow = 1f; Vector2 bat = at;
                if (cur != 0 && eff >= 0f && r.Strips[cur - 1] != null) { bn = cur; ba = 1f; grow = Smooth(eff / Grow); }
                else if (prevN != 0 && r.Strips[prevN - 1] != null && fade > 0f) { bn = prevN; ba = fade; bat = x0; }
                Vector2 bp; float ang, bh, bdy;
                if (bn > 0 && Blade(r.Set, bn, out bp, out ang, out bh, out bdy))
                {
                    Vector2 d = (bp - Heel(r.Set, bn)) * r.Kf;
                    if (r.Side < 0f) { d.X = -d.X; }
                    Vector2 origin = bat + d;
                    float reach = Mathf.Abs(r.EdgeX - origin.X) / Mathf.Max(0.2f, Mathf.Cos(ang)) / r.Kf;   // frame px to past the edge
                    r.Ext.Texture = r.Strips[bn - 1];
                    r.Ext.RegionRect = new Rect2(-Mathf.PosMod(t * 900f, 24f), 0f, Mathf.Max(1f, reach * grow), bh);
                    r.Ext.Offset = new Vector2(0f, -bdy);
                    r.Ext.Scale = new Vector2(r.Kf * r.Side, r.Kf);
                    r.Ext.Rotation = ang * r.Side;
                    r.Ext.Position = origin;
                    r.Ext.Modulate = new Color(1f, 1f, 1f, ba);
                    r.Ext.Visible = true;
                }
                else { r.Ext.Visible = false; }
                // the hit flash on the target (an ALL hit on every enemy, bigger), once he has arrived
                bool hit = cur != 0 && IsHit(r.Move, cur), aoe = cur != 0 && IsAoe(r.Move, cur);
                Color col = Colour(r.Move, r.Set);
                float e = eff / 0.18f;
                bool on = (hit || aoe) && eff >= 0f && e < 1f;
                r.Flash.Visible = on && hit;
                if (on && hit)
                {
                    r.Flash.Position = r.FoeAt;
                    r.Flash.Scale = Vector2.One * (1.4f + 1.6f * e) * r.G;
                    r.Flash.Modulate = new Color(col.R, col.G, col.B, 1f - e);
                }
                for (int i = 0; i < r.AoeFlash.Length; i++)
                {
                    Sprite2D f = r.AoeFlash[i];
                    f.Visible = on && aoe;
                    if (!f.Visible) { continue; }
                    f.Position = r.AllAt[i];
                    f.Scale = Vector2.One * (1.4f + 1.6f * e) * 1.8f * r.G;
                    f.Modulate = new Color(col.R, col.G, col.B, 1f - e);
                }
            }
            catch (Exception ex)
            {
                GD.PrintErr("[Vegeta] Vegito sword frame failed: " + ex.Message);
            }
        }

        private static readonly Dictionary<Creature, Run> s_runs = new Dictionary<Creature, Run>();

        // the fusion is breaking (VegetaGogetaPower.Break): the defusion takes his sprite over, so the sword move's pieces go at once and
        // his sprite is left to the defusion (not shown again here)
        public static void Cancel(Creature me)
        {
            Run r;
            if (me == null || !s_runs.TryGetValue(me, out r)) { return; }
            s_runs.Remove(me);
            r.Done = true;
            if (GodotObject.IsInstanceValid(r.Real) && r.Real.HasMeta(HiddenMeta) && (long)r.Real.GetMeta(HiddenMeta) == r.Token) { r.Real.RemoveMeta(HiddenMeta); }
            if (GodotObject.IsInstanceValid(r.Root)) { r.Root.QueueFree(); }
        }

        // the game resets the fight (VegetaFightReset): the old fight's creatures are let go
        public static void ForgetFights() { s_runs.Clear(); }

        private static void Stop(Run r)
        {
            if (r.Done) { return; }
            r.Done = true;
            foreach (Creature c in new List<Creature>(s_runs.Keys)) { if (s_runs[c] == r) { s_runs.Remove(c); } }
            Sprite2D real = r.Real;
            if (GodotObject.IsInstanceValid(real) && real.HasMeta(HiddenMeta) && (long)real.GetMeta(HiddenMeta) == r.Token)
            {
                real.RemoveMeta(HiddenMeta);
                real.Modulate = new Color(real.Modulate.R, real.Modulate.G, real.Modulate.B, 1f);
            }
            if (GodotObject.IsInstanceValid(r.Root)) { r.Root.QueueFree(); }
        }
    }
}
