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
    // Gogeta's defusion.
    // Goku wears his halo (baked into his pictures, the same halo as our Gogeta pictures).
    // Another character who fused gets it too: it starts from their Gogeta stand-in (VegetaGogetaStandIn) and their own body is held
    // invisible instead, then fades in at the end the way Vegeta's sprite does.
    // - the fusion runs out: 0-0.55 his current picture brightens white -> 0.55 base Vegito (his standing picture), trembling from
    //   0.75 -> 1.05-1.30 he burns white and stretches -> 1.30-1.85 the two are thrown apart (from here as Gogeta's)
    // Hurt frames: his current form's (VegetaVegitoHurt's), on his sprite's canvas.
    public static class VegetaDefusion
    {
        private const string Dir = "res://Vegeta/Images/Charui/vegeta_defusion_";
        public const float Length = 3.5f;
        public const float DeathReveal = 2.15f;
        private const float PreviewScale = 0.088f;
        private const float SheetPerSprite = 2040f / 440f;
        private const int HaloPad = 24;        // rows added on top of Goku's pictures for the halo

        private static readonly string[] Names =
        {
            "splitting", "split_apart", "vegeta_thrown", "goku_thrown", "vegeta_fall", "goku_fall",
            "vegeta_land", "goku_land", "vegeta_sit", "goku_sit", "goku_it_salute", "goku_it_focus"
        };

        private sealed class Run
        {
            public Creature Creature;
            public Sprite2D Real;         // Vegeta's sprite (null for another character)
            public CanvasItem Hold;       // what stays invisible until the reveal: Vegeta's sprite, or the other character's own body
            public Color HoldColor;
            public Node2D Root;
            public Sprite2D Veg;
            public Sprite2D Gok;
            public Sprite2D Brow;
            public VegetaFusionKi Ki;
            public Polygon2D[] Streaks;
            public ColorRect Flash;
            public CanvasLayer Layer;
            public Texture2D Start;
            public Texture2D[] Pics;
            public bool Died;
            public bool Flip;
            public float F;
            public float K;
            public Vector2 Feet;
            public Vector2 StartScale;
            public bool Done;
            public bool Down;             // a dying Vegeta's real sprite has reached his defeat picture (shown from then on)
            public bool Vegito;
            public Texture2D Base;        // base Vegito's / Gogeta's standing picture
            public Texture2D[] Hurt;      // his current form's three hurt frames (his canvas)

            public Texture2D Pic(string name) { return Pics[Array.IndexOf(Names, name)]; }
            public float Mirror(float x) { return Flip ? -x : x; }
        }

        private static Sprite2D SpriteOf(Creature c, out NCreature node)
        {
            node = NCombatRoom.Instance != null ? NCombatRoom.Instance.GetCreatureNode(c) : null;
            return (node != null && node.Visuals != null) ? node.Visuals.GetNodeOrNull<Sprite2D>("StaticModel") : null;
        }

        // starts the animation; returns how long it runs (0 = not played). Call it before the form change.
        public static float Play(Creature creature, bool died)
        {
            return Play(creature, died, false);
        }

        public static float Play(Creature creature, bool died, bool vegito)
        {
            try
            {
                NCreature node;
                Sprite2D real = SpriteOf(creature, out node);
                bool vegeta = VegetaSpriteChooser.IsVegeta(creature);
                // another character who fused: the animation starts from their Gogeta stand-in, and their own body is what comes
                // back at the end
                Sprite2D source = vegeta ? real : VegetaGogetaStandIn.Find(creature);
                CanvasItem hold = vegeta ? (CanvasItem)real : VegetaGogetaStandIn.Body(creature);
                if (source == null || hold == null || !source.IsInsideTree() || node == null || node.GetParent() == null)
                {
                    return 0f;
                }
                if (!vegeta) { real = null; }
                Texture2D[] pics = new Texture2D[Names.Length];
                for (int i = 0; i < Names.Length; i++)
                {
                    string path = Dir + (vegito && Names[i].StartsWith("goku", StringComparison.Ordinal) ? "vegito_" : "") + Names[i] + ".png";
                    if (!ResourceLoader.Exists(path, "")) { return 0f; }
                    pics[i] = ResourceLoader.Load<Texture2D>(path, null, ResourceLoader.CacheMode.Reuse);
                }
                string basePath = "res://Vegeta/Images/Charui/vegeta_combat_model_" + (vegito ? "vegito" : "gogeta") + ".png";
                if (!ResourceLoader.Exists(basePath, "")) { return 0f; }
                Run r = new Run();
                r.Base = ResourceLoader.Load<Texture2D>(basePath, null, ResourceLoader.CacheMode.Reuse);
                if (vegito)
                {
                    string start = source.Texture != null ? source.Texture.ResourcePath : "";
                    string form = start.Contains("_vegito_super_saiyan_4") ? "vegito_ssj4" : start.Contains("_vegito_blue") ? "vegito_blue"
                        : start.Contains("_vegito_super_saiyan") ? "vegito_ssj" : "vegito";
                    r.Hurt = new Texture2D[3];
                    for (int i = 0; i < 3; i++)
                    {
                        string path = "res://Vegeta/Images/Charui/vegeta_combat_model_frame_" + form + "_hurt_" + (i + 1) + ".png";
                        if (!ResourceLoader.Exists(path, "")) { return 0f; }
                        r.Hurt[i] = ResourceLoader.Load<Texture2D>(path, null, ResourceLoader.CacheMode.Reuse);
                    }
                    r.Vegito = true;
                }
                r.Creature = creature;
                r.Real = real;
                r.Hold = hold;
                r.HoldColor = vegeta ? Colors.White : hold.Modulate;
                r.Died = died;
                r.Pics = pics;
                r.Flip = source.FlipH;
                r.Start = source.Texture;
                r.Root = new Node2D();
                r.Root.Name = "VegetaDefusion";
                r.Root.TopLevel = true;
                r.Root.ZIndex = 5;
                node.GetParent().AddChild(r.Root);
                r.StartScale = source.GlobalScale;
                r.F = Mathf.Abs(r.StartScale.X) / PreviewScale;
                r.K = Mathf.Abs(r.StartScale.Y) * SheetPerSprite;
                r.Feet = source.GlobalPosition + new Vector2(0f, 1024f * r.StartScale.Y);

                Texture2D glow = Radial();
                Node2D behind = new Node2D();
                r.Root.AddChild(behind);
                r.Veg = Piece(r.Root, r.Flip);
                r.Gok = Piece(r.Root, r.Flip);
                r.Streaks = new Polygon2D[10];
                for (int i = 0; i < r.Streaks.Length; i++)
                {
                    Polygon2D s = new Polygon2D();
                    s.Color = new Color(1f, 0.95f, 0.75f, 0f);
                    s.Material = Additive();
                    r.Root.AddChild(s);
                    r.Streaks[i] = s;
                }
                r.Brow = Piece(r.Root, false);
                r.Brow.Texture = glow;
                r.Brow.Material = Additive();
                Node2D before = new Node2D();
                r.Root.AddChild(before);
                r.Ki = new VegetaFusionKi(r.Root, behind, before, r.Feet, r.Flip ? -1f : 1f, r.F / VegetaFusionKi.F, false);
                r.Layer = new CanvasLayer();
                r.Layer.Layer = 50;
                r.Root.AddChild(r.Layer);
                r.Flash = new ColorRect();
                r.Flash.Color = new Color(1f, 1f, 1f, 0f);
                r.Flash.MouseFilter = Control.MouseFilterEnum.Ignore;
                r.Flash.Size = source.GetViewportRect().Size;
                r.Layer.AddChild(r.Flash);

                // his real sprite: invisible meanwhile; newer pose timers stand down (balanced again at the end)
                if (real != null) { VegetaPoseEventAndVfxFixes.Bump(real, real.Texture != null ? real.Texture.ResourcePath : null, Length); }
                if (!vegeta) { VegetaGogetaStandIn.Release(creature); }   // the overlay now shows the stand-in's picture
                Draw(r, 0f);
                Tween t = r.Root.CreateTween();
                t.TweenMethod(Callable.From<float>(x => Draw(r, x)), 0f, Length, Length);
                t.Finished += delegate { Finish(r); };
                return Length;
            }
            catch (Exception ex)
            {
                GD.PrintErr("[Vegeta] defusion skipped: " + ex.Message);
                return 0f;
            }
        }

        // waits out the animation (the turn goes on once he is back on his feet)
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

        private static float Win(float t, float a, float b) { return Mathf.Clamp((t - a) / (b - a), 0f, 1f); }
        private static float Bump(float t, float a, float b) { return Mathf.Sin(Win(t, a, b) * Mathf.Pi); }

        private static float Rows(string name) { return name == "splitting" ? 422f : (name == "split_apart" ? 356f : (name == "vegeta_thrown" ? 315f : (name == "goku_thrown" ? 370f : 0f))); }

        private static void Put(Run r, Sprite2D s, string name, float dx, float dy)
        {
            Texture2D tex = r.Pic(name);
            s.Texture = tex;
            float rows = Rows(name), k = rows > 0f ? r.K * rows / tex.GetHeight() : r.K;
            s.Scale = new Vector2(k, k);
            s.Visible = true;
            s.Position = r.Feet + new Vector2(r.Mirror(dx * r.F), dy * r.F - tex.GetHeight() * k / 2f);
        }

        private static void Show(Run r, float alpha)
        {
            if (GodotObject.IsInstanceValid(r.Hold)) { r.Hold.Modulate = new Color(r.HoldColor.R, r.HoldColor.G, r.HoldColor.B, r.HoldColor.A * alpha); }
        }

        private static void Draw(Run r, float t)
        {
            if (r.Done || !GodotObject.IsInstanceValid(r.Root)) { return; }
            try
            {
                Sprite2D veg = r.Veg, gok = r.Gok;
                MegaCrit.Sts2.Core.Nodes.Screens.Overlays.NOverlayStack over = MegaCrit.Sts2.Core.Nodes.Screens.Overlays.NOverlayStack.Instance;
                r.Root.ZIndex = over != null && over.ScreenCount > 0 ? 0 : 5;
                veg.Visible = false;
                gok.Visible = false;
                veg.Modulate = Colors.White;
                gok.Modulate = Colors.White;
                float e = 0f;
                if (r.Died && !r.Down && t >= DeathReveal) { r.Down = IsDown(r); }
                bool realShown = r.Died && r.Down;
                if (r.Vegito && t < 1.85f) { e = VegitoStart(r, veg, gok, t); }
                else if (t < 0.55f)
                {
                    // his current picture, brightening white
                    veg.Texture = r.Start;
                    veg.Scale = r.StartScale;
                    veg.Position = r.Feet - new Vector2(0f, 1024f * r.StartScale.Y);
                    veg.Visible = r.Start != null;
                    float w = Win(t, 0.30f, 0.55f);
                    veg.Modulate = new Color(1f + 3f * w, 1f + 3f * w, 1f + 3f * w);
                }
                else if (t < 1.05f)
                {
                    float tr = Mathf.Sin(t * 90f) * 2f * Win(t, 0.75f, 1.05f);
                    OnCanvas(r, veg, r.Base, tr, 0f, 1f + 3f * (1f - Win(t, 0.55f, 0.75f)), 1f);
                }
                else if (t < 1.30f)
                {
                    Put(r, veg, "splitting", 60f * r.K / r.F, 6f - 33f * r.K / r.F);   // Vegeta's half stays where Gogeta stood
                    e = 2f;
                }
                else if (t < 1.55f)
                {
                    Put(r, veg, "split_apart", 70f * r.K / r.F, -20f * r.K / r.F);
                    e = 5f * (1f - Win(t, 1.30f, 1.55f));
                }
                else if (t < 1.85f)
                {
                    float p = Win(t, 1.55f, 1.85f);
                    Put(r, veg, "vegeta_thrown", -40f * p, -40f - 30f * p);
                    Put(r, gok, "goku_thrown", 150f + 50f * p, -30f - 30f * p);
                }
                else if (t < 2.15f)
                {
                    float p = Win(t, 1.85f, 2.15f);
                    Put(r, veg, "vegeta_fall", -40f + 20f * p, -70f * (1f - p * p));
                    Put(r, gok, "goku_fall", 200f + 10f * p, -60f * (1f - p * p));
                }
                else if (t < 2.55f)
                {
                    if (!r.Died) { Put(r, veg, "vegeta_land", 0f, 4f); }
                    else if (!r.Down) { Put(r, veg, "vegeta_fall", -20f, 0f); }
                    Put(r, gok, "goku_land", 210f, 4f);
                    e = 4f * (1f - Win(t, 2.15f, 2.35f));
                }
                else
                {
                    if (r.Died && !r.Down) { Put(r, veg, "vegeta_fall", -20f, 0f); }
                    if (!r.Died)
                    {
                        // head down, then he is up: his real sprite fades in over the sitting picture
                        Put(r, veg, "vegeta_sit", 0f, 4f);
                        float c = Win(t, 3.25f, 3.45f);
                        veg.Modulate = new Color(1f, 1f, 1f, 1f - c);
                        Show(r, c);
                        realShown = c > 0f;
                    }
                    if (t < 2.75f) { Put(r, gok, "goku_sit", 210f, 4f); }   // sitting, hand at his head
                    else if (t < 2.85f) { Put(r, gok, "goku_it_salute", 210f, 4f); }   // stands: two fingers to the forehead
                    else if (t < 3.04f)
                    {
                        // the focus, then Instant Transmission: pinches into a bright line, bottom stays put
                        Put(r, gok, "goku_it_focus", 210f, 4f);
                        float u = Win(t, 2.94f, 3.04f);
                        float bottom = gok.Position.Y + gok.Texture.GetHeight() * r.K / 2f;
                        gok.Scale = new Vector2(r.K * Mathf.Lerp(1f, 0.03f, u * u), r.K * (1f + 0.15f * u));
                        gok.Position = new Vector2(gok.Position.X, bottom - gok.Texture.GetHeight() * gok.Scale.Y / 2f);
                        gok.Modulate = new Color(1f + 1.5f * u, 1f + 1.4f * u, 1f + 1f * u);
                    }
                }
                if (!realShown) { Show(r, 0f); }
                else if (r.Died) { Show(r, 1f); }

                // brow flash at his fingers (salute / focus), then vertical speed streaks where he stood
                bool focus = t >= 2.85f;
                Texture2D pose = r.Pic(focus ? "goku_it_focus" : "goku_it_salute");
                Vector2 fing = focus ? new Vector2(101f, 144f) : new Vector2(80f, 92f);   // his fingertips in the picture (px, halo pad included)
                Vector2 head = r.Feet + new Vector2(r.Mirror(210f * r.F + (fing.X - pose.GetWidth() / 2f) * r.K), 4f * r.F - (pose.GetHeight() - fing.Y) * r.K);
                r.Brow.Visible = t > 2.74f && t < 3.04f;
                r.Brow.Position = head;
                r.Brow.Scale = Vector2.One * (0.08f + 0.025f * Mathf.Sin(t * 40f)) * Bump(t, 2.75f, 3.00f) * r.F;
                r.Brow.Modulate = new Color(1f, 0.85f, 0.4f, Bump(t, 2.75f, 3.02f));
                float sitH = pose.GetHeight() - HaloPad;
                Vector2 spot = r.Feet + new Vector2(r.Mirror(210f * r.F), 4f * r.F - sitH * r.K / 2f);
                for (int i = 0; i < r.Streaks.Length; i++)
                {
                    Polygon2D s = r.Streaks[i];
                    float q = (float)i / r.Streaks.Length;
                    Vector2 c = spot + new Vector2((Mathf.PosMod(q * 7.3f, 1f) - 0.5f) * 40f, (Mathf.PosMod(q * 3.1f, 1f) - 0.5f) * 30f) * r.F;
                    float len = (45f + 30f * Mathf.PosMod(q * 5.7f, 1f)) * r.F, wid = 3f * r.F;
                    s.Polygon = VegetaShapePool.Quad(c + new Vector2(0f, -len / 2f), c + new Vector2(wid / 2f, 0f), c + new Vector2(0f, len / 2f), c + new Vector2(-wid / 2f, 0f));
                    s.Color = new Color(1f, 0.95f, 0.75f, 0.9f * Bump(t, 2.95f + 0.01f * i, 3.10f + 0.01f * i));
                }

                // the white screen flash, the shake, the ki
                if (GodotObject.IsInstanceValid(r.Flash))
                {
                    float open = r.Vegito && r.Died ? 0f : 0.7f * (Win(t, 0.40f, 0.55f) - Win(t, 0.55f, 0.80f));
                    float split = r.Vegito ? 0.8f * (Win(t, 1.22f, 1.30f) - Win(t, 1.30f, 1.50f)) : 0f;
                    r.Flash.Color = new Color(1f, 1f, 1f, open + split);
                }
                r.Root.Position = new Vector2(Mathf.Sin(t * 70f), Mathf.Cos(t * 53f)) * e * r.F;
                r.Ki.Split(t, r.Vegito, r.Vegito && r.Died);
            }
            catch (Exception ex)
            {
                GD.PrintErr("[Vegeta] defusion frame failed: " + ex.Message);
                Finish(r);
            }
        }

        private static void OnCanvas(Run r, Sprite2D s, Texture2D tex, float dx, float lift, float l, float stretch)
        {
            s.Texture = tex;
            s.Scale = new Vector2(r.StartScale.X * stretch, r.StartScale.Y);
            s.Position = r.Feet - new Vector2(0f, 1024f * r.StartScale.Y) + new Vector2(r.Mirror(dx * r.F), -lift * r.F);
            s.Modulate = new Color(l, l, l);
            s.Visible = tex != null;
        }

        // Vegito's own start (0 - 1.85 s); returns the shake
        private static float VegitoStart(Run r, Sprite2D veg, Sprite2D gok, float t)
        {
            float burn = Win(t, 1.05f, 1.30f);
            if (t >= 1.30f)
            {
                float p = Win(t, 1.30f, 1.85f);
                Put(r, veg, "vegeta_thrown", -40f * p, -40f - 30f * p);
                Put(r, gok, "goku_thrown", 150f + 50f * p, -30f - 30f * p);
                return 5f * (1f - Win(t, 1.30f, 1.55f));
            }
            float tremble = Mathf.Sin(t * 90f) * 2f * Win(t, 0.75f, 1.05f);
            if (!r.Died)
            {
                if (t < 0.55f) { float w = Win(t, 0.30f, 0.55f); OnCanvas(r, veg, r.Start, 0f, 0f, 1f + 3f * w, 1f); }
                else
                {
                    float w = 1f - Win(t, 0.55f, 0.75f);
                    OnCanvas(r, veg, r.Base, tremble, 0f, 1f + 3f * Mathf.Max(w, burn * burn), 1f + 0.35f * burn * burn);
                }
                return 2f * Win(t, 0.75f, 1.30f);
            }
            if (t < 0.15f) { OnCanvas(r, veg, r.Start, 0f, 0f, 1f, 1f); }
            else if (t < 0.25f) { OnCanvas(r, veg, r.Hurt[0], -6f, 0f, 4f, 1f); }
            else if (t < 0.55f)
            {
                float p = Win(t, 0.25f, 0.55f);
                OnCanvas(r, veg, r.Hurt[1], -30f * Mathf.Sin(p * Mathf.Pi * 0.5f), 20f * Mathf.Sin(p * Mathf.Pi), 1f + 3f * (1f - Win(t, 0.25f, 0.37f)), 1f);
            }
            else { OnCanvas(r, veg, r.Hurt[2], -30f + tremble, 0f, 1f + 3f * burn * burn, 1f + 0.35f * burn * burn); }
            return t >= 0.15f ? 5f * (1f - Win(t, 0.15f, 0.5f)) : 0f;
        }

        // Vegeta's real sprite shows his defeat picture (another character's body: the game's own death animation, by time)
        private static bool IsDown(Run r)
        {
            if (r.Real == null) { return true; }
            if (!GodotObject.IsInstanceValid(r.Real) || r.Real.Texture == null) { return false; }
            string path = r.Real.Texture.ResourcePath;
            return path != null && path.EndsWith("_dead.png", StringComparison.Ordinal);
        }

        private static void Finish(Run r)
        {
            if (r.Done) { return; }
            r.Done = true;
            Sprite2D s = r.Real;
            if (s != null && GodotObject.IsInstanceValid(s))
            {
                VegetaCombatPresentation.GalickGunPoseOriginalTextures.Remove(s.GetInstanceId());
                VegetaPoseEventAndVfxFixes.RestoreIfLatest(s, false);
            }
            if (GodotObject.IsInstanceValid(r.Hold)) { r.Hold.Modulate = r.HoldColor; }
            VegetaGogetaStandIn.Done(r.Creature);
            if (r.Creature != null)
            {
                VegetaSpriteChooser.Show(r.Creature);
            }
            if (GodotObject.IsInstanceValid(r.Root)) { r.Root.QueueFree(); }
        }
    }
}
