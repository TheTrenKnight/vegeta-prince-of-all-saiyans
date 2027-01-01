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
        private const float Fine = 8f;
        private const float StandScale = 0.176f;  // Vegeta's sprite scale (for another character's size)
        private const float ItK = 0.3372f;

        private static readonly System.Collections.Generic.Dictionary<Creature, Run> s_runs = new System.Collections.Generic.Dictionary<Creature, Run>();

        // the game resets the fight (VegetaFightReset): the old fight's creatures are let go
        public static void ForgetFights() { s_runs.Clear(); }
        private const float SafetyNet = 20f;
        private const float Longest = Length + SafetyNet + 0.7f;

        private static readonly string[] Names = { "veg_out", "goku_out", "veg_up", "goku_up", "veg_ha", "goku_ha", "goku_it_salute" };

        private sealed class Run
        {
            public CanvasItem Hold;
            public Color HoldColor;
            public Node2D Root;
            public Sprite2D Vd, Gd, Him;
            public VegetaDanceKi Ki;
            public Polygon2D[] Streaks;
            public ColorRect Flash;
            public Texture2D[] Pics;
            public bool Flip;
            public float F;
            public Vector2 Feet;
            public bool Done;
            public bool Revealed;
            public bool Waited;         // the flash was reached before the fusion was done
            public float Shown = -1f;   // when his own sprite came
            public Sprite2D Real;
            public Creature Who;

            public Texture2D Pic(string name) { return Pics[Array.IndexOf(Names, name)]; }
            public float Mirror(float x) { return Flip ? -x : x; }
        }

        private const float VegOut = -8.85f, GokuOut = 12.1f;   // so their feet stand on the spot, not the middle of the drawing with the arm held out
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
                scale = FullSize(creature, node, scale);
                r.F = Mathf.Abs(scale.X) / PreviewScale;
                r.Root = new Node2D();
                r.Root.Name = "VegetaFusionDance";
                r.Root.TopLevel = true;
                r.Root.ZIndex = 5;
                node.GetParent().AddChild(r.Root);
                Node2D behind = new Node2D(); r.Root.AddChild(behind);
                r.Him = Piece(r.Root, false);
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
                Node2D before = new Node2D(); r.Root.AddChild(before);
                r.Ki = new VegetaDanceKi(r.Root, behind, before, r.Feet, r.Flip ? -1f : 1f, r.F / VegetaFusionKi.F);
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
                t.TweenMethod(Callable.From<float>(x => Draw(r, x)), 0f, Longest, Longest);   // Draw ends it, normally at Length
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

        // his fusion animation is on the screen (the scouter bar is away meanwhile)
        internal static bool Playing(Creature creature) { return creature != null && s_runs.ContainsKey(creature); }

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

        private static void Put(Run r, Sprite2D s, string name, float dx, float k)
        {
            Texture2D tex = r.Pic(name);
            float sc = SheetK * r.F * k / (name == "goku_it_salute" ? 1f : Fine);
            s.Texture = tex;
            s.Scale = new Vector2(sc, sc);
            s.Visible = true;
            s.Position = r.Feet + new Vector2(r.Mirror(dx * r.F), -tex.GetHeight() * sc / 2f);
        }

        internal static Vector2 FullSize(Creature creature, NCreature node, Vector2 scale)
        {
            if (creature.HasPower<VegetaGreatApePower>() && node.Visuals.DefaultScale > 1f) { scale /= node.Visuals.DefaultScale; }
            float now = node.Visuals.DefaultScale > 0f ? Mathf.Abs(node.Visuals.Scale.X) / node.Visuals.DefaultScale : 1f;
            if (now < 0.05f || !creature.HasPower<MegaCrit.Sts2.Core.Models.Powers.ShrinkPower>()) { return scale; }
            node.ScaleTo(1f, 0.4);
            return scale / now;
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
                if (!r.Revealed && t >= RevealAt) { r.Waited = true; if (t >= Length + SafetyNet) { r.Revealed = true; } }
                if (r.Shown < 0f && r.Revealed && t >= RevealAt) { r.Shown = r.Waited ? t : RevealAt; }
                float off = r.Shown >= 0f ? RevealAt + t - r.Shown : Mathf.Min(t, RevealAt);
                if (off >= Length) { Finish(r); return; }
                r.Vd.Visible = false; r.Gd.Visible = false;
                r.Vd.Modulate = Colors.White; r.Gd.Modulate = Colors.White;
                float shake = VegetaDanceKi.Shake(t);
                r.Root.Position = new Vector2(Mathf.Sin(t * 70f), Mathf.Cos(t * 53f)) * (shake * r.F);
                // Vegeta: his real sprite until 0.45, fading into the dance; hidden until Gogeta is revealed
                if (t < 0.55f)
                {
                    float c = Win(t, 0.45f, 0.55f);
                    Hold(r, 1f - c);
                    if (c > 0f) { Put(r, r.Vd, "veg_out", VegOut, 1f); r.Vd.Modulate = new Color(1f, 1f, 1f, c); }
                }
                else { Hold(r, r.Revealed && t >= RevealAt ? 1f : 0f); }
                if (t >= 0.55f && t < VegetaDanceKi.One)
                {
                    if (t < 1.15f) { Put(r, r.Vd, "veg_out", VegOut, 1f); Put(r, r.Gd, "goku_out", GX + GokuOut, 1f); }
                    else if (t < 1.70f) { Put(r, r.Vd, "veg_up", 6f, 1f); Put(r, r.Gd, "goku_up", GX - 6f, 1f); }
                    else
                    {
                        float lit = VegetaDanceKi.Lit(t);
                        Put(r, r.Vd, "veg_ha", VegetaDanceKi.VegetaX(t), 1f); r.Vd.Modulate = new Color(lit, lit, lit);
                        Put(r, r.Gd, "goku_ha", VegetaDanceKi.GokuX(t), 1f); r.Gd.Modulate = new Color(lit, lit, lit);
                    }
                }
                // Goku: Instant Transmission in (0.20-0.32), a thin bright line opening into him
                if (t >= 0.45f && t < 0.55f) { Put(r, r.Gd, "goku_out", GX + GokuOut, 1f); }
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
                // the ki between them, the figure of light, Gogeta (VegetaDanceKi). From the flash on his own sprite is shown under this overlay; a copy of it stands in front of the
                // ribbons that pass behind him.
                bool there = r.Revealed && t >= RevealAt;
                Sprite2D shown = there ? (r.Real != null ? r.Real : VegetaGogetaStandIn.Find(r.Who)) : null;
                r.Him.Visible = shown != null && GodotObject.IsInstanceValid(shown) && shown.Visible && shown.IsInsideTree();
                if (r.Him.Visible)
                {
                    r.Him.Texture = shown.Texture; r.Him.FlipH = shown.FlipH; r.Him.Material = shown.Material; r.Him.Modulate = shown.Modulate;
                    r.Him.GlobalPosition = shown.GlobalPosition; r.Him.Scale = shown.GlobalScale;
                }
                r.Ki.Draw(t, off, there);
                if (GodotObject.IsInstanceValid(r.Flash))
                {
                    r.Flash.Color = new Color(1f, 1f, 1f, 0.88f * Mathf.Clamp(Win(t, 3.06f, 3.19f) - Win(t, 3.21f, 3.46f), 0f, 1f));
                }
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
