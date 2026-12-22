using System;
using System.Collections.Generic;
using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Vfx.Utilities;
using VegetaMod.VegetaCode.Presentation;

namespace VegetaMod.VegetaCode.Powers
{
    // Vegito's last four moves.
    public static class VegetaVegitoMoves2
    {
        public const int Pressure = 0;
        public const int Savage = 1;
        public const int FinalK = 2;
        public const int GodFinalK = 3;

        private const string Dir = "res://Vegeta/Images/Charui/";
        private const string Frames = "res://Vegeta/Images/Charui/vegeta_combat_model_frame_";
        private const float SafetyNet = 4.5f;
        private const string HiddenMeta = "vegeta_vegito_moves2_hidden";
        private const string KeepMeta = "vegeta_fused_aura_keep";   // VegetaFusedAura.KeepMeta
        private static long s_token;

        public static float Length(int move)
        {
            if (move == Pressure) { return 2.5f; }
            if (move == Savage) { return 2.3f; }
            if (move == FinalK) { return 2.4f; }
            return 3.0f;
        }

        // the scripted times (Pressure Sign's kicks, Savage Counter's Block and finisher); the beams' hits come from HitTime(Run)
        public static float PressureWeakAt = 0.30f;
        public static float PressureHit(int i) { return i == 0 ? 1.40f : 1.62f; }
        public static float SavageBlockAt = 0.30f;
        public static float SavageHitAt = 1.78f;

        // his standing picture's used height (canvas px)
        private static float StandH(int form) { return form == 1 ? 2030f : (form == 2 ? 2000f : (form == 3 ? 2020f : 1990f)); }
        private static string Prefix(int form) { return form == 1 ? "vegito_ssj" : (form == 2 ? "vegito_ssj4" : (form == 3 ? "vegito_blue" : "vegito")); }

        private static int FormOf(Creature c)
        {
            if (c.HasPower<VegetaSuperSaiyan4GogetaPower>()) { return 2; }
            if (c.HasPower<VegetaGogetaBluePower>()) { return 3; }
            if (c.HasPower<VegetaSuperSaiyanGogetaPower>()) { return 1; }
            return 0;
        }

        private sealed class Run
        {
            public int Move, Form;
            public Sprite2D Real, Actor;
            public Sprite2D[] Ghosts, Bursts;
            public Polygon2D[] Streaks, Sparks;
            public Sprite2D Ring, Ball, BallCore, Flare, Hit;
            public Sprite2D[] PalmGlow;
            public List<Sprite2D> Strips = new List<Sprite2D>();
            public Polygon2D[] Ribbons;
            public ColorRect Dim, Flash;
            public Node2D Root;
            public Dictionary<string, Texture2D> Pics = new Dictionary<string, Texture2D>();
            public Vector2 Home, Target, Muzzle, Cupped;
            public float S, Mv, Bm, Side, EdgeX, HitT;
            public float StripW, BlastLen, RNear, RInit, R0, R1;
            public bool HitDone, Shook, Done;
            public long Token;
        }

        private static readonly Dictionary<Creature, Run> s_runs = new Dictionary<Creature, Run>();

        // the game resets the fight (VegetaFightReset): the old fight's creatures are let go, and his warmed look's pictures too.
        // A load still in flight is claimed by WarmPoll and dropped, since s_warmLook no longer matches; the next fusion warms its
        // look again.
        public static void ForgetFights() { s_runs.Clear(); s_warm.Clear(); s_warmLook = null; }

        // ------------------------------------------------------------ textures
        private static CanvasItemMaterial s_add;
        private static Texture2D s_radial, s_ring;
        private static readonly Dictionary<string, Texture2D> s_slices = new Dictionary<string, Texture2D>();

        private static CanvasItemMaterial Add()
        {
            if (s_add == null) { s_add = new CanvasItemMaterial(); s_add.BlendMode = CanvasItemMaterial.BlendModeEnum.Add; }
            return s_add;
        }

        private static Texture2D Grad(Color[] c, float[] o)
        {
            Gradient g = new Gradient();
            g.SetColor(0, c[0]); g.SetOffset(0, o[0]);
            g.SetColor(1, c[c.Length - 1]); g.SetOffset(1, o[o.Length - 1]);
            for (int i = 1; i < c.Length - 1; i++) { g.AddPoint(o[i], c[i]); }
            GradientTexture2D t = new GradientTexture2D();
            t.Gradient = g; t.Fill = GradientTexture2D.FillEnum.Radial; t.FillFrom = new Vector2(0.5f, 0.5f); t.FillTo = new Vector2(1f, 0.5f); t.Width = 256; t.Height = 256;
            return t;
        }

        private static Texture2D Radial()
        {
            if (s_radial != null) { return s_radial; }
            Color[] c = new Color[3]; c[0] = new Color(1f, 1f, 1f, 1f); c[1] = new Color(1f, 1f, 1f, 0.5f); c[2] = new Color(1f, 1f, 1f, 0f);
            float[] o = new float[3]; o[0] = 0f; o[1] = 0.4f; o[2] = 1f;
            s_radial = Grad(c, o); return s_radial;
        }

        private static Texture2D RingTex()
        {
            if (s_ring != null) { return s_ring; }
            Color[] c = new Color[4]; c[0] = new Color(1f, 1f, 1f, 0f); c[1] = new Color(1f, 1f, 1f, 0f); c[2] = new Color(1f, 1f, 1f, 1f); c[3] = new Color(1f, 1f, 1f, 0f);
            float[] o = new float[4]; o[0] = 0f; o[1] = 0.7f; o[2] = 0.86f; o[3] = 1f;
            s_ring = Grad(c, o); return s_ring;
        }

        // a beam slice with mipmaps, so it scales down smoothly
        private static Texture2D Slice(string path)
        {
            Texture2D t;
            if (s_slices.TryGetValue(path, out t) && GodotObject.IsInstanceValid(t)) { return t; }
            if (!ResourceLoader.Exists(path, "")) { return null; }
            Texture2D src = ResourceLoader.Load<Texture2D>(path, null, ResourceLoader.CacheMode.Reuse);
            Image im = src == null ? null : src.GetImage();
            if (im == null) { return src; }
            if (im.IsCompressed()) { im.Decompress(); }
            im.Convert(Image.Format.Rgba8);
            im.GenerateMipmaps();
            t = ImageTexture.CreateFromImage(im);
            s_slices[path] = t;
            return t;
        }

        private static Texture2D Load(string path)
        {
            return ResourceLoader.Exists(path, "") ? ResourceLoader.Load<Texture2D>(path, null, ResourceLoader.CacheMode.Reuse) : null;
        }

        private static readonly string[] WarmSets = { "_sc_", "_ps_", "_fk_", "_gf_", "_punch_", "_hurt_", "_charge_", "_block_" };
        private static readonly Dictionary<string, Texture2D> s_warm = new Dictionary<string, Texture2D>();
        private static readonly HashSet<string> s_warmPending = new HashSet<string>();
        private static string s_warmLook;

        public static void Warm(Creature c)
        {
            try
            {
                if (c == null || c.IsDead || !VegetaGogetaPower.IsVegito(c)) { return; }
                string look = Prefix(FormOf(c));
                if (look == s_warmLook) { return; }
                s_warmLook = look;
                s_warm.Clear();
                foreach (string set in WarmSets)
                {
                    for (int n = 1; n <= 8; n++)
                    {
                        string path = Frames + look + set + n + ".png";
                        if (s_warmPending.Contains(path) || !ResourceLoader.Exists(path, "")) { continue; }
                        if (ResourceLoader.LoadThreadedRequest(path, "", false, ResourceLoader.CacheMode.Reuse) == Error.Ok) { s_warmPending.Add(path); }
                    }
                }
                SceneTree tree = Engine.GetMainLoop() as SceneTree;
                if (tree != null) { WarmPoll(tree); }
            }
            catch (Exception ex) { GD.PrintErr("[Vegeta] Vegito frame warm skipped: " + ex.Message); }
        }

        private static void WarmPoll(SceneTree tree)
        {
            tree.CreateTimer(0.2, true, false, true).Timeout += delegate
            {
                try
                {
                    foreach (string path in new List<string>(s_warmPending))
                    {
                        ResourceLoader.ThreadLoadStatus status = ResourceLoader.LoadThreadedGetStatus(path);
                        if (status == ResourceLoader.ThreadLoadStatus.InProgress) { continue; }
                        s_warmPending.Remove(path);
                        if (status != ResourceLoader.ThreadLoadStatus.Loaded) { continue; }
                        Texture2D tex = ResourceLoader.LoadThreadedGet(path) as Texture2D;
                        if (tex != null && s_warmLook != null && path.StartsWith(Frames + s_warmLook + "_", StringComparison.Ordinal)) { s_warm[path] = tex; }
                    }
                    if (s_warmPending.Count > 0) { WarmPoll(tree); }
                }
                catch (Exception ex) { GD.PrintErr("[Vegeta] Vegito frame warm skipped: " + ex.Message); }
            };
        }

        // ------------------------------------------------------------ playing it
        // false = nothing played (missing pictures, his sprite busy): the card then plays plainly
        public static bool Play(Creature me, Creature foe, int move)
        {
            try
            {
                if (me == null || me.IsDead) { return false; }
                NCombatRoom room = NCombatRoom.Instance;
                NCreature node = room == null ? null : room.GetCreatureNode(me);
                Sprite2D real = node == null || node.Visuals == null ? null : node.Visuals.GetNodeOrNull<Sprite2D>("StaticModel");
                Node layer = room == null ? null : room.CombatVfxContainer;
                if (real == null || layer == null || !real.IsInsideTree() || real.Texture == null) { return false; }
                Run old;
                if (s_runs.TryGetValue(me, out old)) { Stop(me, old); }
                else if (real.Modulate.A < 0.5f) { return false; }
                Run r = new Run();
                r.Move = move; r.Real = real;
                r.Form = move == FinalK ? 2 : (move == GodFinalK ? 3 : FormOf(me));
                string pre = Frames + Prefix(r.Form) + (move == Pressure ? "_ps_" : (move == Savage ? "_sc_" : (move == FinalK ? "_fk_" : "_gf_")));
                for (int n = 1; n <= (move == Savage ? 7 : 5); n++)   // Savage Counter: 6 poses + the second volley pose (sc_7)
                {
                    Texture2D pic = Load(pre + n + ".png");
                    if (pic == null) { return false; }
                    r.Pics["f" + n] = pic;
                }
                r.S = Mathf.Abs(real.GlobalScale.Y);
                r.Mv = StandH(r.Form) / 200f * r.S;
                r.Bm = StandH(r.Form) / 300f * r.S;
                r.Home = real.GlobalPosition;
                NCreature fn = foe == null ? null : room.GetCreatureNode(foe);
                r.Target = fn != null ? fn.VfxSpawnPosition : r.Home + new Vector2(real.FlipH ? -700f : 700f, -150f);
                r.Side = r.Target.X >= r.Home.X ? 1f : -1f;
                Rect2 view = real.GetViewportRect();
                r.EdgeX = r.Side > 0f ? view.End.X + 120f * r.Bm : view.Position.X - 120f * r.Bm;
                r.Root = new Node2D(); r.Root.Name = "VegetaVegitoMoves2"; r.Root.ZIndex = 30;
                layer.AddChild(r.Root);
                // back to front: streaks, ghosts, his pose, the beam, ribbons, glows, bursts, ring
                r.Streaks = new Polygon2D[10];
                for (int i = 0; i < 10; i++) { Polygon2D p = new Polygon2D(); p.Material = Add(); p.Visible = false; r.Root.AddChild(p); r.Streaks[i] = p; }
                r.Ghosts = new Sprite2D[2];
                for (int i = 0; i < 2; i++) { r.Ghosts[i] = Copy(r.Root, real); }
                r.Actor = Copy(r.Root, real);
                if (move == FinalK || move == GodFinalK) { MakeBeam(r); }
                r.PalmGlow = new Sprite2D[2];
                for (int i = 0; i < 2; i++) { r.PalmGlow[i] = Fx(r.Root, Radial(), true); }
                r.Ball = Fx(r.Root, Radial(), false);
                r.BallCore = Fx(r.Root, Radial(), true);
                r.Sparks = new Polygon2D[10];
                for (int i = 0; i < 10; i++) { Polygon2D p = new Polygon2D(); p.Material = Add(); p.Visible = false; r.Root.AddChild(p); r.Sparks[i] = p; }
                r.Flare = Fx(r.Root, Radial(), true);
                r.Hit = Fx(r.Root, Radial(), true);
                r.Bursts = new Sprite2D[4];
                for (int i = 0; i < 4; i++) { r.Bursts[i] = Fx(r.Root, Radial(), true); }
                r.Ring = Fx(r.Root, RingTex(), true);
                CanvasLayer cl = new CanvasLayer(); cl.Layer = 50; r.Root.AddChild(cl);
                r.Dim = new ColorRect(); r.Dim.Color = new Color(0f, 0f, 0f, 0f); r.Dim.MouseFilter = Control.MouseFilterEnum.Ignore; r.Dim.Size = view.Size; cl.AddChild(r.Dim);
                r.Flash = new ColorRect(); r.Flash.Color = new Color(1f, 1f, 1f, 0f); r.Flash.MouseFilter = Control.MouseFilterEnum.Ignore; r.Flash.Size = view.Size; cl.AddChild(r.Flash);
                // his real sprite held invisible meanwhile (safety net)
                r.Token = ++s_token;
                long token = r.Token;
                real.SetMeta(HiddenMeta, token);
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
                if (move == FinalK) { VegetaMod.VegetaCode.Presentation.VegetaKiSfx.Play(me, VegetaMod.VegetaCode.Presentation.VegetaKiSfx.VegitoFinalKamehameha); }
                else if (move == GodFinalK) { VegetaMod.VegetaCode.Presentation.VegetaKiSfx.Play(me, VegetaMod.VegetaCode.Presentation.VegetaKiSfx.VegitoGodFinalKamehameha); }
                else if (move == Pressure) { VegetaMod.VegetaCode.Presentation.VegetaKiSfx.Play(me, "vegito_pressure_sign"); }
                else if (move == Savage) { VegetaMod.VegetaCode.Presentation.VegetaKiSfx.Play(me, "vegito_savage_counter"); }
                float length = Length(move);
                Draw(r, 0f);
                Tween tw = r.Root.CreateTween();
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

        // when the beam's hit lands (its head passing the target), or the scripted hit time
        public static float HitTime(Creature me)
        {
            Run r;
            if (me == null || !s_runs.TryGetValue(me, out r)) { return 0f; }
            return r.HitT;
        }

        public static void Cancel(Creature me)
        {
            Run r;
            if (me != null && s_runs.TryGetValue(me, out r)) { Stop(me, r); }
        }

        // a move of his is still playing (VegetaGogetaPower.CombatOver waits for it before he turns back into Vegeta)
        public static bool Running(Creature me) { return me != null && s_runs.ContainsKey(me); }

        private static Sprite2D Copy(Node parent, Sprite2D real)
        {
            Sprite2D s = new Sprite2D(); s.Visible = false; s.Centered = real.Centered;
            parent.AddChild(s);
            return s;
        }

        private static Sprite2D Fx(Node parent, Texture2D tex, bool additive)
        {
            Sprite2D s = new Sprite2D(); s.Texture = tex; s.Visible = false;
            if (additive) { s.Material = Add(); }
            parent.AddChild(s);
            return s;
        }

        // a point on his 2048 standing canvas -> the screen, as his sprite draws it at his spot
        private static Vector2 Canvas(Run r, Vector2 p)
        {
            Sprite2D real = r.Real;
            Vector2 q = real.Centered ? p - new Vector2(1024f, 1024f) : p;
            if (real.FlipH) { q.X = real.Centered ? -q.X : 2048f - q.X; }
            return real.GlobalTransform * (q + real.Offset);
        }

        private static float Win(float t, float a, float b) { return Mathf.Clamp((t - a) / (b - a), 0f, 1f); }
        private static float Bump(float t, float a, float b) { return Mathf.Sin(Win(t, a, b) * Mathf.Pi); }
        private static float Smooth(float x) { x = Mathf.Clamp(x, 0f, 1f); return x * x * (3f - 2f * x); }

        // the inverse of Smooth (bisection)
        private static float Unsmooth(float y)
        {
            y = Mathf.Clamp(y, 0f, 1f);
            float lo = 0f, hi = 1f;
            for (int i = 0; i < 24; i++) { float m = (lo + hi) * 0.5f; if (Smooth(m) < y) { lo = m; } else { hi = m; } }
            return (lo + hi) * 0.5f;
        }

        // his pose (n = 0: his own standing picture) at <offset> from his spot, mirrored (facing back) if <turn>, pinched by <pinch> (0..1)
        private static void Pose(Run r, Sprite2D s, int n, Vector2 offset, bool turn, float alpha, float pinch)
        {
            Sprite2D real = r.Real;
            Texture2D tex = n == 0 ? real.Texture : r.Pics["f" + n];
            if (tex == null || alpha <= 0f) { s.Visible = false; return; }
            s.Texture = tex;
            s.Centered = real.Centered;
            // frames wider than his 2048 canvas grow evenly both ways, taller ones upward (feet stay on his line)
            float extraH = tex.GetHeight() - 2048f;
            s.Offset = real.Offset + (real.Centered ? new Vector2(0f, -extraH / 2f) : new Vector2(-(tex.GetWidth() - 2048f) / 2f, -extraH));
            s.FlipH = turn ? !real.FlipH : real.FlipH;
            Vector2 sc = real.GlobalScale;
            s.GlobalScale = new Vector2(sc.X * Mathf.Lerp(1f, 0.03f, pinch * pinch), sc.Y * (1f + 0.15f * pinch));
            s.GlobalPosition = r.Home + offset;
            s.GlobalRotation = 0f;
            float l = 1f + 1.4f * pinch;
            s.Modulate = new Color(l, l, l, alpha);
            s.Visible = real.Visible;
        }

        private static void Keep(Run r, bool keep)
        {
            Sprite2D real = r.Real;
            if (!GodotObject.IsInstanceValid(real)) { return; }
            if (keep && !real.HasMeta(KeepMeta)) { real.SetMeta(KeepMeta, true); }
            else if (!keep && real.HasMeta(KeepMeta)) { real.RemoveMeta(KeepMeta); }
        }

        private static void Burst(Sprite2D b, Vector2 at, float scale, Color c)
        {
            b.GlobalPosition = at; b.GlobalScale = Vector2.One * scale; b.Modulate = c; b.Visible = c.A > 0f;
        }

        private static void Shake(Run r, ShakeStrength s)
        {
            NGame game = NGame.Instance;
            if (game != null) { game.ScreenShake(s, ShakeDuration.Short, 180f); }
        }

        private static void Draw(Run r, float t)
        {
            if (r.Done || !GodotObject.IsInstanceValid(r.Real) || !GodotObject.IsInstanceValid(r.Root)) { return; }
            try
            {
                foreach (Sprite2D s in r.Ghosts) { s.Visible = false; }
                foreach (Sprite2D s in r.Bursts) { s.Visible = false; }
                foreach (Polygon2D p in r.Streaks) { p.Visible = false; }
                foreach (Polygon2D p in r.Sparks) { p.Visible = false; }
                foreach (Sprite2D s in r.PalmGlow) { s.Visible = false; }
                foreach (Sprite2D s in r.Strips) { s.Visible = false; }
                if (r.Ribbons != null) { foreach (Polygon2D p in r.Ribbons) { p.Visible = false; } }
                r.Ring.Visible = false; r.Ball.Visible = false; r.BallCore.Visible = false; r.Flare.Visible = false; r.Hit.Visible = false;
                r.Dim.Color = new Color(0f, 0f, 0f, 0f); r.Flash.Color = new Color(1f, 1f, 1f, 0f);
                if (r.Move == Pressure) { DrawPressure(r, t); }
                else if (r.Move == Savage) { DrawSavage(r, t); }
                else if (r.Move == FinalK) { DrawFinalK(r, t); }
                else { DrawGodFinalK(r, t); }
            }
            catch (Exception ex)
            {
                GD.PrintErr("[Vegeta] Vegito move frame failed: " + ex.Message);
            }
        }

        // ------------------------------------------------------------ 1. Pressure Sign
        private static void StreaksAt(Run r, float t, Vector2 spot, float a, float b)
        {
            for (int i = 0; i < r.Streaks.Length; i++)
            {
                Polygon2D p = r.Streaks[i];
                float q = (float)i / r.Streaks.Length;
                float al = 0.9f * Bump(t, a + 0.008f * i, b + 0.008f * i);
                if (al <= 0f || (p.Visible && p.Color.A >= al)) { continue; }
                Vector2 c = spot + new Vector2((Mathf.PosMod(q * 7.3f, 1f) - 0.5f) * 60f, (Mathf.PosMod(q * 3.1f, 1f) - 0.5f) * 50f) * r.Mv;
                float ln = (70f + 50f * Mathf.PosMod(q * 5.7f, 1f)) * r.Mv, w = 2f * r.Mv;
                p.Polygon = new[] { c + new Vector2(0f, -ln / 2f), c + new Vector2(w, 0f), c + new Vector2(0f, ln / 2f), c + new Vector2(-w, 0f) };
                p.Color = new Color(1f, 0.95f, 0.75f, al); p.Visible = true;
            }
        }

        private static void DrawPressure(Run r, float t)
        {
            Vector2 behind = new Vector2(r.Target.X + 106f * r.Mv * r.Side - r.Home.X, 0f);
            int n = -1; Vector2 at = Vector2.Zero; bool turn = false; float pinch = 0f;
            if (t < 0.10f) { n = 0; }
            else if (t < 0.75f) { n = 1; }
            else if (t < 1.05f) { n = 2; pinch = t >= 0.95f ? Win(t, 0.95f, 1.05f) : 0f; }
            else if (t < 1.15f) { n = -1; }
            else if (t < 1.32f) { n = 2; at = behind; turn = true; pinch = t < 1.25f ? 1f - Win(t, 1.15f, 1.25f) : 0f; }
            else if (t < 1.40f) { n = 3; at = behind; turn = true; }
            else if (t < 1.56f) { n = 4; at = behind; turn = true; }
            else if (t < 1.62f) { n = 3; at = behind; turn = true; }
            else if (t < 1.80f) { n = 4; at = behind; turn = true; }
            else if (t < 1.92f) { n = 5; at = behind; turn = true; }
            else if (t < 2.12f) { n = 2; at = behind; turn = true; pinch = t >= 2.02f ? Win(t, 2.02f, 2.12f) : 0f; }
            else if (t < 2.22f) { n = -1; }
            else if (t < 2.45f) { n = 2; pinch = t < 2.32f ? 1f - Win(t, 2.22f, 2.32f) : 0f; }
            else { n = 0; }
            Keep(r, at == Vector2.Zero && n >= 0);
            if (n < 0) { r.Actor.Visible = false; } else { Pose(r, r.Actor, n, at, turn, 1f, pinch); }
            Vector2 body = new Vector2(0f, -90f * r.Mv);
            StreaksAt(r, t, r.Home + body, 0.95f, 1.12f);
            StreaksAt(r, t, r.Home + behind + body, 1.10f, 1.28f);
            StreaksAt(r, t, r.Home + behind + body, 2.00f, 2.17f);
            StreaksAt(r, t, r.Home + body, 2.18f, 2.35f);
            for (int j = 0; j < 2; j++)
            {
                float h0 = PressureHit(j);
                float e = Win(t, h0, h0 + 0.24f);
                if (t >= h0 && e < 1f) { Burst(r.Bursts[j], r.Target + new Vector2(34f * r.Side, 10f) * r.Mv, Mathf.Lerp(0.25f, 0.8f, e) * r.Mv, new Color(1f, 0.95f, 0.8f, 1f - e)); }
                if (t >= h0 && j == 0 && !r.Shook) { r.Shook = true; Shake(r, ShakeStrength.Weak); }
                if (t >= h0 && j == 1 && !r.HitDone) { r.HitDone = true; Shake(r, ShakeStrength.Weak); }
            }
        }

        // ------------------------------------------------------------ 4. Savage Counter
        private static void DrawSavage(Run r, float t)
        {
            Vector2 near = new Vector2(r.Target.X - 104f * r.Mv * r.Side - r.Home.X, 0f);
            float go = Smooth(Win(t, 1.05f, 1.17f)), back = Smooth(Win(t, 2.05f, 2.21f));
            int n; Vector2 at = Vector2.Zero;
            if (t < 0.10f) { n = 0; }
            else if (t < 0.85f) { n = 1; }
            else if (t < 1.05f) { n = 2; }
            else if (t < 1.17f) { n = 3; at = near * go + new Vector2(0f, -18f * r.Mv * Mathf.Sin(go * Mathf.Pi)); }
            else if (t < 1.31f) { n = 4; at = near; }
            else if (t < 1.45f) { n = 7; at = near; }
            else if (t < 1.57f) { n = 5; at = near; }
            else if (t < 1.73f) { n = 4; at = near; }
            else if (t < 2.05f) { n = 5; at = near; }
            else if (t < 2.21f) { n = 6; at = near * (1f - back) + new Vector2(0f, -18f * r.Mv * Mathf.Sin(back * Mathf.Pi)); }
            else { n = 6; }
            Keep(r, at == Vector2.Zero);
            Pose(r, r.Actor, n, at, false, 1f, 0f);
            // the pause: the screen dimmed (his ring is in his pose)
            if (t >= 0.85f && t < 1.05f)
            {
                float pz = Win(t, 0.85f, 1.05f);
                r.Dim.Color = new Color(0f, 0f, 0f, 0.35f * Mathf.Sin(pz * Mathf.Pi));
            }
            // the volley's small bursts on the target; the finisher's burst is in his pose
            for (int j = 0; j < 3; j++)
            {
                float h0 = 1.25f + 0.16f * j, e = Win(t, h0, h0 + 0.14f);
                if (t >= h0 && e < 1f) { Burst(r.Bursts[j], r.Target + new Vector2(-20f * r.Side, -10f + 14f * j) * r.Mv, Mathf.Lerp(0.15f, 0.45f, e) * r.Mv, new Color(1f, 0.95f, 0.8f, 1f - e)); }
            }
            if (t >= SavageHitAt && !r.HitDone) { r.HitDone = true; Shake(r, ShakeStrength.Medium); }
        }

        // ------------------------------------------------------------ the beams
        private static void MakeBeam(Run r)
        {
            bool god = r.Move == GodFinalK;
            Texture2D slice = Slice(god ? Dir + "vegeta_gogeta_luk_beam.png" : Dir + "vegeta_vegito_fk_beam.png");
            r.Muzzle = Canvas(r, god ? new Vector2(1525f, 848f) : new Vector2(1658f, 850f));
            r.Cupped = Canvas(r, god ? new Vector2(1114f, 1007f) : new Vector2(965f, 1063f));
            r.BlastLen = god ? 421f * r.S : 0f;
            r.RNear = god ? 626f * r.S : 15f * r.Bm;
            r.RInit = god ? 505f * r.S : 15f * r.Bm;
            r.R0 = (god ? 0.34f : 0.22f) * 300f * r.Bm;
            r.R1 = (god ? 0.72f : 0.42f) * 300f * r.Bm;
            r.StripW = 12f * r.Bm;
            float full = Mathf.Abs(r.EdgeX - r.Muzzle.X);
            int count = Math.Min(360, (int)(full / r.StripW) + 3);
            if (slice != null)
            {
                for (int i = 0; i < count; i++)
                {
                    Sprite2D s = new Sprite2D(); s.Texture = slice; s.RegionEnabled = true; s.TextureRepeat = CanvasItem.TextureRepeatEnum.Enabled;
                    s.TextureFilter = CanvasItem.TextureFilterEnum.LinearWithMipmaps; s.Visible = false;
                    r.Root.AddChild(s); r.Strips.Add(s);
                }
            }
            if (god)
            {
                r.Ribbons = new Polygon2D[9];
                for (int i = 0; i < 9; i++) { Polygon2D p = new Polygon2D(); p.Visible = false; r.Root.AddChild(p); r.Ribbons[i] = p; }
            }
            // when the head reaches the target: the head runs from BlastLen to the edge on Smooth over 0.3 s
            float t0 = god ? 1.38f : 0.99f;
            float dist = Mathf.Abs(r.Target.X - r.Muzzle.X) - 40f * r.Bm;
            float fr = full - r.BlastLen > 1f ? (dist - r.BlastLen) / (full - r.BlastLen) : 0f;
            r.HitT = t0 + 0.30f * Unsmooth(fr);
        }

        private const float SliceW = 800f, SliceH = 1400f, SliceR = 625f, StripTex = 260f;

        private static void Strips(Run r, float t, float blen, float r0, float r1, float alpha)
        {
            float scroll = Mathf.PosMod(t * 2600f, SliceW);
            float w = r.StripW;
            float texW = StripTex * 12f / 35f;
            for (int i = 0; i < r.Strips.Count; i++)
            {
                Sprite2D s = r.Strips[i];
                float x0 = i * w;
                if (alpha <= 0f || x0 > blen) { s.Visible = false; continue; }
                float rr = Mathf.Lerp(r0, r1, x0 / Mathf.Max(blen, 1f));
                float rx = Mathf.PosMod(SliceW - scroll + i * texW, SliceW);
                s.RegionRect = new Rect2(rx, 0f, texW, SliceH);
                float vy = 1f + 0.035f * Mathf.Sin(t * 31f + x0 / r.Bm * 0.012f);
                s.GlobalScale = new Vector2(w / texW * 1.04f * r.Side, rr / SliceR * vy);
                s.GlobalPosition = r.Muzzle + new Vector2((x0 + w / 2f) * r.Side, 0f);
                s.Modulate = new Color(1f, 1f, 1f, (x0 + w < blen ? 1f : Mathf.Clamp((blen - x0) / w, 0f, 1f)) * alpha);
                s.Visible = true;
            }
        }

        private static void PullSparks(Run r, float t, Vector2 at, float a, float b, Color col)
        {
            for (int i = 0; i < r.Sparks.Length; i++)
            {
                Polygon2D p = r.Sparks[i];
                float q = (float)i / r.Sparks.Length;
                float life = Mathf.PosMod(t * 2.2f + q * 1.7f, 1f);
                float ang = Mathf.Tau * Mathf.PosMod(q * 3.7f, 1f);
                Vector2 d = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
                Vector2 c = at + d * Mathf.Lerp(90f, 8f, life) * r.Bm;
                Vector2 o = new Vector2(-d.Y, d.X) * 1.6f * r.Bm;
                p.Polygon = new[] { c - d * 9f * r.Bm, c + o, c + d * 9f * r.Bm, c - o };
                float al = 0.9f * Mathf.Sin(life * Mathf.Pi) * Bump(t, a, b);
                p.Color = new Color(col.R, col.G, col.B, al); p.Visible = al > 0f;
            }
        }

        // the wave from t0 to tEnd (fades over the last 0.25 s), the hit as its head passes the target; returns how far it reaches
        private static float Fire(Run r, float t, float t0, float tEnd, Color hitCol)
        {
            float grow = Smooth(Win(t, t0, t0 + 0.30f));
            float fade = Win(t, tEnd - 0.25f, tEnd);
            float full = Mathf.Abs(r.EdgeX - r.Muzzle.X);
            float blen = Mathf.Lerp(r.BlastLen, full, grow);
            float alpha = 1f - fade;
            if (t >= t0 && alpha > 0f)
            {
                bool god = r.BlastLen > 0f;
                float wd = Smooth(Win(t, t0, t0 + 0.6f));
                float w0 = god ? Smooth(Win(t, t0, t0 + 0.15f)) : wd;   // God Final: as tall as the drawn blast at once, so it stays covered
                float rr0 = Mathf.Lerp(r.RNear, Mathf.Max(r.R0, god ? r.RInit : r.RNear), w0);
                float rr1 = Mathf.Lerp(Mathf.Max(r.RInit, r.RNear * 1.3f), Mathf.Max(r.R1, r.RInit), wd);
                Strips(r, t, blen, rr0 * (1f - 0.5f * fade), rr1 * (1f - 0.5f * fade), alpha);
                Burst(r.Flare, r.Muzzle, (0.9f + 0.1f * Mathf.Sin(t * 40f)) * 0.95f * alpha * r.Bm, new Color(1f, 1f, 1f, 0.9f * alpha));
            }
            if (t >= r.HitT && alpha > 0f)
            {
                float since = t - r.HitT;
                Burst(r.Hit, new Vector2(r.Target.X, r.Muzzle.Y), (1.3f + 0.2f * Mathf.Sin(t * 33f)) * alpha * r.Bm, new Color(hitCol.R, hitCol.G, hitCol.B, 0.85f * alpha));
                r.Flash.Color = new Color(1f, 1f, 1f, 0.55f * (1f - Win(since, 0f, 0.25f)));
                if (!r.HitDone) { r.HitDone = true; Shake(r, ShakeStrength.Strong); }
            }
            return blen;
        }

        // 6. Final Kamehameha x100 (SSJ4)
        private static void DrawFinalK(Run r, float t)
        {
            int n = t < 0.10f ? 0 : (t < 0.28f ? 1 : (t < 0.85f ? 2 : (t < 0.92f ? 3 : (t < 0.99f ? 4 : (t < 2.35f ? 5 : 0)))));
            Keep(r, true);
            Pose(r, r.Actor, n, Vector2.Zero, false, 1f, 0f);
            float g = Smooth(Win(t, 0.30f, 0.82f)), gone = Win(t, 0.85f, 0.95f);
            if (g > 0f && gone < 1f)
            {
                Vector2 pos = r.Cupped.Lerp(r.Muzzle, Smooth(gone));
                float wob = 0.92f + 0.08f * Mathf.Sin(t * 45f);
                Burst(r.Ball, pos, (0.2f + 0.4f * g) * wob * r.Bm, new Color(1f, 0.45f, 0.1f, 0.95f * (1f - gone)));
                Burst(r.BallCore, pos, (0.1f + 0.2f * g) * r.Bm, new Color(1f, 0.95f, 0.6f, 1f - gone));
                PullSparks(r, t, r.Cupped, 0.30f, 0.85f, new Color(1f, 0.75f, 0.25f));
            }
            Fire(r, t, 0.99f, 2.30f, new Color(1f, 0.75f, 0.35f));
        }

        // 7. God Final Kamehameha (Blue): frames 1, 3, 2, 4, 5
        private static void DrawGodFinalK(Run r, float t)
        {
            int n = t < 0.10f ? 0 : (t < 0.60f ? 1 : (t < 0.75f ? 3 : (t < 1.30f ? 2 : (t < 1.38f ? 4 : (t < 2.85f ? 5 : 0)))));
            Keep(r, true);
            Pose(r, r.Actor, n, Vector2.Zero, false, 1f, 0f);
            float gg = Bump(t, 0.15f, 0.65f);
            for (int i = 0; i < 2; i++)
            {
                Burst(r.PalmGlow[i], r.Muzzle + new Vector2((-4f - 10f * i) * r.Side, -6f + 12f * i) * r.Bm, (0.18f + 0.05f * Mathf.Sin(t * 40f + i)) * gg * r.Bm, new Color(1f, 0.85f, 0.3f, 0.95f * gg));
            }
            PullSparks(r, t, r.Muzzle, 0.15f, 0.65f, new Color(1f, 0.85f, 0.3f));
            float b = Smooth(Win(t, 0.75f, 1.25f)) * (1f - Win(t, 1.28f, 1.36f));
            if (b > 0f) { Burst(r.Ball, r.Cupped + new Vector2(10f * r.Side, 0f) * r.Bm, (0.2f + 0.2f * b) * (0.92f + 0.08f * Mathf.Sin(t * 45f)) * r.Bm, new Color(0.45f, 0.75f, 1f, 0.8f * b)); }
            float blen = Fire(r, t, 1.38f, 2.85f, new Color(0.75f, 0.9f, 1f));
            // the yellow ki ribbons winding along the wave: deep gold spiky edge, yellow middle, pale core; the stretches behind it at 35 %
            float fade = Win(t, 2.60f, 2.85f), wd = Smooth(Win(t, 1.38f, 1.98f));
            if (t < 1.42f || fade >= 1f || r.Ribbons == null) { return; }
            float u = r.Bm;
            int seed = (int)(t * 15f);
            float seedF = Smooth(t * 15f - seed);
            for (int i = 0; i < 3; i++)
            {
                List<Vector2> path = s_ribbonPath;
                path.Clear();
                for (float x = 0f; x < blen; x += 10f * u)
                {
                    float rr = Mathf.Lerp(Mathf.Lerp(r.RNear, 0.34f * 300f * u, wd), Mathf.Lerp(r.RInit, 0.72f * 300f * u, wd), x / Mathf.Max(blen, 1f)) * 0.62f;
                    path.Add(r.Muzzle + new Vector2(x * r.Side, Mathf.Sin(x / u * 0.028f - t * 14f + i * Mathf.Tau / 3f) * rr));
                }
                if (path.Count < 3) { continue; }
                int m = path.Count;
                // the 3 layers' outlines and colours, written straight into reused arrays (Godot copies them when they are set)
                for (int k = 0; k < 3; k++) { s_ribbonPolys[k] = VegetaShapePool.Take(m * 2); if (s_ribbonCols[k] == null || s_ribbonCols[k].Length != m * 2) { s_ribbonCols[k] = new Color[m * 2]; } }
                for (int j = 0; j < m; j++)
                {
                    Vector2 d = (path[Math.Min(j + 1, m - 1)] - path[Math.Max(j - 1, 0)]).Normalized();
                    Vector2 nrm = new Vector2(-d.Y, d.X);
                    float ph = Mathf.Abs(path[j].X - r.Muzzle.X) / u * 0.028f - t * 14f + i * Mathf.Tau / 3f;
                    float w = (10f + 2f * i) * (0.75f + 0.25f * Mathf.Abs(Mathf.Cos(ph))) * (0.45f + 0.55f * wd) * u;
                    float j1 = Mathf.Lerp(Mathf.PosMod(Mathf.Sin(j * 12.9898f + seed * 78.233f + i * 3.1f) * 43758.5453f, 1f), Mathf.PosMod(Mathf.Sin(j * 12.9898f + (seed + 1) * 78.233f + i * 3.1f) * 43758.5453f, 1f), seedF) - 0.5f;
                    float j2 = Mathf.Lerp(Mathf.PosMod(Mathf.Sin(j * 39.3468f + seed * 11.135f + i * 7.7f) * 24634.6345f, 1f), Mathf.PosMod(Mathf.Sin(j * 39.3468f + (seed + 1) * 11.135f + i * 7.7f) * 24634.6345f, 1f), seedF) - 0.5f;
                    float sp1 = (j1 + 0.5f) * (j1 + 0.5f) * (j % 2 == 0 ? 12f : 4f) * u, sp2 = (j2 + 0.5f) * (j2 + 0.5f) * (j % 2 == 1 ? 12f : 4f) * u;
                    float depth = Mathf.Lerp(0.35f, 1f, Mathf.SmoothStep(-0.3f, 0.3f, Mathf.Cos(ph)));
                    for (int k = 0; k < 3; k++)
                    {
                        float a1 = k == 0 ? w + sp1 : (k == 1 ? w * 0.68f + sp1 * 0.35f : w * 0.3f);
                        float a2 = k == 0 ? w + sp2 : (k == 1 ? w * 0.68f + sp2 * 0.35f : w * 0.3f);
                        Color c = k == 0 ? new Color(0.95f, 0.52f, 0.04f, depth) : (k == 1 ? new Color(1f, 0.84f, 0.18f, depth) : new Color(1f, 0.98f, 0.82f, depth));
                        s_ribbonPolys[k][j] = path[j] + nrm * a1; s_ribbonPolys[k][m * 2 - 1 - j] = path[j] - nrm * a2;
                        s_ribbonCols[k][j] = c; s_ribbonCols[k][m * 2 - 1 - j] = c;
                    }
                }
                for (int k = 0; k < 3; k++)
                {
                    Polygon2D p = r.Ribbons[i * 3 + k];
                    p.Polygon = s_ribbonPolys[k]; p.VertexColors = s_ribbonCols[k]; p.Color = new Color(1f, 1f, 1f, 0.95f * (1f - fade)); p.Visible = true;
                }
            }
        }

        // God Final Kamehameha's ribbon buffers, reused every frame
        private static readonly List<Vector2> s_ribbonPath = new List<Vector2>();
        private static readonly Vector2[][] s_ribbonPolys = new Vector2[3][];
        private static readonly Color[][] s_ribbonCols = new Color[3][];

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
            if (GodotObject.IsInstanceValid(r.Root)) { r.Root.QueueFree(); }
        }
    }
}
