using System;
using System.Collections.Generic;
using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Vfx.Utilities;

namespace VegetaMod.VegetaCode.Powers
{
    // Vegito's Banshee Blast, Big Bang Flash and Saiyan Shield.
    public static class VegetaVegitoMoves
    {
        public const int Banshee = 0;
        public const int BigBang = 1;
        public const int Shield = 2;
        public const float ShieldBlockAt = 0.30f;

        private const string Frames = "res://Vegeta/Images/Charui/vegeta_combat_model_frame_";
        private const float PreviewH = 200f;
        private const float SafetyNet = 3.5f;
        private const string HiddenMeta = "vegeta_vegito_moves_hidden";
        private const string KeepMeta = "vegeta_fused_aura_keep";   // VegetaFusedAura.KeepMeta
        private static long s_token;

        public static float Length(int move) { return move == Shield ? 1.6f : 1.8f; }

        // Banshee Blast's i-th hit (spheres 1, 2, 3, then 4 + 5), Big Bang Flash's hit (the wave reaching the target)
        public static float HitTime(int move, int i)
        {
            if (move == BigBang) { return 0.68f; }
            return 0.86f + 0.07f * Math.Min(Math.Max(i, 0), 3);
        }

        private sealed class Run
        {
            public int Move, Form;
            public bool Wide;
            public Sprite2D Real, Copy, Rim, DomeBack, Dome, Ring;
            public Node2D Fx;
            public Sprite2D[] Orbs, Halos, Bursts;
            public Line2D[] Trails;
            public Sprite2D Ball;
            public Polygon2D BeamGlow, BeamCore;
            public Dictionary<string, Texture2D> Pics = new Dictionary<string, Texture2D>();
            public Dictionary<string, Texture2D> Rims = new Dictionary<string, Texture2D>();
            public Vector2 Rest, RestScale, Hand, Centre;
            public float G, Gg, Side, EdgeX;
            public List<Vector2> Targets = new List<Vector2>();
            public bool Shook, Done;
            public long Token;
        }

        private static readonly Dictionary<Creature, Run> s_runs = new Dictionary<Creature, Run>();

        // the game resets the fight (VegetaFightReset): the old fight's creatures are let go
        public static void ForgetFights() { s_runs.Clear(); }

        // his form: 0 base, 1 Super, 2 SSJ4, 3 Blue
        private static int FormOf(Creature c)
        {
            if (c.HasPower<VegetaSuperSaiyan4GogetaPower>()) { return 2; }
            if (c.HasPower<VegetaGogetaBluePower>()) { return 3; }
            if (c.HasPower<VegetaSuperSaiyanGogetaPower>()) { return 1; }
            return 0;
        }

        private static string Prefix(int form) { return form == 1 ? "vegito_ssj" : (form == 2 ? "vegito_ssj4" : (form == 3 ? "vegito_blue" : "vegito")); }

        // his standing picture's used height (canvas px) and his fist on the jab frame (moved onto the 2048 standing canvas)
        private static float StandH(int form) { return form == 1 ? 2030f : (form == 2 ? 2000f : (form == 3 ? 2020f : 1990f)); }
        private static Vector2 Fist(int form) { return form == 1 ? new Vector2(1973f, 818f) : (form == 2 ? new Vector2(2037f, 787f) : (form == 3 ? new Vector2(1964f, 824f) : new Vector2(1910f, 840f))); }

        private static Color Aura(int form)
        {
            if (form == 1) { return new Color(1f, 0.84f, 0.25f); }
            if (form == 2) { return new Color(1f, 0.82f, 0.2f); }
            if (form == 3) { return new Color(0.35f, 0.85f, 1f); }
            return new Color(0.85f, 0.92f, 1f);
        }

        // ------------------------------------------------------------ textures
        private static Texture2D s_radial, s_shell, s_ring;
        private static CanvasItemMaterial s_add;

        private static CanvasItemMaterial Add()
        {
            if (s_add == null) { s_add = new CanvasItemMaterial(); s_add.BlendMode = CanvasItemMaterial.BlendModeEnum.Add; }
            return s_add;
        }

        private static Texture2D Grad(Color[] cols, float[] offs)
        {
            Gradient g = new Gradient();
            g.SetColor(0, cols[0]); g.SetOffset(0, offs[0]);
            g.SetColor(1, cols[cols.Length - 1]); g.SetOffset(1, offs[offs.Length - 1]);
            for (int i = 1; i < cols.Length - 1; i++) { g.AddPoint(offs[i], cols[i]); }
            GradientTexture2D t = new GradientTexture2D();
            t.Gradient = g; t.Fill = GradientTexture2D.FillEnum.Radial;
            t.FillFrom = new Vector2(0.5f, 0.5f); t.FillTo = new Vector2(1f, 0.5f); t.Width = 256; t.Height = 256;
            return t;
        }

        private static Texture2D Radial()
        {
            if (s_radial != null) { return s_radial; }
            Color[] c = new Color[3]; c[0] = new Color(1f, 1f, 1f, 1f); c[1] = new Color(1f, 1f, 1f, 0.5f); c[2] = new Color(1f, 1f, 1f, 0f);
            float[] o = new float[3]; o[0] = 0f; o[1] = 0.4f; o[2] = 1f;
            s_radial = Grad(c, o);
            return s_radial;
        }

        private static Texture2D Shell()
        {
            if (s_shell != null) { return s_shell; }
            Color[] c = new Color[5]; c[0] = new Color(1f, 1f, 1f, 0.06f); c[1] = new Color(1f, 1f, 1f, 0.14f); c[2] = new Color(1f, 1f, 1f, 0.75f); c[3] = new Color(1f, 1f, 1f, 0.35f); c[4] = new Color(1f, 1f, 1f, 0f);
            float[] o = new float[5]; o[0] = 0f; o[1] = 0.62f; o[2] = 0.88f; o[3] = 0.96f; o[4] = 1f;
            s_shell = Grad(c, o);
            return s_shell;
        }

        private static Texture2D RingTex()
        {
            if (s_ring != null) { return s_ring; }
            Color[] c = new Color[4]; c[0] = new Color(1f, 1f, 1f, 0f); c[1] = new Color(1f, 1f, 1f, 0f); c[2] = new Color(1f, 1f, 1f, 1f); c[3] = new Color(1f, 1f, 1f, 0f);
            float[] o = new float[4]; o[0] = 0f; o[1] = 0.7f; o[2] = 0.86f; o[3] = 1f;
            s_ring = Grad(c, o);
            return s_ring;
        }

        private static Texture2D Load(string path)
        {
            return ResourceLoader.Exists(path, "") ? ResourceLoader.Load<Texture2D>(path, null, ResourceLoader.CacheMode.Reuse) : null;
        }

        // ------------------------------------------------------------ playing it
        // <targets>: Banshee / Big Bang the enemy hit first (Wide Flash: every enemy); false = nothing played (the card then plays plainly)
        public static bool Play(Creature me, List<Creature> targets, int move, bool wide)
        {
            try
            {
                if (me == null || me.IsDead) { return false; }
                NCombatRoom room = NCombatRoom.Instance;
                NCreature node = room == null ? null : room.GetCreatureNode(me);
                Sprite2D real = node == null || node.Visuals == null ? null : node.Visuals.GetNodeOrNull<Sprite2D>("StaticModel");
                Node parent = real == null ? null : real.GetParent();
                Node layer = room == null ? null : room.CombatVfxContainer;
                if (real == null || parent == null || layer == null || !real.IsInsideTree()) { return false; }
                Run old;
                if (s_runs.TryGetValue(me, out old)) { Stop(me, old); }
                else if (real.Modulate.A < 0.5f) { return false; }   // something else holds his sprite
                Run r = new Run();
                r.Move = move; r.Wide = wide; r.Real = real; r.Form = FormOf(me);
                string pre = Frames + Prefix(r.Form);
                if (move == Shield)
                {
                    for (int n = 1; n <= 3; n++)
                    {
                        Texture2D pic = Load(pre + "_charge_" + n + ".png"), rim = Load(pre + "_charge_" + n + "_rim.png");
                        if (pic == null || rim == null) { return false; }
                        r.Pics["c" + n] = pic; r.Rims["c" + n] = rim;
                    }
                }
                else
                {
                    for (int n = 1; n <= 5; n++)
                    {
                        Texture2D pic = Load(pre + "_punch_" + n + ".png");
                        if (pic == null) { return false; }
                        r.Pics["p" + n] = pic;
                    }
                }
                r.Rest = real.Position; r.RestScale = real.Scale;
                r.G = StandH(r.Form) * Mathf.Abs(real.Scale.Y) / PreviewH;
                r.Gg = StandH(r.Form) * Mathf.Abs(real.GlobalScale.Y) / PreviewH;
                r.Side = real.FlipH ? -1f : 1f;
                r.Hand = ToGlobal(real, Fist(r.Form));
                r.Centre = ToLocal(real, new Vector2(1024f, 1024f));
                if (targets != null)
                {
                    foreach (Creature c in targets)
                    {
                        NCreature tn = c == null ? null : room.GetCreatureNode(c);
                        if (tn != null) { r.Targets.Add(tn.VfxSpawnPosition); }
                    }
                }
                if (r.Targets.Count == 0) { r.Targets.Add(r.Hand + new Vector2(600f * r.Side, 0f)); }
                Rect2 view = real.GetViewportRect();
                r.EdgeX = r.Side > 0f ? view.End.X + 60f : view.Position.X - 60f;
                // in his parent: the rim and the dome's back behind him, the pose copy, the dome's front and its flash ring over him
                int at = real.GetIndex();
                r.Rim = Piece(parent, at, null, false); at++;
                r.DomeBack = Piece(parent, at, Shell(), true); at++;
                at = real.GetIndex() + 1;
                r.Copy = Piece(parent, at, null, false); at++;
                r.Dome = Piece(parent, at, Shell(), true); at++;
                r.Ring = Piece(parent, at, RingTex(), true);
                // on the combat effects layer: the spheres, trails, ball, wave and bursts
                r.Fx = new Node2D(); r.Fx.Name = "VegetaVegitoMoves"; r.Fx.ZIndex = 30;
                layer.AddChild(r.Fx);
                r.Orbs = new Sprite2D[5]; r.Halos = new Sprite2D[5]; r.Trails = new Line2D[5];
                for (int j = 0; j < 5; j++)
                {
                    r.Halos[j] = FxPiece(r.Fx, Radial(), true);
                    r.Orbs[j] = FxPiece(r.Fx, Radial(), false);
                    Line2D tr = new Line2D(); tr.Width = 7f * r.Gg; tr.Material = Add(); tr.DefaultColor = new Color(1f, 0.8f, 0.2f, 0f); tr.BeginCapMode = Line2D.LineCapMode.Round; tr.Visible = false;
                    r.Fx.AddChild(tr); r.Trails[j] = tr;
                }
                r.BeamGlow = new Polygon2D(); r.BeamGlow.Visible = false; r.Fx.AddChild(r.BeamGlow);
                r.BeamCore = new Polygon2D(); r.BeamCore.Material = Add(); r.BeamCore.Visible = false; r.Fx.AddChild(r.BeamCore);
                r.Ball = FxPiece(r.Fx, Radial(), true);
                r.Bursts = new Sprite2D[Math.Max(5, r.Targets.Count)];
                for (int j = 0; j < r.Bursts.Length; j++) { r.Bursts[j] = FxPiece(r.Fx, Radial(), true); }
                // his real sprite held invisible meanwhile (safety net), his lasting aura kept lit
                r.Token = ++s_token;
                long token = r.Token;
                real.SetMeta(HiddenMeta, token);
                real.SetMeta(KeepMeta, true);
                real.Modulate = new Color(real.Modulate.R, real.Modulate.G, real.Modulate.B, 0f);
                SceneTree tree = Engine.GetMainLoop() as SceneTree;
                if (tree != null)
                {
                    tree.CreateTimer(SafetyNet, true, false, false).Timeout += delegate
                    {
                        if (!GodotObject.IsInstanceValid(real) || !real.HasMeta(HiddenMeta) || (long)real.GetMeta(HiddenMeta) != token) { return; }
                        real.RemoveMeta(HiddenMeta);
                        if (real.HasMeta(KeepMeta)) { real.RemoveMeta(KeepMeta); }
                        real.Modulate = new Color(real.Modulate.R, real.Modulate.G, real.Modulate.B, 1f);
                        GD.PrintErr("[Vegeta] Vegito move never showed his sprite again; shown by the safety net");
                    };
                }
                s_runs[me] = r;
                if (move == Banshee) { VegetaMod.VegetaCode.Presentation.VegetaKiSfx.Play(me, VegetaMod.VegetaCode.Presentation.VegetaKiSfx.VegitoBansheeBlast); }
                else if (move == BigBang) { VegetaMod.VegetaCode.Presentation.VegetaKiSfx.Play(me, VegetaMod.VegetaCode.Presentation.VegetaKiSfx.VegitoBigBangFlash); }
                else if (move == Shield) { VegetaMod.VegetaCode.Presentation.VegetaKiSfx.Play(me, "vegito_saiyan_shield"); }
                float length = Length(move);
                Draw(r, 0f);
                Tween tw = r.Fx.CreateTween();
                tw.TweenMethod(Callable.From<float>(t => Draw(r, t)), 0f, length, length);
                tw.Finished += delegate { if (s_runs.ContainsKey(me) && s_runs[me] == r) { Stop(me, r); } };
                return true;
            }
            catch (Exception ex)
            {
                GD.PrintErr("[Vegeta] Vegito move skipped: " + ex.Message);
                return false;
            }
        }

        public static void Cancel(Creature me)
        {
            Run r;
            if (me != null && s_runs.TryGetValue(me, out r)) { Stop(me, r); }
        }

        // a move of his is still playing (VegetaGogetaPower.CombatOver waits for it before he turns back into Vegeta)
        public static bool Running(Creature me) { return me != null && s_runs.ContainsKey(me); }

        private static Sprite2D Piece(Node parent, int index, Texture2D tex, bool additive)
        {
            Sprite2D s = new Sprite2D();
            s.Texture = tex; s.Visible = false;
            if (additive) { s.Material = Add(); }
            parent.AddChild(s);
            parent.MoveChild(s, Math.Min(index, parent.GetChildCount() - 1));
            return s;
        }

        private static Sprite2D FxPiece(Node parent, Texture2D tex, bool additive)
        {
            Sprite2D s = new Sprite2D(); s.Texture = tex; s.Visible = false;
            if (additive) { s.Material = Add(); }
            parent.AddChild(s);
            return s;
        }

        // a point on his 2048 standing canvas -> his parent's space / the screen, as his sprite draws it
        private static Vector2 Canvas(Sprite2D real, Vector2 p)
        {
            Vector2 q = real.Centered ? p - new Vector2(1024f, 1024f) : p;
            if (real.FlipH) { q.X = real.Centered ? -q.X : 2048f - q.X; }
            return q + real.Offset;
        }

        private static Vector2 ToLocal(Sprite2D real, Vector2 p) { return real.Transform * Canvas(real, p); }
        private static Vector2 ToGlobal(Sprite2D real, Vector2 p) { return real.GlobalTransform * Canvas(real, p); }

        private static float Win(float t, float a, float b) { return Mathf.Clamp((t - a) / (b - a), 0f, 1f); }
        private static float Bump(float t, float a, float b) { return Mathf.Sin(Win(t, a, b) * Mathf.Pi); }
        private static float Smooth(float x) { x = Mathf.Clamp(x, 0f, 1f); return x * x * (3f - 2f * x); }

        // a frame (canvas picture, possibly wider than 2048, centred like his sprite) on a copy at his rest place; scale 4 for a rim
        private static void Show(Run r, Sprite2D s, Texture2D tex, float k, Color mod)
        {
            Sprite2D real = r.Real;
            if (tex == null) { s.Visible = false; return; }
            s.Texture = tex;
            s.Centered = real.Centered;
            float w = tex.GetWidth() * k;
            s.Offset = (real.Offset + (real.Centered ? Vector2.Zero : new Vector2(-(w - 2048f) / 2f, 0f))) / k;
            s.FlipH = real.FlipH;
            s.Position = r.Rest;
            s.Scale = r.RestScale * k;
            s.Rotation = real.Rotation;
            s.ZIndex = real.ZIndex;
            s.Modulate = mod;
            s.Visible = real.Visible && mod.A > 0f;
        }

        private static void Draw(Run r, float t)
        {
            if (r.Done || !GodotObject.IsInstanceValid(r.Real) || !GodotObject.IsInstanceValid(r.Fx)) { return; }
            try
            {
                foreach (Sprite2D s in r.Orbs) { s.Visible = false; }
                foreach (Sprite2D s in r.Halos) { s.Visible = false; }
                foreach (Sprite2D s in r.Bursts) { s.Visible = false; }
                foreach (Line2D l in r.Trails) { l.Visible = false; }
                r.Ball.Visible = false; r.BeamGlow.Visible = false; r.BeamCore.Visible = false;
                r.Rim.Visible = false; r.Dome.Visible = false; r.DomeBack.Visible = false; r.Ring.Visible = false;
                if (r.Move == Shield) { DrawShield(r, t); }
                else if (r.Move == Banshee) { DrawBanshee(r, t); }
                else { DrawBigBang(r, t); }
            }
            catch (Exception ex)
            {
                GD.PrintErr("[Vegeta] Vegito move frame failed: " + ex.Message);
            }
        }

        private static string PunchAt(float t, float hold)
        {
            if (t < 0.06f) { return "p1"; }
            if (t < 0.12f) { return "p2"; }
            if (t < 0.17f) { return "p3"; }
            if (t < hold) { return "p4"; }
            if (t < hold + 0.08f) { return "p5"; }
            return null;
        }

        private static void Pose(Run r, string name)
        {
            if (name == null) { Show(r, r.Copy, r.Real.Texture, 1f, Colors.White); }
            else { Show(r, r.Copy, r.Pics[name], 1f, Colors.White); }
        }

        // 5. Saiyan Shield
        private static void DrawShield(Run r, float t)
        {
            string n = t >= 0.05f && t < 0.15f ? "c1" : (t >= 0.15f && t < 1.20f ? "c2" : (t >= 1.20f && t < 1.35f ? "c3" : null));
            Pose(r, n);
            Color c = Aura(r.Form);
            float open = Smooth(Win(t, 0.20f, 0.38f));
            float gone = Win(t, 1.15f, 1.50f);
            float a = open * (1f - gone);
            float pulse = 0.85f + 0.15f * Mathf.Sin(t * 9f);
            Vector2 size = new Vector2(1.05f, 1.25f) * Mathf.Lerp(0.55f, 1f, open) * (1f + 0.04f * gone) * 1.15f * (PreviewH * r.G / 256f);
            foreach (Sprite2D d in new[] { r.Dome, r.DomeBack })
            {
                d.Position = r.Centre; d.Scale = size; d.ZIndex = r.Real.ZIndex; d.Visible = a > 0f && r.Real.Visible;
            }
            r.Dome.Modulate = new Color(c.R, c.G, c.B, 0.55f * a * pulse);
            r.DomeBack.Modulate = new Color(c.R, c.G, c.B, 0.35f * a * pulse);
            float fl = Win(t, 0.26f, 0.52f);
            r.Ring.Position = r.Centre; r.Ring.ZIndex = r.Real.ZIndex;
            r.Ring.Scale = new Vector2(1.05f, 1.25f) * 1.15f * (PreviewH * r.G / 256f) * Mathf.Lerp(0.9f, 1.25f, fl);
            r.Ring.Modulate = new Color(Mathf.Min(1f, c.R + 0.3f), Mathf.Min(1f, c.G + 0.3f), Mathf.Min(1f, c.B + 0.3f), t >= 0.26f ? 1f - fl : 0f);
            r.Ring.Visible = t >= 0.26f && fl < 1f && r.Real.Visible;
            if (n != null) { Show(r, r.Rim, r.Rims[n], 4f, new Color(c.R, c.G, c.B, 0.95f * a * (0.9f + 0.1f * Mathf.Sin(t * 9f)))); }
        }

        // 2. Banshee Blast
        private static void DrawBanshee(Run r, float t)
        {
            Pose(r, PunchAt(t, 1.35f));
            Vector2 chest = r.Targets[0];
            for (int j = 0; j < 5; j++)
            {
                Vector2 fan = new Vector2((10f - Mathf.Abs(j - 2) * 3f) * r.Side, (j - 2) * 6f) * r.Gg;
                Vector2 at = r.Hand + fan;
                float lit = Smooth(Win(t, 0.22f + 0.08f * j, 0.32f + 0.08f * j));
                float fire = 0.70f + 0.07f * Math.Min(j, 3);   // the last two fly together (the card's 4th hit)
                float fly = Win(t, fire, fire + 0.16f);
                Vector2 target = chest + new Vector2(-8f * r.Side, (j - 2) * 9f) * r.Gg;
                Vector2 pos = at.Lerp(target, fly * fly);
                float flick = 0.85f + 0.15f * Mathf.Sin(t * 40f + j);
                if (t < fire + 0.16f && lit > 0f)
                {
                    Sprite2D o = r.Orbs[j], h = r.Halos[j];
                    o.Position = pos; o.Scale = Vector2.One * (0.06f + 0.015f * lit) * flick * r.Gg; o.Modulate = new Color(1f, 0.82f, 0.12f, lit); o.Visible = true;
                    h.Position = pos; h.Scale = Vector2.One * (0.13f + 0.03f * lit) * flick * r.Gg; h.Modulate = new Color(1f, 0.9f, 0.45f, 0.8f * lit); h.Visible = true;
                }
                if (fly > 0f && fly < 1f)
                {
                    Line2D tr = r.Trails[j];
                    float back = Mathf.Max(0f, fly - 0.35f);
                    tr.Points = new[] { at.Lerp(target, back * back), pos };
                    tr.DefaultColor = new Color(1f, 0.8f, 0.2f, 0.85f);
                    tr.Visible = true;
                }
                float hit = Win(t, fire + 0.16f, fire + 0.40f);
                if (t >= fire + 0.16f && hit < 1f)
                {
                    Sprite2D b = r.Bursts[j];
                    b.Position = target; b.Scale = Vector2.One * Mathf.Lerp(0.15f, 0.55f, hit) * r.Gg; b.Modulate = new Color(1f, 0.85f, 0.35f, 1f - hit); b.Visible = true;
                }
            }
        }

        // 3. Big Bang Flash (Wide Flash: a wider wave, a burst on every enemy)
        private static void DrawBigBang(Run r, float t)
        {
            Pose(r, PunchAt(t, 1.45f));
            Vector2 hand = r.Hand + new Vector2(8f * r.Side * r.Gg, 0f);
            float gather = Smooth(Win(t, 0.20f, 0.60f));
            const float fire = 0.62f;
            float ballA = gather * (1f - Win(t, 1.15f, 1.35f));
            if (ballA > 0f)
            {
                r.Ball.Position = hand;
                r.Ball.Scale = Vector2.One * (0.08f + 0.17f * gather + 0.06f * Bump(t, fire, fire + 0.15f)) * (0.92f + 0.08f * Mathf.Sin(t * 45f)) * r.Gg;
                r.Ball.Modulate = new Color(0.75f, 0.9f, 1f, ballA); r.Ball.Visible = true;
            }
            float grow = Smooth(Win(t, fire, fire + 0.10f));
            float fade = Win(t, 1.10f, 1.35f);
            if (t >= fire && fade < 1f)
            {
                float endX = Mathf.Lerp(hand.X, r.EdgeX, grow);
                float hw = 26f * r.Gg * (r.Wide ? 1.8f : 1f) * (1f - 0.6f * fade) * (1f + 0.06f * Mathf.Sin(t * 50f));
                float tip = 12f * r.Gg * r.Side, cw = hw * 0.42f;
                r.BeamGlow.Polygon = new[] { hand + new Vector2(0f, -hw * 0.55f), new Vector2(endX, hand.Y - hw), new Vector2(endX + tip, hand.Y), new Vector2(endX, hand.Y + hw), hand + new Vector2(0f, hw * 0.55f) };
                r.BeamGlow.Color = new Color(0.3f, 0.6f, 1f, 0.8f * (1f - fade)); r.BeamGlow.Visible = true;
                r.BeamCore.Polygon = new[] { hand + new Vector2(0f, -cw * 0.6f), new Vector2(endX, hand.Y - cw), new Vector2(endX + tip * 0.5f, hand.Y), new Vector2(endX, hand.Y + cw), hand + new Vector2(0f, cw * 0.6f) };
                r.BeamCore.Color = new Color(0.95f, 0.98f, 1f, 1f - fade); r.BeamCore.Visible = true;
                if (t >= HitTime(BigBang, 0))
                {
                    float hp = 0.85f + 0.15f * Mathf.Sin(t * 37f);
                    for (int i = 0; i < r.Targets.Count && i < r.Bursts.Length; i++)
                    {
                        Sprite2D b = r.Bursts[i];
                        b.Position = r.Targets[i]; b.Scale = Vector2.One * 0.75f * hp * (1f - 0.5f * fade) * r.Gg;
                        b.Modulate = new Color(0.85f, 0.95f, 1f, 1f - fade); b.Visible = true;
                    }
                    if (!r.Shook) { r.Shook = true; NGame game = NGame.Instance; if (game != null) { game.ScreenShake(ShakeStrength.Medium, ShakeDuration.Short, 180f); } }
                }
            }
        }

        private static void Stop(Creature me, Run r)
        {
            if (r.Done) { return; }
            r.Done = true;
            if (s_runs.ContainsKey(me) && s_runs[me] == r) { s_runs.Remove(me); }
            Sprite2D real = r.Real;
            if (GodotObject.IsInstanceValid(real) && real.HasMeta(HiddenMeta) && (long)real.GetMeta(HiddenMeta) == r.Token)
            {
                real.RemoveMeta(HiddenMeta);
                if (real.HasMeta(KeepMeta)) { real.RemoveMeta(KeepMeta); }
                real.Modulate = new Color(real.Modulate.R, real.Modulate.G, real.Modulate.B, 1f);
            }
            foreach (Node n in new Node[] { r.Copy, r.Rim, r.Dome, r.DomeBack, r.Ring, r.Fx })
            {
                if (n != null && GodotObject.IsInstanceValid(n)) { n.QueueFree(); }
            }
        }
    }
}
