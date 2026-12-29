using System;
using System.Collections.Generic;
using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using VegetaMod.VegetaCode.Cards;
using VegetaMod.VegetaCode.Characters;
using VegetaMod.VegetaCode.Presentation;

namespace VegetaMod.VegetaCode.Powers
{
    // Vegito's Potara fusion.
    public static class VegetaVegitoFusion
    {
        private const string Dir = "res://Vegeta/Images/Charui/vegeta_vegito_fusion_";
        public const float RevealAt = 4.05f;
        public const float Length = 4.35f;
        private const float PreviewScale = 0.088f;
        private const float FS = 0.40726f;
        private const float GK = 0.4033f;
        private const float GX = 260f;            // Goku stands this far toward the enemies
        private const float Meet = 80f;           // where they meet
        private const float Fly = 125f;           // how high they fly
        private const float StandScale = 0.176f;  // Vegeta's sprite scale (for another character's size)
        private const float SafetyNet = 4.5f;

        private static readonly string[] Names = { "veg_1", "goku_1", "veg_2", "goku_2", "touch", "press", "vegito", "pose" };
        private static readonly string[] Goku = { "res://Vegeta/Images/Charui/vegeta_defusion_vegito_goku_it_focus.png", "res://Vegeta/Images/Charui/vegeta_defusion_vegito_goku_it_salute.png" };

        private static readonly Dictionary<Creature, Run> s_runs = new Dictionary<Creature, Run>();

        // the game resets the fight (VegetaFightReset): the old fight's creatures are let go
        public static void ForgetFights() { s_runs.Clear(); }

        private sealed class Run
        {
            public CanvasItem Hold;
            public Color HoldColor;
            public Node2D Root;
            public Sprite2D A, B, C, Gk;
            public VegetaFusionKi Ki;
            public Sprite2D[] Glints;
            public Polygon2D[] Streaks;
            public ColorRect Flash;
            public Texture2D[] Pics;
            public Texture2D[] GokuPics;
            public bool Flip;
            public float F;
            public Vector2 Feet;
            public bool Done;
            public bool Revealed;
            public float Shown = -1f;   // when his own sprite started to fade in
            public Sprite2D Real;
            public Creature Who;

            public Texture2D Pic(string name) { return Pics[Array.IndexOf(Names, name)]; }
            public float Mirror(float x) { return Flip ? -x : x; }
        }

        private static float Win(float t, float a, float b) { return Mathf.Clamp((t - a) / (b - a), 0f, 1f); }
        private static float Bump(float t, float a, float b) { return Mathf.Sin(Win(t, a, b) * Mathf.Pi); }

        // starts the fusion; returns how long until Vegito should be there (0 = not played)
        public static float Play(Creature creature)
        {
            try
            {
                NCombatRoom room = NCombatRoom.Instance;
                NCreature node = (room != null && creature != null) ? room.GetCreatureNode(creature) : null;
                NCreatureVisuals visuals = node != null ? node.Visuals : null;
                if (visuals == null || node.GetParent() == null || !visuals.IsInsideTree()) { return 0f; }
                Texture2D[] pics = new Texture2D[Names.Length];
                for (int i = 0; i < Names.Length; i++)
                {
                    string path = Dir + Names[i] + ".png";
                    if (!ResourceLoader.Exists(path, "")) { return 0f; }
                    pics[i] = ResourceLoader.Load<Texture2D>(path, null, ResourceLoader.CacheMode.Reuse);
                }
                Texture2D[] goku = new Texture2D[Goku.Length];
                for (int i = 0; i < Goku.Length; i++)
                {
                    if (!ResourceLoader.Exists(Goku[i], "")) { return 0f; }
                    goku[i] = ResourceLoader.Load<Texture2D>(Goku[i], null, ResourceLoader.CacheMode.Reuse);
                }
                Run r = new Run();
                r.Pics = pics;
                r.GokuPics = goku;
                r.Who = creature;
                Sprite2D real = visuals.GetNodeOrNull<Sprite2D>("StaticModel");
                bool vegeta = VegetaSpriteChooser.IsVegeta(creature) && real != null;
                Vector2 scale;
                if (vegeta)
                {
                    r.Hold = real;
                    r.Real = real;
                    r.HoldColor = Colors.White;
                    r.Flip = real.FlipH;
                    scale = real.GlobalScale;
                    r.Feet = real.GlobalPosition + new Vector2(0f, 1024f * scale.Y);
                }
                else
                {
                    Node2D body = visuals.GetCurrentBody();
                    if (body == null) { return 0f; }
                    r.Hold = body;
                    r.HoldColor = body.Modulate;
                    scale = visuals.GlobalScale * StandScale;
                    r.Feet = visuals.GlobalPosition;
                }
                scale = VegetaFusionDance.FullSize(creature, node, scale);
                r.F = Mathf.Abs(scale.X) / PreviewScale;
                r.Root = new Node2D();
                r.Root.Name = "VegetaVegitoFusion";
                r.Root.TopLevel = true;
                r.Root.ZIndex = 5;
                node.GetParent().AddChild(r.Root);
                Node2D behind = new Node2D();
                r.Root.AddChild(behind);
                r.Gk = Piece(r.Root);
                r.Streaks = new Polygon2D[10];
                for (int i = 0; i < r.Streaks.Length; i++)
                {
                    Polygon2D s = new Polygon2D();
                    s.Color = new Color(0.8f, 0.9f, 1f, 0f);
                    s.Material = Additive();
                    r.Root.AddChild(s);
                    r.Streaks[i] = s;
                }
                r.Glints = new Sprite2D[2];
                for (int i = 0; i < 2; i++)
                {
                    r.Glints[i] = Piece(r.Root);
                    r.Glints[i].Texture = Radial();
                    r.Glints[i].Material = Additive();
                }
                r.A = Piece(r.Root);
                r.B = Piece(r.Root);
                r.C = Piece(r.Root);
                Node2D before = new Node2D();
                r.Root.AddChild(before);
                r.Ki = new VegetaFusionKi(r.Root, behind, before, r.Feet, r.Flip ? -1f : 1f, r.F / VegetaFusionKi.F, true);
                CanvasLayer layer = new CanvasLayer();
                layer.Layer = 50;
                r.Root.AddChild(layer);
                r.Flash = new ColorRect();
                r.Flash.Color = new Color(1f, 1f, 1f, 0f);
                r.Flash.MouseFilter = Control.MouseFilterEnum.Ignore;
                r.Flash.Size = visuals.GetViewportRect().Size;
                layer.AddChild(r.Flash);
                if (vegeta) { VegetaPoseEventAndVfxFixes.Bump(real, real.Texture != null ? real.Texture.ResourcePath : null, Length); }
                Draw(r, 0f);
                Tween t = r.Root.CreateTween();
                t.TweenMethod(Callable.From<float>(x => Draw(r, x)), 0f, Length, Length);
                t.Finished += delegate { Finish(r); };
                s_runs[creature] = r;
                return RevealAt;
            }
            catch (Exception ex)
            {
                GD.PrintErr("[Vegeta] Vegito fusion skipped: " + ex.Message);
                return 0f;
            }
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
            float[] offsets = new float[3];
            offsets[0] = 0f; offsets[1] = 0.4f; offsets[2] = 1f;
            g.Offsets = offsets;
            g.Colors = new Color[] { new Color(1f, 1f, 1f, 1f), new Color(1f, 1f, 1f, 0.45f), new Color(1f, 1f, 1f, 0f) };
            GradientTexture2D t = new GradientTexture2D();
            t.Gradient = g;
            t.Fill = GradientTexture2D.FillEnum.Radial;
            t.FillFrom = new Vector2(0.5f, 0.5f);
            t.FillTo = new Vector2(1f, 0.5f);
            t.Width = 256;
            t.Height = 256;
            s_radial = t;
            return t;
        }

        private static Vector2 At(Run r, float dx, float up) { return r.Feet + new Vector2(r.Mirror(dx * r.F), -up * r.F); }

        private static void Put(Run r, Sprite2D s, string name, Vector2 local, Vector2 at, float alpha, float glow, float grow)
        {
            Texture2D tex = r.Pic(name);
            float w = tex.GetWidth(), h = tex.GetHeight();
            float large = name == "vegito" ? h / 456f : (name == "pose" ? h / 408f : 1f);
            float sc = FS * r.F * grow / large;
            local *= large;
            s.Texture = tex;
            s.FlipH = !r.Flip;
            s.Scale = new Vector2(sc, sc);
            float lx = s.FlipH ? w - local.X : local.X;
            s.Position = at - new Vector2(lx - w / 2f, local.Y - h / 2f) * sc;
            s.Modulate = new Color(glow, glow, glow, alpha);
            s.Visible = alpha > 0f;
        }

        private static void Pair(Run r, Sprite2D s, string name, Vector2 box, Vector2 sheetRef, Vector2 at, float alpha, float glow)
        {
            Put(r, s, name, sheetRef - box, at, alpha, glow, 1f);
        }

        private static void Hold(Run r, float alpha)
        {
            if (GodotObject.IsInstanceValid(r.Hold)) { r.Hold.Modulate = new Color(r.HoldColor.R, r.HoldColor.G, r.HoldColor.B, r.HoldColor.A * alpha); }
        }

        private static void Draw(Run r, float t)
        {
            if (r.Done || !GodotObject.IsInstanceValid(r.Root)) { return; }
            try
            {
                r.A.Visible = false; r.B.Visible = false; r.C.Visible = false; r.Gk.Visible = false;
                r.Glints[0].Visible = false; r.Glints[1].Visible = false;
                float e = 0f;
                // his real sprite: Vegeta until 1.10, fading into his flying pose; hidden until Vegito is revealed (then fading in)
                if (t < 1.30f) { Hold(r, 1f - Win(t, 1.10f, 1.30f)); }
                if (r.Shown < 0f && r.Revealed && t >= RevealAt) { r.Shown = t; }
                float back = r.Shown < 0f ? 0f : Win(t, r.Shown, r.Shown + 0.25f);
                if (t >= 1.30f) { Hold(r, back); }
                // Goku: Instant Transmission in (0.25-0.45, a thin bright line opening into him), fingers to the brow, then his salute
                if (t >= 0.25f && t < 1.30f)
                {
                    Texture2D g = r.GokuPics[t < 0.7f ? 0 : 1];
                    float k = GK * r.F;
                    float u = Win(t, 0.25f, 0.45f);
                    float sx = k * Mathf.Lerp(0.03f, 1f, u * u), sy = k * (1f + 0.15f * (1f - u));
                    r.Gk.Texture = g;
                    r.Gk.FlipH = !r.Flip;   // faces Vegeta
                    r.Gk.Scale = new Vector2(sx, sy);
                    r.Gk.Position = At(r, GX, 0f) - new Vector2(0f, g.GetHeight() * sy / 2f);
                    float b = 1f - u;
                    r.Gk.Modulate = new Color(1f + 1.5f * b, 1f + 1.4f * b, 1f + 1f * b, 1f - Win(t, 1.10f, 1.30f));
                    r.Gk.Visible = true;
                }
                Vector2 spot = At(r, GX, 90f);
                for (int i = 0; i < r.Streaks.Length; i++)
                {
                    Polygon2D s = r.Streaks[i];
                    float q = (float)i / r.Streaks.Length;
                    Vector2 c = spot + new Vector2(r.Mirror((Mathf.PosMod(q * 7.3f, 1f) - 0.5f) * 40f), (Mathf.PosMod(q * 3.1f, 1f) - 0.5f) * 30f) * r.F;
                    float len = (45f + 30f * Mathf.PosMod(q * 5.7f, 1f)) * r.F, wid = 3f * r.F;
                    s.Polygon = VegetaShapePool.Quad(c + new Vector2(0f, -len / 2f), c + new Vector2(wid / 2f, 0f), c + new Vector2(0f, len / 2f), c + new Vector2(-wid / 2f, 0f));
                    s.Color = new Color(0.8f, 0.9f, 1f, 0.9f * Bump(t, 0.2f + 0.01f * i, 0.42f + 0.01f * i));
                }
                // the earrings: a gold glint at each one's ear
                if (t >= 0.8f && t < 1.3f)
                {
                    float gl = Mathf.Min(1f, 1.3f * Bump(t, 0.8f, 1.3f));
                    float gs = (0.13f + 0.03f * Mathf.Sin(t * 30f)) * r.F;
                    Vector2[] at = { At(r, 10f, 151f), At(r, GX - 10f, 152f) };
                    for (int i = 0; i < 2; i++)
                    {
                        r.Glints[i].Position = at[i];
                        r.Glints[i].Scale = new Vector2(gs, gs);
                        r.Glints[i].Modulate = new Color(1f, 0.85f, 0.3f, gl);
                        r.Glints[i].Visible = true;
                    }
                }
                // flying waist-first at each other: the pair's middle point goes to Meet; Vegeta starts from his spot, Goku from his
                if (t >= 1.10f && t < 2.05f)
                {
                    float on = Win(t, 1.10f, 1.30f);
                    float p = Win(t, 1.30f, 1.70f); p *= p;
                    float glow = 1f + 1.3f * Win(t, 1.30f, 2.05f);
                    Vector2 mid = At(r, Meet, Fly);
                    if (t < 1.74f)
                    {
                        bool two = t >= 1.60f;
                        Vector2 sheetRef = two ? new Vector2(660f, 160f) : new Vector2(228f, 160f);
                        float dv = (Meet - (351f - 228f) * FS) * (1f - p);
                        float dg = (GX - (Meet + (228f - 124f) * FS)) * (1f - p);
                        Pair(r, r.A, two ? "veg_2" : "veg_1", two ? new Vector2(669f, 22f) : new Vector2(247f, 7f), sheetRef, At(r, Meet - dv, Fly), on, glow);
                        Pair(r, r.B, two ? "goku_2" : "goku_1", two ? new Vector2(449f, 11f) : new Vector2(0f, 7f), sheetRef, At(r, Meet + dg, Fly), on, glow);
                    }
                    else if (t < 1.88f) { Pair(r, r.A, "touch", new Vector2(838f, 23f), new Vector2(993f, 160f), mid, 1f, glow); }
                    else { Pair(r, r.A, "press", new Vector2(1102f, 45f), new Vector2(1300f, 160f), mid, 1f, glow + 1.5f * Win(t, 1.88f, 2.05f)); }
                    e = 1.5f * Win(t, 1.45f, 2.05f);
                }
                // the merge: burst -> figure of light (both living ki, VegetaFusionKi) -> Vegito, the light letting go of him -> his closing pose
                if (t >= 2.84f && t < 3.54f) { Put(r, r.C, "vegito", new Vector2(194f, 442f), At(r, VegetaFusionKi.FigureX(t), 0f), 1f - Win(t, 3.42f, 3.54f), 1f, 1f); }
                if (t >= 3.42f && back < 1f)
                {
                    Put(r, r.B, "pose", new Vector2(212f, 401f), At(r, 0f, 0f), Win(t, 3.42f, 3.54f) * (1f - back), 1f, 1f);
                }
                if (GodotObject.IsInstanceValid(r.Flash))
                {
                    r.Flash.Color = new Color(1f, 1f, 1f, 0.85f * Mathf.Clamp(Win(t, 1.95f, 2.04f) - Win(t, 2.04f, 2.30f), 0f, 1f));
                }
                e += 6f * (Win(t, 2.0f, 2.05f) - Win(t, 2.05f, 2.45f));
                r.Root.Position = new Vector2(Mathf.Sin(t * 70f), Mathf.Cos(t * 53f)) * e * r.F;
                r.Ki.Fusion(t);
            }
            catch (Exception ex)
            {
                GD.PrintErr("[Vegeta] Vegito fusion frame failed: " + ex.Message);
                r.Done = true;
                Hold(r, 1f);
                if (GodotObject.IsInstanceValid(r.Root)) { r.Root.QueueFree(); }
            }
        }

        // the fusion is over: the overlay goes; his sprite stays hidden until Reveal (or the safety net)
        private static void Finish(Run r)
        {
            if (r.Done) { return; }
            r.Done = true;
            if (r.Revealed) { Restore(r); return; }   // otherwise his closing pose waits there
            SceneTree tree = Engine.GetMainLoop() as SceneTree;
            if (tree != null) { tree.CreateTimer(SafetyNet, true, false, false).Timeout += delegate { if (!r.Revealed) { r.Revealed = true; Restore(r); } }; }
        }

        internal static bool Playing(Creature creature) { return creature != null && s_runs.ContainsKey(creature); }

        // the fusion is done (VegetaGogetaPower.FuseCore): his sprite (now Vegito's) fades in from RevealAt
        public static void Reveal(Creature creature)
        {
            Run r;
            if (creature == null || !s_runs.TryGetValue(creature, out r)) { return; }
            r.Revealed = true;
            if (r.Done) { Restore(r); }
        }

        private static void Restore(Run r)
        {
            if (r.Who != null) { s_runs.Remove(r.Who); }
            Sprite2D real = r.Real;
            if (real != null && GodotObject.IsInstanceValid(real))
            {
                VegetaCombatPresentation.GalickGunPoseOriginalTextures.Remove(real.GetInstanceId());
                VegetaPoseEventAndVfxFixes.RestoreIfLatest(real, false);
            }
            Hold(r, 1f);
            if (GodotObject.IsInstanceValid(r.Root))
            {
                Node2D root = r.Root;
                Tween t = root.CreateTween();
                t.TweenProperty(root, new NodePath("modulate:a"), 0f, 0.15);
                t.Finished += delegate { if (GodotObject.IsInstanceValid(root)) { root.QueueFree(); } };
            }
            if (r.Who != null) { VegetaSpriteChooser.Show(r.Who); }
        }
    }
}
