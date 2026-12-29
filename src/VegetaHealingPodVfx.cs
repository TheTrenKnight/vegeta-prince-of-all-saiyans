using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Nodes.RestSite;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using VegetaMod.VegetaCode.Patches;
using VegetaMod.VegetaCode.Cards;

namespace VegetaMod.VegetaCode.Presentation
{
    // Medical Machine healing pod.
    public static class VegetaHealingPodVfx
    {
        private const string PodPath = "res://Vegeta/Images/Vfx/vegeta_medical_pod.png";
        private static readonly Vector2 RefModelPos = new Vector2(59f, -126f);
        private const float RefModelScale = 0.18f;
        private static readonly Vector2 PodPos = new Vector2(60f, -150f);
        private const float PodK = 0.7f;
        private static readonly Vector2 Win = new Vector2(-8f, -16f);
        private const float WinR = 88f;
        private static readonly Rect2 Head = new Rect2(330f, 470f, 760f, 820f);
        private const float HeadK = 0.24f;
        private static readonly Color Liq = new Color(0.30f, 0.95f, 0.72f, 1f);
        private const float HealAt = 1.1f;
        private static readonly Dictionary<string, Texture2D> s_tex = new Dictionary<string, Texture2D>();
        private static Material s_add;
        private static readonly Random s_rng = new Random();

        // replaces CreatureCmd.Heal(creature, amount, playAnim) in VegetaMedicalMachine.AfterRoomEntered.
        // If the resting Vegeta is already on screen (checked for up to ~0.5 s), the pod plays and the heal lands as the pod fills.
        public static async Task PodHeal(Creature creature, decimal amount, bool playAnim)
        {
            Player player = (creature != null) ? creature.Player : null;
            SceneTree tree = Engine.GetMainLoop() as SceneTree;
            bool shown = false;
            try
            {
                if (player != null && tree != null && ResourceLoader.Exists(PodPath, ""))
                {
                    NRestSiteCharacter ch = null;
                    for (int i = 0; i < 30 && (ch = FindChar(player)) == null; i++)
                    {
                        await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
                    }
                    if (ch != null)
                    {
                        shown = Pod(ch);
                        if (shown)
                        {
                            await tree.ToSignal(tree.CreateTimer(HealAt, true, false, false), SceneTreeTimer.SignalName.Timeout);
                        }
                    }
                    else
                    {
                        Task watch = WatchAndPlay(player, tree);
                    }
                }
            }
            catch (Exception ex)
            {
                GD.PrintErr("[Vegeta] healing pod skipped: " + ex.Message);
            }
            await CreatureCmd.Heal(creature, amount, playAnim);
        }

        private static async Task WatchAndPlay(Player player, SceneTree tree)
        {
            try
            {
                for (int i = 0; i < 300; i++)
                {
                    NRestSiteCharacter ch = FindChar(player);
                    if (ch != null)
                    {
                        Pod(ch);
                        return;
                    }
                    await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
                }
            }
            catch (Exception ex)
            {
                GD.PrintErr("[Vegeta] healing pod skipped: " + ex.Message);
            }
        }

        private static NRestSiteCharacter FindChar(Player player)
        {
            NRestSiteRoom room = NRestSiteRoom.Instance;
            NRestSiteCharacter ch = (room != null) ? room.GetCharacterForPlayer(player) : null;
            if (ch != null && GodotObject.IsInstanceValid(ch) && ch.IsInsideTree() && Model(ch) != null)
            {
                return ch;
            }
            return null;
        }

        // the in-game rest sprite (added by VegetaCampfireRoomReadyHook), else the vegeta_rest_site.tscn one
        private static Sprite2D Model(NRestSiteCharacter ch)
        {
            Sprite2D s = ch.GetNodeOrNull<Sprite2D>("ControlRoot/VegetaStaticModel");
            return s != null ? s : ch.GetNodeOrNull<Sprite2D>("ControlRoot/StaticModel");
        }

        private static bool Pod(NRestSiteCharacter ch)
        {
            Node cr = ch.GetNodeOrNull("ControlRoot");
            Sprite2D model = Model(ch);
            Texture2D podTex = ResourceLoader.Load<Texture2D>(PodPath, null, ResourceLoader.CacheMode.Reuse);
            if (cr == null || model == null || model.Texture == null || podTex == null)
            {
                return false;
            }
            float k = model.Scale.X / RefModelScale;
            Vector2 podPos = model.Position + (PodPos - RefModelPos) * k;
            Node2D pod = new Node2D();
            pod.Name = "VegetaMedicalPod";
            pod.Position = podPos + new Vector2(0f, 30f * k);
            pod.Scale = Vector2.One * PodK * k * 0.92f;
            pod.Modulate = new Color(1f, 1f, 1f, 0f);
            cr.AddChild(pod);
            Sprite2D art = new Sprite2D();
            art.Texture = podTex;
            pod.AddChild(art);
            // window: clip mask (disc r = WinR) with a dark teal back; inner node back in art pixels
            Sprite2D mask = new Sprite2D();
            mask.Texture = Disc();
            mask.Position = Win;
            mask.Scale = Vector2.One * (WinR / 128f);
            mask.ClipChildren = CanvasItem.ClipChildrenMode.AndDraw;
            mask.SelfModulate = new Color(0.05f, 0.22f, 0.26f, 1f);
            pod.AddChild(mask);
            Node2D inner = new Node2D();
            inner.Scale = Vector2.One * (128f / WinR);
            mask.AddChild(inner);
            Sprite2D head = new Sprite2D();
            AtlasTexture at = new AtlasTexture();
            at.Atlas = model.Texture;
            at.Region = Head;
            head.Texture = at;
            head.TextureFilter = CanvasItem.TextureFilterEnum.LinearWithMipmaps;
            head.Scale = Vector2.One * HeadK;
            head.Position = new Vector2(-2f, -4f);
            inner.AddChild(head);
            Sprite2D liq = Rect(inner, new Color(Liq.R, Liq.G, Liq.B, 0.36f));
            liq.Position = new Vector2(-100f, 100f);
            liq.Scale = new Vector2(200f, 0f);
            Sprite2D surf = Rect(inner, new Color(0.85f, 1f, 0.92f, 0.8f));
            surf.Position = new Vector2(-100f, 100f);
            surf.Scale = new Vector2(200f, 3f);
            Sprite2D shine = new Sprite2D();
            shine.Texture = Soft();
            shine.Material = Additive();
            shine.Modulate = new Color(Liq.R, Liq.G, Liq.B, 0f);
            shine.Scale = Vector2.One * 1.6f;
            inner.AddChild(shine);
            Sprite2D hi = new Sprite2D();
            hi.Texture = Soft();
            hi.Material = Additive();
            hi.Position = Win + new Vector2(-40f, -48f);
            hi.Scale = new Vector2(0.55f, 0.22f);
            hi.Rotation = -0.6f;
            hi.Modulate = new Color(1f, 1f, 1f, 0.55f);
            pod.AddChild(hi);
            Sprite2D rim = new Sprite2D();
            rim.Texture = Ring(256, 0.06f);
            rim.Position = Win;
            rim.Scale = Vector2.One * ((WinR + 4f) / 128f);
            rim.Modulate = new Color(0.55f, 0.92f, 0.95f, 0.9f);
            pod.AddChild(rim);

            Callable fill = Callable.From<float>(delegate(float level)
            {
                if (!GodotObject.IsInstanceValid(liq))
                {
                    return;
                }
                liq.Position = new Vector2(liq.Position.X, level);
                liq.Scale = new Vector2(liq.Scale.X, 100f - level);
                surf.Position = new Vector2(surf.Position.X, level - 1.5f);
            });
            Color modelStart = model.Modulate;
            Tween t = pod.CreateTween();
            t.SetParallel(true);
            // 0 - 0.35 Vegeta fades into the pod; the pod settles in
            t.TweenProperty(model, "modulate:a", 0f, 0.3);
            t.TweenProperty(pod, "modulate:a", 1f, 0.3);
            t.TweenProperty(pod, "position", podPos, 0.35).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
            t.TweenProperty(pod, "scale", Vector2.One * PodK * k, 0.35).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
            // 0.35 - 1.1 liquid fills the window
            t.TweenMethod(fill, 100f, -96f, 0.75).SetDelay(0.35).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
            // 1.1 - 1.9 heal: the liquid shines, his face lights green, + sparks rise
            t.TweenProperty(shine, "modulate:a", 0.7f, 0.25).SetDelay(1.1);
            t.TweenProperty(shine, "modulate:a", 0f, 0.5).SetDelay(1.4);
            t.TweenProperty(head, "modulate", new Color(0.8f, 1.4f, 1f, 1f), 0.25).SetDelay(1.1);
            t.TweenProperty(head, "modulate", Colors.White, 0.5).SetDelay(1.4);
            // 1.9 - 2.45 drain
            t.TweenMethod(fill, -96f, 100f, 0.55).SetDelay(1.9).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.In);
            // 2.5 - 2.9 the pod fades, Vegeta is back
            t.TweenProperty(pod, "modulate:a", 0f, 0.35).SetDelay(2.5);
            t.TweenProperty(model, "modulate:a", modelStart.A, 0.35).SetDelay(2.55);
            t.Chain().TweenCallback(Callable.From(new Action(delegate { Free(pod); })));
            SceneTree tree = Engine.GetMainLoop() as SceneTree;
            if (tree != null)
            {
                for (int i = 0; i < 18; i++)
                {
                    tree.CreateTimer(0.55 + i * 0.07, true, false, false).Timeout += delegate { Bubble(inner); };
                }
                tree.CreateTimer(1.1, true, false, false).Timeout += delegate { Sparks(pod); };
                // safety: Vegeta always comes back even if the pod was freed early
                tree.CreateTimer(3.2, true, false, false).Timeout += delegate
                {
                    if (GodotObject.IsInstanceValid(model) && model.Modulate.A < modelStart.A)
                    {
                        model.Modulate = new Color(model.Modulate.R, model.Modulate.G, model.Modulate.B, modelStart.A);
                    }
                };
            }
            return true;
        }

        private static void Bubble(Node2D inner)
        {
            if (inner == null || !GodotObject.IsInstanceValid(inner))
            {
                return;
            }
            Sprite2D b = new Sprite2D();
            b.Texture = Ring(32, 0.25f);
            b.Modulate = new Color(0.85f, 1f, 0.95f, 0.9f);
            float s = Rand(0.25f, 0.5f);
            b.Scale = new Vector2(s, s);
            b.Position = new Vector2(Rand(-60f, 60f), Rand(60f, 85f));
            inner.AddChild(b);
            float dur = Rand(0.6f, 0.9f);
            Tween tw = b.CreateTween();
            tw.SetParallel(true);
            tw.TweenProperty(b, "position:y", b.Position.Y - Rand(110f, 160f), dur).SetTrans(Tween.TransitionType.Sine);
            tw.TweenProperty(b, "position:x", b.Position.X + Rand(-10f, 10f), dur);
            tw.TweenProperty(b, "modulate:a", 0f, 0.25).SetDelay(dur - 0.25f);
            tw.Chain().TweenCallback(Callable.From(new Action(delegate { Free(b); })));
        }

        private static void Sparks(Node2D pod)
        {
            if (pod == null || !GodotObject.IsInstanceValid(pod))
            {
                return;
            }
            for (int i = 0; i < 10; i++)
            {
                Sprite2D p = new Sprite2D();
                p.Texture = Plus();
                p.Material = Additive();
                p.Modulate = new Color(0.55f, 1f, 0.65f, 0f);
                p.Position = Win + new Vector2(Rand(-150f, 150f), Rand(-60f, 40f));
                p.Scale = Vector2.One * Rand(0.9f, 1.4f);
                pod.AddChild(p);
                Tween tw = p.CreateTween();
                tw.TweenInterval(i * 0.06);
                tw.TweenProperty(p, "modulate:a", 1f, 0.1);
                tw.Parallel().TweenProperty(p, "position:y", p.Position.Y - Rand(130f, 200f), 0.7).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.Out);
                tw.TweenProperty(p, "modulate:a", 0f, 0.25);
                tw.TweenCallback(Callable.From(new Action(delegate { Free(p); })));
            }
        }

        // ------------------------------------------------------------ helpers
        private static float Rand(float a, float b)
        {
            return a + (float)s_rng.NextDouble() * (b - a);
        }

        private static void Free(Node n)
        {
            if (n != null && GodotObject.IsInstanceValid(n))
            {
                n.QueueFree();
            }
        }

        private static Material Additive()
        {
            if (s_add == null)
            {
                CanvasItemMaterial m = new CanvasItemMaterial();
                m.BlendMode = CanvasItemMaterial.BlendModeEnum.Add;
                s_add = m;
            }
            return s_add;
        }

        private static Sprite2D Rect(Node parent, Color c)
        {
            Sprite2D s = new Sprite2D();
            s.Texture = Solid();
            s.Centered = false;
            s.Modulate = c;
            parent.AddChild(s);
            return s;
        }

        private static Texture2D Disc()
        {
            return Make("disc", 256, 0);
        }

        private static Texture2D Soft()
        {
            return Make("soft", 128, 0);
        }

        private static Texture2D Ring(int size, float th)
        {
            return Make("ring" + size + "_" + th, size, th);
        }

        // kind by key: disc (hard edge), soft (radial falloff), ring (band of width th at the edge)
        private static Texture2D Make(string key, int size, float th)
        {
            Texture2D t;
            if (s_tex.TryGetValue(key, out t))
            {
                return t;
            }
            Image img = Image.CreateEmpty(size, size, false, Image.Format.Rgba8);
            float half = size * 0.5f;
            for (int i = 0; i < size; i++)
            {
                for (int j = 0; j < size; j++)
                {
                    float d = new Vector2(j + 0.5f - half, i + 0.5f - half).Length() / half;
                    float a;
                    if (key == "disc")
                    {
                        a = Mathf.Clamp((1f - d) * size * 0.5f, 0f, 1f);
                    }
                    else if (key == "soft")
                    {
                        a = Mathf.Pow(Mathf.Clamp(1f - d, 0f, 1f), 1.8f);
                    }
                    else
                    {
                        a = d < 1f ? Mathf.Clamp(1f - Math.Abs(d - (1f - th)) / th, 0f, 1f) : 0f;
                    }
                    img.SetPixel(j, i, new Color(1f, 1f, 1f, a));
                }
            }
            t = ImageTexture.CreateFromImage(img);
            s_tex[key] = t;
            return t;
        }

        private static Texture2D Solid()
        {
            Texture2D t;
            if (!s_tex.TryGetValue("solid", out t))
            {
                Image img = Image.CreateEmpty(1, 1, false, Image.Format.Rgba8);
                img.SetPixel(0, 0, Colors.White);
                t = ImageTexture.CreateFromImage(img);
                s_tex["solid"] = t;
            }
            return t;
        }

        private static Texture2D Plus()
        {
            Texture2D t;
            if (!s_tex.TryGetValue("plus", out t))
            {
                Image img = Image.CreateEmpty(24, 24, false, Image.Format.Rgba8);
                for (int i = 0; i < 24; i++)
                {
                    for (int j = 0; j < 24; j++)
                    {
                        bool on = (i >= 9 && i < 15) || (j >= 9 && j < 15);
                        img.SetPixel(j, i, new Color(1f, 1f, 1f, on ? 1f : 0f));
                    }
                }
                t = ImageTexture.CreateFromImage(img);
                s_tex["plus"] = t;
            }
            return t;
        }
    }
}
