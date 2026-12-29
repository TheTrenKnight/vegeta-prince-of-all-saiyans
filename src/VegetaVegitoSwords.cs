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
        private const float SafetyNet = 6f;
        private const string HiddenMeta = "vegeta_vegito_sword_hidden";
        private static long s_token;

        // ------------------------------------------------------------ the sets' numbers
        private static string Prefix(int set) { return set == 1 ? "vegito_ssj" : (set == 2 ? "vegito_blue" : (set == 3 ? "vegito_ssj4" : "vegito")); }
        private static int Count(int set) { return set == 3 ? 10 : 9; }
        private static float K(int set) { return set == 1 ? 5.7022f : (set == 2 ? 5.6742f : (set == 3 ? 5.8651f : 5.5899f)); }   // frame px -> his canvas px
        private static Vector2 StandAnchor(int set) { return set == 1 ? new Vector2(997f, 2034f) : (set == 2 ? new Vector2(993f, 2030f) : (set == 3 ? new Vector2(1062f, 2045f) : new Vector2(951f, 2047f))); }
        private static float StandUsedH(int set) { return K(set) * (set == 3 ? 341f : 356f); }

        internal static bool Drawn(int set, int n) { return n >= 1 && n <= Count(set); }

        // what stands on his spot in a drawn picture, in frame px (a quarter of the picture's own)
        private static Vector2 Stand(int set, int n)
        {
            if (set == 3)
            {
                switch (n)
                {
                    case 1: return new Vector2(116f, 340.1f);
                    case 2: return new Vector2(212.3f, 267.5f);
                    case 3: return new Vector2(177.9f, 275.3f);
                    case 4: return new Vector2(218.6f, 298.8f);
                    case 5: return new Vector2(179.6f, 313.5f);
                    case 6: return new Vector2(177.2f, 209.4f);
                    case 7: return new Vector2(179.6f, 313.5f);
                    case 8: return new Vector2(177.9f, 275.3f);
                    case 9: return new Vector2(204.6f, 245.8f);
                    case 10: return new Vector2(215.7f, 289.8f);
                    default: return Heel(set, n);
                }
            }
            switch (n)
            {
                case 1: return new Vector2(86.4f, 346.5f);
                case 2: return new Vector2(145.2f, 306.1f);
                case 9: return new Vector2(94.3f, 312.4f);
                case 3: return new Vector2(121.4f, 291.3f);
                case 4: return new Vector2(208.6f, 282.4f);
                case 5: return new Vector2(165.4f, 294.2f);
                case 6: return new Vector2(166.8f, 245.8f);
                case 7: return new Vector2(165.4f, 294.2f);
                case 8: return new Vector2(121.4f, 291.3f);
                default: return Heel(set, n);
            }
        }

        // how far his fist is from where the old picture had it, frame px
        internal static Vector2 Moved(int set, int n)
        {
            if (set == 3)
            {
                switch (n)
                {
                    case 1: return new Vector2(8.7f, 2.2f);
                    case 2: return new Vector2(-9.8f, 33.1f);
                    case 3: return new Vector2(-5.7f, 15.6f);
                    case 4: return new Vector2(4.4f, -71.7f);
                    case 5: return new Vector2(0.1f, 0f);
                    case 6: return new Vector2(-7.2f, 26f);
                    case 7: return new Vector2(-18.9f, 0f);
                    case 8: return new Vector2(-21.7f, -11.4f);
                    case 9: return new Vector2(-6.9f, -43.1f);
                    case 10: return new Vector2(-85.5f, -17.5f);
                    default: return Vector2.Zero;
                }
            }
            switch (n)
            {
                case 1: return new Vector2(6.7f, -3.7f);
                case 2: return new Vector2(-5.8f, 7f);
                case 9: return new Vector2(-9.4f, 2.2f);
                case 3: return new Vector2(16.1f, 34.7f);
                case 4: return new Vector2(-2.2f, -59.1f);
                case 5: return new Vector2(-0.9f, 0f);
                case 6: return new Vector2(3.2f, 10.8f);
                case 7: return new Vector2(-0.9f, 0f);
                case 8: return new Vector2(-2.9f, 6.7f);
                default: return Vector2.Zero;
            }
        }

        // the low poses: his ki squeezed towards the ground so that it starts at his raised fist
        internal static float Squash(int set, int n) { return !Drawn(set, n) ? 1f : (n == 5 ? (set == 3 ? 0.997f : 0.872f) : (n == 7 ? (set == 3 ? 1.053f : 0.926f) : 1f)); }

        private static Vector2 Heel(int set, int n)
        {
            if (set != 3 && Drawn(set, n)) { set = 0; }   // one drawing for the three forms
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
            VegetaKiSfx.Play(me, move == SpiritSword ? "vegito_spirit_sword" : move == SuperBajit ? "vegito_super_bajit_sword" : "vegito_galaxy_spirit_sword");
        }

        // ------------------------------------------------------------ playing it
        // where a slash lands: the ki bursts and throws sparks
        private sealed class Blow
        {
            public float When, Size;
            public Vector2 At;
            public Sprite2D Burst;
            public VegetaKiMoves.Sparks Sparks;
        }

        private static void AddBlow(Run r, float when, Vector2 at, float size, int seed)
        {
            if (when < 0f) { return; }
            Vector3[] c = r.Set == 2 ? VegetaKiMoves.Blue : VegetaKiMoves.Gold;
            Blow b = new Blow();
            b.When = when; b.At = at; b.Size = size;
            b.Burst = VegetaKiMoves.Ball(r.Root, c);
            b.Sparks = new VegetaKiMoves.Sparks(r.Root, c, size > 1f ? 24 : 14, 260f * size, 640f * size, 500f, 0.26f * Mathf.Sqrt(size), seed);
            r.Blows.Add(b);
        }

        private sealed class Run
        {
            public Sprite2D Real;
            public Sprite2D Cur, Prev;
            public Sprite2D[] Ghosts;
            public Texture2D[] Pics, Ghost;
            public VegetaVegitoSwordKi Ki, KiPrev;   // the ki of the picture he stands in, and of the one before while it dissolves
            public List<Blow> Blows;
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
                r.Pics = new Texture2D[c]; r.Ghost = new Texture2D[c];
                for (int n = 1; n <= c; n++)
                {
                    string p = Frames + Prefix(set) + "_sword_" + n;
                    if (!ResourceLoader.Exists(p + ".png", "") || !ResourceLoader.Exists(p + "_ghost.png", "")) { return false; }
                    r.Pics[n - 1] = ResourceLoader.Load<Texture2D>(p + ".png", null, ResourceLoader.CacheMode.Reuse);
                    r.Ghost[n - 1] = ResourceLoader.Load<Texture2D>(p + "_ghost.png", null, ResourceLoader.CacheMode.Reuse);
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
                // back to front: the ki behind him, him, the picture before dissolving with its own ki, the ki before him, the bursts
                Node2D under = new Node2D(); r.Root.AddChild(under);
                r.Cur = Piece(r.Root);
                r.Prev = Piece(r.Root);
                Node2D between = new Node2D(); r.Root.AddChild(between);
                Node2D over = new Node2D(); r.Root.AddChild(over);
                r.Ki = new VegetaVegitoSwordKi(under, over, set == 2);
                r.KiPrev = new VegetaVegitoSwordKi(between, between, set == 2);
                r.Blows = new List<Blow>();
                for (int i = 0; i < Hits(move); i++) { AddBlow(r, HitTime(move, set, i), r.FoeAt, 1f, 3 + i); }
                for (int i = 0; i < r.AllAt.Length; i++) { AddBlow(r, HitTime(move, set, -1), r.AllAt[i], 1.7f, 7 + i); }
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

        private static float Smooth(float x) { x = Mathf.Clamp(x, 0f, 1f); return x * x * (3f - 2f * x); }

        // where segment j stands (his anchor): next to the target from the Near-th frame to the last one, else at home
        private static Vector2 Spot(Run r, int j) { return NearAt(j, r.Last) ? r.Near : r.Home; }

        private static void Put(Run r, Sprite2D s, int n, bool ghost, float alpha, Vector2 at, float lift)
        {
            Texture2D tex; Vector2 anchor; float k;
            if (n == 0) { tex = r.Stand; anchor = StandAnchor(r.Set); k = r.Ks; }
            else if (Drawn(r.Set, n)) { tex = ghost ? r.Ghost[n - 1] : r.Pics[n - 1]; anchor = Stand(r.Set, n) * 4f; k = r.Kf / 4f; }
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

        // the screen's edge in picture <n>'s own pixels (a thrust's blade runs off the screen)
        private static float Edge(Run r, int n, Vector2 at) { return (r.EdgeX - at.X) * r.Side / r.Kf + Heel(r.Set, n).X; }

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
                // the ki burning on the picture he stands in, and on the one before while that dissolves
                if (cur != 0) { Vector2 up = at + new Vector2(0f, -lift * r.G); r.Ki.Show(r.Set, cur, Heel(r.Set, cur), up, r.Side, r.Kf, Edge(r, cur, up), eff, t, 1f, 1f); } else { r.Ki.Hide(); }
                if (prevN != 0 && fade > 0f) { r.KiPrev.Show(r.Set, prevN, Heel(r.Set, prevN), x0, r.Side, r.Kf, Edge(r, prevN, x0), prevN == Count(r.Set) ? 0.11f : 0.30f, t, Mathf.Min(1f, fade * 2.5f), Mathf.Pow(fade, 0.8f)); }
                else { r.KiPrev.Hide(); }
                foreach (Blow b in r.Blows)
                {
                    VegetaKiMoves.SetBurst(b.Burst, b.At, 46f * b.Size, t - b.When, 0.30f * Mathf.Sqrt(b.Size), t);
                    b.Sparks.Set(b.At, t - b.When);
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
