using System;
using System.Threading;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using VegetaMod.VegetaCode.Cards;
using VegetaMod.VegetaCode.Characters;
using VegetaMod.VegetaCode.Presentation;

namespace VegetaMod.VegetaCode.Powers
{
    // The fusion dance before Gogeta appears.
    // Pictures: res://Vegeta/Images/Charui/vegeta_fusion_<piece>.png.
    // In-game test fix: his real sprite stays hidden after the flash until Fuse calls Reveal (the fusion is done and his sprite is
    // Gogeta's), not at a fixed time; a 4 s safety net shows it anyway if Reveal never comes.
    public static class VegetaFusionDance
    {
        private const string Dir = "res://Vegeta/Images/Charui/vegeta_fusion_";
        public const float RevealAt = 3.2f;
        public const float Length = 3.8f;
        private const float PreviewScale = 0.088f;
        private const float SheetK = 1.21f;
        private const float GX = 190f;            // Goku stands this far toward the enemies
        private const float SheetMid = 150f;
        private const float StandScale = 0.176f;  // Vegeta's sprite scale (for another character's size)
        private const float ItK = 0.3372f;

        private static readonly System.Collections.Generic.Dictionary<Creature, Run> s_runs = new System.Collections.Generic.Dictionary<Creature, Run>();

        // the game resets the fight (VegetaFightReset): the old fight's creatures are let go
        public static void ForgetFights() { s_runs.Clear(); }
        private const float SafetyNet = 4f;

        private static readonly string[] Names = { "veg_out", "goku_out", "veg_up", "goku_up", "veg_ha", "goku_ha", "glow", "swirl", "goku_it_salute" };

        private sealed class Run
        {
            public CanvasItem Hold;
            public Color HoldColor;
            public Node2D Root;
            public Sprite2D Vd, Gd, Fx, Fx2, Burst;
            public Polygon2D[] Streaks;
            public ColorRect Flash;
            public Texture2D[] Pics;
            public bool Flip;
            public float F;
            public Vector2 Feet;
            public bool Done;
            public bool Revealed;
            public Sprite2D Real;
            public Creature Who;

            public Texture2D Pic(string name) { return Pics[Array.IndexOf(Names, name)]; }
            public float Mirror(float x) { return Flip ? -x : x; }
        }

        private static float Win(float t, float a, float b) { return Mathf.Clamp((t - a) / (b - a), 0f, 1f); }
        private static float Bump(float t, float a, float b) { return Mathf.Sin(Win(t, a, b) * Mathf.Pi); }
        private static float EaseOut(float x) { return 1f - (1f - x) * (1f - x); }

        // starts the dance; returns how long until Gogeta should be there (0 = not played)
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
                Run r = new Run();
                r.Pics = pics;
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
                    r.Feet = visuals.GlobalPosition;     // = Vegeta's stand spot + half his sprite (VegetaGogetaStandIn)
                }
                r.F = Mathf.Abs(scale.X) / PreviewScale;
                r.Root = new Node2D();
                r.Root.Name = "VegetaFusionDance";
                r.Root.TopLevel = true;
                r.Root.ZIndex = 5;
                node.GetParent().AddChild(r.Root);
                r.Vd = Piece(r.Root, r.Flip);
                r.Gd = Piece(r.Root, r.Flip);
                r.Streaks = new Polygon2D[10];
                for (int i = 0; i < r.Streaks.Length; i++)
                {
                    Polygon2D s = new Polygon2D();
                    s.Color = new Color(1f, 0.95f, 0.75f, 0f);
                    s.Material = Additive();
                    r.Root.AddChild(s);
                    r.Streaks[i] = s;
                }
                r.Fx = Piece(r.Root, r.Flip);
                r.Fx2 = Piece(r.Root, r.Flip);
                r.Burst = Piece(r.Root, false);
                r.Burst.Texture = Radial();
                r.Burst.Material = Additive();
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
                GD.PrintErr("[Vegeta] fusion dance skipped: " + ex.Message);
                return 0f;
            }
        }

        public static Task Wait(float seconds)
        {
            return seconds <= 0f ? Task.CompletedTask : Cmd.CustomScaledWait(seconds, seconds, false, default(CancellationToken));
        }

        private static Sprite2D Piece(Node parent, bool flip)
        {
            Sprite2D s = new Sprite2D();
            s.Centered = true;
            s.FlipH = flip;
            s.Visible = false;
            parent.AddChild(s);
            return s;
        }

        // one shared additive material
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
            g.Offsets = new float[] { 0f, 0.4f, 1f };
            g.Colors = new Color[] { new Color(1f, 1f, 1f, 1f), new Color(1f, 0.9f, 0.5f, 0.5f), new Color(1f, 0.8f, 0.3f, 0f) };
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

        private static void Put(Run r, Sprite2D s, string name, float dx, float k)
        {
            Texture2D tex = r.Pic(name);
            float sc = SheetK * r.F * k;
            s.Texture = tex;
            s.Scale = new Vector2(sc, sc);
            s.Visible = true;
            s.Position = r.Feet + new Vector2(r.Mirror(dx * r.F), -tex.GetHeight() * sc / 2f);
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
                r.Vd.Visible = false; r.Gd.Visible = false; r.Fx.Visible = false; r.Fx2.Visible = false;
                r.Vd.Modulate = Colors.White; r.Gd.Modulate = Colors.White; r.Fx.Modulate = Colors.White; r.Fx2.Modulate = Colors.White;
                float mid = GX * 0.5f;
                // Vegeta: his real sprite until 0.45, fading into the dance; hidden until Gogeta is revealed
                if (t < 0.55f)
                {
                    float c = Win(t, 0.45f, 0.55f);
                    Hold(r, 1f - c);
                    if (c > 0f) { Put(r, r.Vd, "veg_out", 0f, 1f); r.Vd.Modulate = new Color(1f, 1f, 1f, c); }
                }
                else { Hold(r, r.Revealed && t >= RevealAt ? 1f : 0f); }
                if (t >= 0.55f && t < 2.20f)
                {
                    if (t < 1.15f) { Put(r, r.Vd, "veg_out", 0f, 1f); Put(r, r.Gd, "goku_out", GX, 1f); }
                    else if (t < 1.70f) { Put(r, r.Vd, "veg_up", 6f, 1f); Put(r, r.Gd, "goku_up", GX - 6f, 1f); }
                    else
                    {
                        float s = 1f - EaseOut(Win(t, 1.70f, 1.90f));
                        Put(r, r.Vd, "veg_ha", mid + (15f + 69f - SheetMid) * SheetK - 24f * s, 1f);
                        Put(r, r.Gd, "goku_ha", mid + (152f + 66f - SheetMid) * SheetK + 24f * s, 1f);
                    }
                    float glowIn = Win(t, 2.05f, 2.20f);
                    r.Vd.Modulate = new Color(1f, 1f, 1f, 1f - glowIn);
                    r.Gd.Modulate = new Color(1f, 1f, 1f, 1f - glowIn);
                }
                // Goku: Instant Transmission in (0.20-0.32), a thin bright line opening into him
                if (t >= 0.45f && t < 0.55f) { Put(r, r.Gd, "goku_out", GX, 1f); }
                if (t >= 0.20f && t < 0.45f)
                {
                    Put(r, r.Gd, "goku_it_salute", GX, ItK);
                    float u = Win(t, 0.20f, 0.32f);
                    float k = SheetK * r.F * ItK;
                    float h = r.Gd.Texture.GetHeight();
                    r.Gd.Scale = new Vector2(k * Mathf.Lerp(0.03f, 1f, EaseOut(u)), k * (1.15f - 0.15f * u));
                    r.Gd.Position = new Vector2(r.Gd.Position.X, r.Feet.Y - h * r.Gd.Scale.Y / 2f);
                    float b = 1f - u;
                    r.Gd.Modulate = new Color(1f + 1.5f * b, 1f + 1.4f * b, 1f + 1f * b);
                }
                Vector2 spot = r.Feet + new Vector2(r.Mirror(GX * r.F), -90f * r.F);
                for (int i = 0; i < r.Streaks.Length; i++)
                {
                    Polygon2D s = r.Streaks[i];
                    float q = (float)i / r.Streaks.Length;
                    Vector2 c = spot + new Vector2((Mathf.PosMod(q * 7.3f, 1f) - 0.5f) * 60f, (Mathf.PosMod(q * 3.1f, 1f) - 0.5f) * 60f) * r.F;
                    float len = (70f + 40f * Mathf.PosMod(q * 5.7f, 1f)) * r.F, wid = 4f * r.F;
                    s.Polygon = VegetaShapePool.Quad(c + new Vector2(0f, -len / 2f), c + new Vector2(wid / 2f, 0f), c + new Vector2(0f, len / 2f), c + new Vector2(-wid / 2f, 0f));
                    s.Color = new Color(1f, 0.95f, 0.75f, 0.9f * Bump(t, 0.17f + 0.008f * i, 0.34f + 0.008f * i));
                }
                if (t >= 2.05f && t < 2.75f)
                {
                    Put(r, r.Fx, "glow", mid + (24f + 132f - SheetMid) * SheetK, 1f + 0.03f * Mathf.Sin(t * 40f));
                    r.Fx.Modulate = new Color(1f, 1f, 1f, Win(t, 2.05f, 2.20f) * (1f - Win(t, 2.60f, 2.75f)));
                }
                if (t >= 2.60f && t < RevealAt)
                {
                    Put(r, r.Fx2, "swirl", mid, Mathf.Lerp(1f, 1.25f, Win(t, 2.60f, RevealAt)));
                    float b = Win(t, 2.75f, 3.10f);
                    r.Fx2.Modulate = new Color(1f + 1.5f * b, 1f + 1.5f * b, 1f + 1.2f * b, Win(t, 2.60f, 2.75f));
                }
                if (GodotObject.IsInstanceValid(r.Flash))
                {
                    r.Flash.Color = new Color(1f, 1f, 1f, 0.9f * Win(t, 2.95f, RevealAt) * (1f - Win(t, 3.30f, Length)));
                }
                float bb = Win(t, RevealAt, Length);
                r.Burst.Visible = bb > 0f && bb < 1f;
                r.Burst.Position = r.Feet + new Vector2(r.Mirror(Mathf.Lerp(mid, 0f, bb) * r.F), -90f * r.F);
                r.Burst.Scale = Vector2.One * Mathf.Lerp(0.6f, 2.8f, bb) * r.F;
                r.Burst.Modulate = new Color(1f, 1f, 1f, 1f - bb);
            }
            catch (Exception ex)
            {
                GD.PrintErr("[Vegeta] fusion dance frame failed: " + ex.Message);
                r.Done = true;
                Hold(r, 1f);
                if (GodotObject.IsInstanceValid(r.Root)) { r.Root.QueueFree(); }
            }
        }

        // the dance is over: the overlay goes; his sprite stays hidden until Reveal (or the safety net)
        private static void Finish(Run r)
        {
            if (r.Done) { return; }
            r.Done = true;
            if (GodotObject.IsInstanceValid(r.Root)) { r.Root.QueueFree(); }
            if (r.Revealed) { Restore(r); return; }
            SceneTree tree = Engine.GetMainLoop() as SceneTree;
            if (tree != null) { tree.CreateTimer(SafetyNet, true, false, false).Timeout += delegate { if (!r.Revealed) { r.Revealed = true; Restore(r); } }; }
        }

        // the fusion is done (VegetaGogetaPower.Fuse): show his sprite (now Gogeta's)
        public static void Reveal(Creature creature)
        {
            Run r;
            if (creature == null || !s_runs.TryGetValue(creature, out r)) { return; }
            r.Revealed = true;
            if (r.Done) { Restore(r); }   // otherwise Draw shows him once the flash is reached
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
            if (r.Who != null) { VegetaSpriteChooser.Show(r.Who); }
        }
    }
}
