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
            public Sprite2D Ring, Hit, Ki, HoopBack, HoopFront;   // Hoop..: Savage Counter's ki, behind and in front of him (VegetaSavageKi)
            public VegetaSavageStrikes Strikes;   // Savage Counter from the moment he flies in
            public Node2D Wave;   // the smooth beam of both Kamehamehas
            public ShaderMaterial KiPaint;   // God Final Kamehameha's ball
            public Sprite2D[] PalmGlow;
            public Sprite2D Winds;   // God Final Kamehameha's golden ki round the wave
            public ColorRect Dim, Flash;
            public Node2D Root;
            public Dictionary<string, Texture2D> Pics = new Dictionary<string, Texture2D>();
            public Vector2 Home, Target, Muzzle, Cupped, Palm;
            public float S, Mv, Bm, Side, EdgeX, HitT;
            public float BlastLen;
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

        private static Texture2D Load(string path)
        {
            return ResourceLoader.Exists(path, "") ? ResourceLoader.Load<Texture2D>(path, null, ResourceLoader.CacheMode.Reuse) : null;
        }

        private static readonly string[] WarmSets = { "_sc_", "_ps_", "_fk_", "_gf_", "_punch_", "_hurt_", "_charge_", "_block_" };
        private static readonly Dictionary<string, Texture2D> s_warm = new Dictionary<string, Texture2D>();
        private static readonly HashSet<string> s_warmPending = new HashSet<string>();
        private static string s_warmLook;

        // the pictures with ki painted on: no longer shown, so not loaded either
        private static bool Painted(string set, int n) { return (set == "_sc_" && n == 2) || (set == "_gf_" && n != 1 && n != 3); }

        // Pressure Sign's first pose, a fist raised (ps_1): only Super Saiyan 4 still shows it; the others fold their arms at once
        private static bool Taunts(int form) { return form == 2; }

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
                        if (Painted(set, n) || (set == "_sc_" && n == 7) || (set == "_ps_" && n == 1 && !Taunts(FormOf(c)))) { continue; }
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
                string set = move == Pressure ? "_ps_" : (move == Savage ? "_sc_" : (move == FinalK ? "_fk_" : "_gf_"));
                string pre = Frames + Prefix(r.Form) + set;
                for (int n = 1; n <= (move == Savage ? 7 : 5); n++)   // Savage Counter: 6 poses + the second volley pose
                {
                    if (Painted(set, n) || (set == "_ps_" && n == 1 && !Taunts(r.Form)) || (set == "_sc_" && n == 4 && r.Form == 2)) { continue; }   // Super Saiyan 4 has no sc_4
                    Texture2D pic = Load(n == 7 ? Frames + Prefix(r.Form) + "_ps_4.png" : pre + n + ".png");   // the second volley kick: the Pressure Sign kick in every form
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
                if (move == Savage) { r.HoopBack = VegetaMod.VegetaCode.Presentation.VegetaSavageKi.Make(r.Root, r.Form, false); }
                r.Actor = Copy(r.Root, real);
                if (move == Savage)
                {
                    Texture2D[] pics = new Texture2D[8];
                    for (int n = 3; n < 8; n++) { r.Pics.TryGetValue("f" + n, out pics[n]); }
                    r.Strikes = new VegetaSavageStrikes(r.Root, real, r.Form, pics, Canvas(r, new Vector2(1024f, 2048f)), r.Target, r.Side, r.S, r.Mv);
                }
                if (move == FinalK || move == GodFinalK) { MakeBeam(r); }
                r.PalmGlow = new Sprite2D[2];
                for (int i = 0; i < 2; i++) { r.PalmGlow[i] = Fx(r.Root, Radial(), true); }
                if (move == FinalK || move == GodFinalK)   // both have the ki ball
                {
                    r.KiPaint = VegetaMod.VegetaCode.Presentation.VegetaChargeOrb.Paint(move == FinalK ? VegetaMod.VegetaCode.Presentation.VegetaKiBall.Orange : VegetaMod.VegetaCode.Presentation.VegetaKiBall.Blue, 1f);
                    r.Ki = VegetaMod.VegetaCode.Presentation.VegetaChargeOrb.Make("VegitoKiBall", r.KiPaint);
                    r.Ki.ZIndex = 0;
                    r.Root.AddChild(r.Ki);
                    r.Root.MoveChild(r.Ki, r.Wave.GetIndex());   // the wave flows over the ball, no seam
                }
                r.Sparks = new Polygon2D[10];
                for (int i = 0; i < 10; i++) { Polygon2D p = new Polygon2D(); p.Material = Add(); p.Visible = false; r.Root.AddChild(p); r.Sparks[i] = p; }
                r.Hit = Fx(r.Root, Radial(), true);
                r.Bursts = new Sprite2D[4];
                for (int i = 0; i < 4; i++) { r.Bursts[i] = Fx(r.Root, Radial(), true); }
                r.Ring = Fx(r.Root, RingTex(), true);
                if (move == Savage) { r.HoopFront = VegetaMod.VegetaCode.Presentation.VegetaSavageKi.Make(r.Root, r.Form, true); }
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
            if (s == r.Actor) { VegetaMod.VegetaCode.Presentation.VegetaKiAura.Worn(real, s); }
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
                if (r.Winds != null) { r.Winds.Visible = false; }
                if (r.Ki != null) { r.Ki.Visible = false; }
                if (r.Wave != null) { r.Wave.Visible = false; }
                if (r.HoopBack != null) { r.HoopBack.Visible = false; r.HoopFront.Visible = false; }
                r.Ring.Visible = false; r.Hit.Visible = false;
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
            else if (t < 0.75f) { n = Taunts(r.Form) ? 1 : 2; }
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
            bool away = t >= VegetaSavageStrikes.From && t < VegetaSavageStrikes.Until;
            Keep(r, !away);
            if (away) { r.Actor.Visible = false; r.Strikes.Draw(t); }
            else
            {
                r.Strikes.Hide();
                bool folded = t >= 0.10f && t < VegetaSavageStrikes.From;
                Pose(r, r.Actor, folded ? 1 : (t < 0.10f ? 0 : 6), folded && r.Form == 2 ? new Vector2(310f * r.S * r.Side, 0f) : Vector2.Zero, false, 1f, 0f);
            }
            // the pause: his ki bursts out round him (rays and a ring, or flame spikes and a ring round his waist), the screen dimmed
            if (t >= 0.74f && t < 1.05f)
            {
                float pz = Win(t, 0.85f, 1.05f), grow = 1f - (1f - Win(t, 0.74f, 0.86f)) * (1f - Win(t, 0.74f, 0.86f)), fade = Win(t, 0.74f, 0.77f) * (1f - Win(t, 1.00f, 1.05f));
                float tall = StandH(r.Form) * r.S;
                Vector2 mid = r.Home + new Vector2(6f * r.Side, 0f);
                VegetaMod.VegetaCode.Presentation.VegetaSavageKi.Set(r.HoopBack, mid, tall, r.Side, t, grow, fade);
                VegetaMod.VegetaCode.Presentation.VegetaSavageKi.Set(r.HoopFront, mid, tall, r.Side, t, grow, fade);
                r.Dim.Color = new Color(0f, 0f, 0f, 0.35f * Mathf.Sin(pz * Mathf.Pi));
            }
            if (t >= SavageHitAt && !r.HitDone) { r.HitDone = true; Shake(r, ShakeStrength.Medium); }
        }

        // ------------------------------------------------------------ the beams
        private static void MakeBeam(Run r)
        {
            bool god = r.Move == GodFinalK;
            r.Palm = Canvas(r, new Vector2(1400f, 940f));
            Vector3[] path = god ? GodPath : FinalPath;
            r.Cupped = Canvas(r, new Vector2(path[0].Y, path[0].Z));
            r.Muzzle = Canvas(r, new Vector2(path[path.Length - 1].Y, path[path.Length - 1].Z));
            r.BlastLen = 0f;
            float full = Mathf.Abs(r.EdgeX - r.Muzzle.X);
            r.Wave = new Node2D(); r.Wave.Name = "VegitoWave"; r.Wave.Visible = false; r.Root.AddChild(r.Wave);
            if (god)
            {
                r.Winds = VegetaMod.VegetaCode.Presentation.VegetaKiWinds.Make(); r.Root.AddChild(r.Winds);
            }
            // when the head reaches the target: the head runs from BlastLen to the edge on Smooth over 0.3 s
            float t0 = god ? 1.38f : 0.99f;
            float dist = Mathf.Abs(r.Target.X - r.Muzzle.X) - 40f * r.Bm;
            float fr = full - r.BlastLen > 1f ? (dist - r.BlastLen) / (full - r.BlastLen) : 0f;
            r.HitT = t0 + 0.30f * Unsmooth(fr);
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

        // the ball's way: when, and where on his canvas.
        private static readonly Vector3[] GodPath = { new Vector3(1.28f, 718f, 1131f), new Vector3(1.33f, 1775f, 919f) };
        private static readonly Vector3[] FinalPath = { new Vector3(0.83f, 803f, 1138f), new Vector3(0.86f, 1742f, 900f), new Vector3(0.92f, 1754f, 900f), new Vector3(0.97f, 1820f, 901f) };
        // radius and half-height in move units: the ball in his cupped hands, the ball the wave leaves from, the wave's start and end; Hand = how far the glow steps back so that his hands stay clear
        private const float GodCup = 21f, GodBall = 64f, GodR1 = 400f, Cup = 21f, Ball = 46f, FinalR1 = 215f, Hand = 0.72f;

        // the ball: gathers in his cupped hands, goes forward with them and swells, and the wave leaves from its middle and fades with it
        private static void KiBall(Run r, float t, float a, float full, float end, Vector3[] path, float cup, float radius)
        {
            float alive = Win(t, a, a + 0.06f) * (1f - Win(t, end - 0.25f, end));
            if (alive <= 0f || r.Ki == null) { return; }
            float last = path[path.Length - 1].X;
            Vector2 at = new Vector2(path[0].Y, path[0].Z);
            for (int i = 1; i < path.Length; i++) { at = at.Lerp(new Vector2(path[i].Y, path[i].Z), Smooth(Win(t, path[i - 1].X, path[i].X))); }
            float size = (cup * Mathf.Lerp(0.30f, 1f, Smooth(Win(t, a, full))) + (radius - cup) * Smooth(Win(t, path[0].X, last + 0.06f))) / radius * (1f + 0.03f * Mathf.Sin(t * 45f));
            r.Ki.Visible = true;
            r.KiPaint.SetShaderParameter("hand", Hand * r.Side * Smooth(Win(t, path[0].X, path[1].X)));
            VegetaMod.VegetaCode.Presentation.VegetaChargeOrb.Rays(r.KiPaint, 1f - Smooth(Win(t, path[0].X, path[1].X)));   // gone as his hands go forward
            VegetaMod.VegetaCode.Presentation.VegetaChargeOrb.Place(r.Ki, r.KiPaint, Canvas(r, at), radius * r.Bm, t, size, alive);
        }

        // the wave from t0 to tEnd (fades over the last 0.25 s), the hit as its head passes the target; returns how long it is
        private static float Fire(Run r, float t, float t0, float tEnd, Color hitCol)
        {
            float grow = Smooth(Win(t, t0, t0 + 0.30f));
            float fade = Win(t, tEnd - 0.25f, tEnd);
            float full = Mathf.Abs(r.EdgeX - r.Muzzle.X);
            float alpha = 1f - fade, reach = full + 300f * r.Bm;
            if (t >= t0 && alpha > 0f)
            {
                bool god = r.Move == GodFinalK;
                VegetaMod.VegetaCode.Presentation.VegetaStripBeams.Smooth(r.Wave, god ? VegetaMod.VegetaCode.Presentation.VegetaStripBeams.Blue : VegetaMod.VegetaCode.Presentation.VegetaStripBeams.Orange, t, r.Muzzle, new Vector2(r.Side, 0f),
                    Mathf.Max(reach * grow, 1f), reach, (god ? GodR1 : FinalR1) * r.Bm, alpha, (god ? GodBall : Ball) * r.Bm, Hand);
                r.Wave.Visible = true;
                if (r.Ki != null) { r.Ki.Visible = false; }   // from the shot on the ball is the wave's own, one shape with it
            }
            if (t >= r.HitT && alpha > 0f)
            {
                float since = t - r.HitT;
                Burst(r.Hit, new Vector2(r.Target.X, r.Muzzle.Y), (1.3f + 0.2f * Mathf.Sin(t * 33f)) * alpha * r.Bm, new Color(hitCol.R, hitCol.G, hitCol.B, 0.85f * alpha));
                r.Flash.Color = new Color(1f, 1f, 1f, 0.55f * (1f - Win(since, 0f, 0.25f)));
                if (!r.HitDone) { r.HitDone = true; Shake(r, ShakeStrength.Strong); }
            }
            return reach * grow;
        }

        // 6. Final Kamehameha x100 (SSJ4)
        private static void DrawFinalK(Run r, float t)
        {
            int n = t < 0.10f ? 0 : (t < 0.28f ? 1 : (t < 0.85f ? 2 : (t < 0.92f ? 3 : (t < 0.99f ? 4 : (t < 2.35f ? 5 : 0)))));
            Keep(r, true);
            Pose(r, r.Actor, n, Vector2.Zero, false, 1f, 0f);
            KiBall(r, t, 0.28f, 0.80f, 2.30f, FinalPath, Cup, Ball);
            if (t < 0.85f) { PullSparks(r, t, r.Cupped, 0.30f, 0.85f, new Color(1f, 0.75f, 0.25f)); }
            Fire(r, t, 0.99f, 2.30f, new Color(1f, 0.75f, 0.35f));
        }

        private static void DrawGodFinalK(Run r, float t)
        {
            int n = t < 0.10f ? 0 : (t < 0.60f ? 1 : (t < 1.30f ? 3 : (t < 2.85f ? 1 : 0)));
            Keep(r, true);
            Pose(r, r.Actor, n, Vector2.Zero, false, 1f, 0f);
            float gg = Bump(t, 0.15f, 0.65f);
            for (int i = 0; i < 2; i++)
            {
                Burst(r.PalmGlow[i], r.Palm + new Vector2((-4f - 10f * i) * r.Side, -6f + 12f * i) * r.Bm, (0.18f + 0.05f * Mathf.Sin(t * 40f + i)) * gg * r.Bm, new Color(1f, 0.85f, 0.3f, 0.95f * gg));
            }
            if (t < 0.65f) { PullSparks(r, t, r.Palm, 0.15f, 0.65f, new Color(1f, 0.85f, 0.3f)); }
            KiBall(r, t, 0.64f, 1.20f, 2.85f, GodPath, GodCup, GodBall);
            if (t >= 0.65f && t < 1.30f) { PullSparks(r, t, r.Cupped, 0.70f, 1.28f, new Color(0.55f, 0.85f, 1f)); }
            float blen = Fire(r, t, 1.38f, 2.85f, new Color(0.75f, 0.9f, 1f));
            // the golden ki winding round the wave
            float fade = Win(t, 2.60f, 2.85f);
            if (t < 1.42f || fade >= 1f || r.Winds == null) { return; }
            VegetaMod.VegetaCode.Presentation.VegetaKiWinds.Set(r.Winds, r.Muzzle, r.Side, blen, Mathf.Abs(r.EdgeX - r.Muzzle.X) + 300f * r.Bm, r.Bm, t, Smooth(Win(t, 1.38f, 1.98f)), fade, GodR1, GodBall);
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
            if (GodotObject.IsInstanceValid(r.Root)) { r.Root.QueueFree(); }
        }
    }
}
