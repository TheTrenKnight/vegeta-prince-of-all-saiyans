using System;
using System.Reflection;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.ValueProps;
using VegetaMod.VegetaCode.Characters;
using VegetaMod.VegetaCode.Powers;
using VegetaMod.VegetaCode.Cards;
using VegetaMod.VegetaCode.Patches;

namespace VegetaMod.VegetaCode.Presentation
{
    // The animation runs on its own top-level overlay copied from his sprite's on-screen transform; his real sprite is held
    // invisible meanwhile, so the form change underneath (Strength, scale back to 1, base idle) is not seen. Timeline after the hit:
    // 0.27 s a short white slash across the tail base; 0.33 s the tail comes off (spins away, falls, fades), sparks at the stump;
    // 0.65 s the ape glows white and shrinks toward base size; 1.2 s flash + ground ring, his real sprite returns in the base hurt
    // pose with the glow fading; 2.0 s recover frame; 2.4 s idle.
    // Tail images: built once from the Great Ape hurt pose: pixels inside TailPoly that are tail-coloured (brown, or the black
    // outline), beyond the cut (Cut, along TailDir) = the severed piece; the rest stays, with a pale cut face just behind the cut.
    public static class VegetaTailCut
    {
        public const int BreakDamage = 15;
        private const string ApeHurt = "res://Vegeta/Images/Charui/vegeta_combat_model_great_ape_hurt_pose.png";
        private const string BaseHurt = "res://Vegeta/Images/Charui/vegeta_combat_model_hurt_pose.png";
        private const string BaseRecover = "res://Vegeta/Images/Charui/vegeta_combat_model_frame_hurt_4_recover.png";
        private const float PreviewK = 0.1305f;
        private static readonly Vector2 Cut = new Vector2(700f, 1112f);
        private static readonly Vector2 TailDir = new Vector2(-0.97f, 0.24f);
        private static readonly Vector2[] TailPoly =
        {
            new Vector2(735, 1050), new Vector2(620, 1045), new Vector2(520, 1080), new Vector2(420, 1165), new Vector2(355, 1230),
            new Vector2(310, 1330), new Vector2(298, 1430), new Vector2(320, 1492), new Vector2(385, 1534), new Vector2(460, 1518),
            new Vector2(506, 1466), new Vector2(532, 1392), new Vector2(560, 1304), new Vector2(608, 1236), new Vector2(652, 1208),
            new Vector2(690, 1186), new Vector2(725, 1142), new Vector2(735, 1122)
        };

        private static ImageTexture s_body;
        private static ImageTexture s_tail;
        private static Vector2 s_tailCenter;

        public static void Prepare()
        {
            Callable.From(new Action(delegate
            {
                try { BuildImages(); }
                catch (Exception ex) { VegetaMod.VegetaCode.Characters.VegetaLog.Caught(ex, "VegetaTailCut"); }
            })).CallDeferred();
        }

        public static void ForgetFights() { s_body = null; s_tail = null; }
        // ------------------------------------------------------------ the break (replaces VegetaGreatApePower.AfterDamageReceived)
        public static async Task Break(VegetaGreatApePower self, PlayerChoiceContext choiceContext, Creature target, DamageResult result, ValueProp props, Creature dealer, CardModel cardSource)
        {
            Creature owner = self.Owner;
            if (target != owner || result == null || result.UnblockedDamage < BreakDamage || owner.Player == null)
            {
                return;
            }
            if (VegetaEgoPower.IsSelfInflicted(owner.Player, dealer, cardSource))
            {
                return;
            }
            Flash(self);
            if (!owner.IsDead)
            {
                Play(owner);
            }
            await PowerCmd.Remove<VegetaGreatApePower>(owner);
        }

        private static void Flash(PowerModel power)
        {
        	VegetaPowerCode.FlashPower(power);
        }

        // ------------------------------------------------------------ the animation
        private sealed class Run
        {
            public Creature Creature;
            public Sprite2D Real;
            public Node2D Root;
            public Sprite2D Body;
            public bool Flip;
            public float F;
            public Vector2 Feet;          // on-screen feet point (bottom centre of the sprite)
            public Vector2 StartScale;
            public bool Hidden = true;

            public void Hold(float unused)
            {
                if (Hidden && GodotObject.IsInstanceValid(Real))
                {
                    Real.Modulate = new Color(1f, 1f, 1f, 0f);
                }
            }

            public Vector2 Local(Vector2 texPx)   // a point of the 2048 texture -> on-screen position on the body
            {
                Vector2 p = texPx - new Vector2(1024f, 1024f);
                if (Flip) { p.X = -p.X; }
                return Body.Position + p * Body.Scale;
            }

            public float Mirror(float x) { return Flip ? -x : x; }
        }

        private static Sprite2D SpriteOf(Creature c, out NCreature node)
        {
            node = NCombatRoom.Instance != null ? NCombatRoom.Instance.GetCreatureNode(c) : null;
            return (node != null && node.Visuals != null) ? node.Visuals.GetNodeOrNull<Sprite2D>("StaticModel") : null;
        }

        public static void Play(Creature creature)
        {
            try
            {
                NCreature node;
                Sprite2D real = SpriteOf(creature, out node);
                if (real == null || !real.IsInsideTree() || node.GetParent() == null)
                {
                    return;
                }
                if (!BuildImages())
                {
                    return;
                }
                Run r = new Run();
                r.Creature = creature;
                r.Real = real;
                r.Flip = real.FlipH;
                r.Root = new Node2D();
                r.Root.Name = "VegetaTailCut";
                r.Root.TopLevel = true;
                r.Root.ZIndex = 5;
                node.GetParent().AddChild(r.Root);
                r.Body = new Sprite2D();
                r.Body.Texture = ResourceLoader.Load<Texture2D>(ApeHurt, null, ResourceLoader.CacheMode.Reuse);
                r.Body.Centered = true;
                r.Body.FlipH = r.Flip;
                r.Body.Position = real.GlobalPosition;
                r.Body.Scale = real.GlobalScale;
                r.Root.AddChild(r.Body);
                r.StartScale = r.Body.Scale;
                r.F = Mathf.Abs(r.Body.Scale.X) / PreviewK;
                r.Feet = r.Body.Position + new Vector2(0f, 1024f * r.Body.Scale.Y);

                // his real sprite: invisible until the reveal; newer pose timers stand down (balanced again at the end)
                VegetaPoseEventAndVfxFixes.Bump(real, ApeHurt, 2.4f);
                Tween hold = r.Root.CreateTween();
                hold.TweenMethod(Callable.From<float>(r.Hold), 0f, 1f, 1.25f);

                // a white impact flash on the ape
                r.Body.Modulate = new Color(2.2f, 2.2f, 2.2f);
                Tween t0 = r.Body.CreateTween();
                t0.TweenProperty(r.Body, "modulate", Colors.White, 0.18f);

                At(r, 0.27f, 0);
                At(r, 0.33f, 1);
                At(r, 0.65f, 2);
                At(r, 1.2f, 3);
                At(r, 2.0f, 4);
                At(r, 2.4f, 5);
            }
            catch (Exception ex)
            {
                GD.PrintErr("[Vegeta] tail cut skipped: " + ex.Message);
            }
        }

        private static void At(Run r, float seconds, int step)
        {
            SceneTree tree = r.Real.GetTree();
            if (tree == null)
            {
                return;
            }
            tree.CreateTimer(seconds, true, false, false).Timeout += delegate { Step(r, step); };
        }

        private static void Step(Run r, int step)
        {
            try
            {
                switch (step)
                {
                    case 0: Slash(r); break;
                    case 1: Sever(r); break;
                    case 2: GlowAndShrink(r); break;
                    case 3: Reveal(r); break;
                    case 4: Recover(r); break;
                    default: Finish(r); break;
                }
            }
            catch (Exception ex)
            {
                GD.PrintErr("[Vegeta] tail cut step " + step + " failed: " + ex.Message);
            }
        }

        private static CanvasItemMaterial Additive()
        {
            CanvasItemMaterial m = new CanvasItemMaterial();
            m.BlendMode = CanvasItemMaterial.BlendModeEnum.Add;
            return m;
        }

        private static void Free(Node n)
        {
            if (n != null && GodotObject.IsInstanceValid(n))
            {
                n.QueueFree();
            }
        }

        private static void FreeAfter(Tween t, Node n)
        {
            t.Finished += delegate { Free(n); };
        }

        // 0.27 s: a short blade across the tail base
        private static void Slash(Run r)
        {
            if (!GodotObject.IsInstanceValid(r.Root)) { return; }
            Vector2 c = r.Local(Cut);
            Vector2 n = new Vector2(-TailDir.Y, TailDir.X);
            if (r.Flip) { n.X = -n.X; }
            Sprite2D blade = new Sprite2D();
            blade.Texture = VegetaFxKit.KiShard();
            blade.Material = Additive();
            blade.Rotation = n.Angle();
            float len = 48f, thick = 12f;
            blade.Position = c - n * 22f * r.F;
            blade.Scale = new Vector2(256f * 0.08f * r.F / len, 24f * 0.7f * r.F / thick);
            blade.Modulate = new Color(1f, 1f, 0.92f, 0f);
            r.Root.AddChild(blade);
            Tween t = blade.CreateTween();
            t.SetParallel(true);
            t.TweenProperty(blade, "modulate:a", 1f, 0.04f);
            t.TweenProperty(blade, "position", c + n * 22f * r.F, 0.1f).SetTrans(Tween.TransitionType.Expo).SetEase(Tween.EaseType.Out);
            t.TweenProperty(blade, "scale", new Vector2(256f * 0.36f * r.F / len, 24f * 0.45f * r.F / thick), 0.1f);
            t.Chain().TweenProperty(blade, "modulate:a", 0f, 0.12f);
            FreeAfter(t, blade);
        }

        // 0.33 s: the tail comes off
        private static void Sever(Run r)
        {
            if (!GodotObject.IsInstanceValid(r.Root)) { return; }
            r.Body.Texture = s_body;
            Sprite2D piece = new Sprite2D();
            piece.Texture = s_tail;
            piece.Centered = true;
            piece.FlipH = r.Flip;
            piece.Scale = r.Body.Scale;
            piece.Position = r.Local(s_tailCenter);
            r.Root.AddChild(piece);
            float f = r.F;
            Tween t = piece.CreateTween();
            t.SetParallel(true);
            t.TweenProperty(piece, "position:x", piece.Position.X + r.Mirror(-70f * f), 0.9f).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.Out);
            t.TweenProperty(piece, "position:y", piece.Position.Y - 30f * f, 0.25f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
            t.TweenProperty(piece, "position:y", r.Feet.Y + 6f * f, 0.6f).SetDelay(0.25f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
            t.TweenProperty(piece, "rotation", r.Mirror(-2.4f), 0.85f).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.Out);
            t.TweenProperty(piece, "modulate:a", 0f, 0.35f).SetDelay(0.95f);
            FreeAfter(t, piece);
            Vector2 c = r.Local(Cut);
            Burst(r, c, new Color(1f, 0.95f, 0.75f), 0.8f, 0.25f);
            for (int i = 0; i < 9; i++)
            {
                Spark(r, c, new Color(1f, 0.85f, 0.5f));
            }
        }

        // 0.65 s: glow white and shrink toward base size, feet on the ground
        private static void GlowAndShrink(Run r)
        {
            if (!GodotObject.IsInstanceValid(r.Root)) { return; }
            Vector2 endScale = r.StartScale / VegetaGreatApeVisuals.GiantScale * 1.05f;
            Vector2 endPos = r.Feet - new Vector2(0f, 1024f * endScale.Y);
            Tween t = r.Body.CreateTween();
            t.SetParallel(true);
            t.TweenProperty(r.Body, "modulate", new Color(3f, 3f, 3.2f), 0.45f).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.In);
            t.TweenProperty(r.Body, "scale", endScale, 0.55f).SetDelay(0.05f).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.In);
            t.TweenProperty(r.Body, "position", endPos, 0.55f).SetDelay(0.05f).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.In);
            Sprite2D halo = Glow(r, r.Feet + new Vector2(0f, -150f * r.F), new Color(1f, 0.95f, 0.8f, 0f), new Vector2(2.5f, 3.5f));
            Tween h = halo.CreateTween();
            h.SetParallel(true);
            h.TweenProperty(halo, "modulate:a", 0.75f, 0.5f);
            h.TweenProperty(halo, "scale", new Vector2(1.4f, 2f) * r.F, 0.55f);
            h.Chain().TweenProperty(halo, "modulate:a", 0f, 0.3f);
            FreeAfter(h, halo);
        }

        // 1.2 s: flash, the overlay goes, his real sprite returns in the base hurt pose
        private static void Reveal(Run r)
        {
            r.Hidden = false;
            Free(r.Body);
            Sprite2D s = r.Real;
            if (GodotObject.IsInstanceValid(s))
            {
                ulong id = s.GetInstanceId();
                VegetaCombatPresentation.GalickGunPoseOriginalTextures.Remove(id);   // no older pose may put the ape back
                // the Great Ape's aura shader still sits on the sprite and tints the base pose purple / lime: drop it
                // (Finish -> VegetaSpriteChooser.Show puts the right aura back for his new look)
                VegetaAura.Stop(s);
                s.Material = null;
                // leftover crossfade copies of the ape (the game's hurt reaction) would show as a ghost behind him
                foreach (Node child in s.GetChildren(false))
                {
                    Sprite2D old = child as Sprite2D;
                    if (old != null && old.Texture != null && old.Texture.ResourcePath != null && old.Texture.ResourcePath.Contains("great_ape"))
                    {
                        old.QueueFree();
                    }
                }
                string hurt = VegetaSpriteChooser.HurtPose(r.Creature);
                Texture2D tex = ResourceLoader.Load<Texture2D>(string.IsNullOrEmpty(hurt) ? BaseHurt : hurt, null, ResourceLoader.CacheMode.Reuse);
                if (tex != null && !r.Creature.IsDead)
                {
                    s.Texture = tex;
                }
                s.Modulate = Colors.White;
                // the white glow fading off him: an additive copy on top (brightening the sprite itself tints it purple)
                Sprite2D shine = new Sprite2D();
                shine.Name = "VegetaTailCutShine";
                shine.Texture = s.Texture;
                shine.Centered = s.Centered;
                shine.Offset = s.Offset;
                shine.FlipH = s.FlipH;
                shine.Material = Additive();
                shine.Modulate = new Color(1f, 1f, 1f, 0.9f);
                s.AddChild(shine);
                Tween t = shine.CreateTween();
                t.TweenProperty(shine, "modulate:a", 0f, 0.45f).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.Out);
                FreeAfter(t, shine);
            }
            if (!GodotObject.IsInstanceValid(r.Root)) { return; }
            Burst(r, r.Feet + new Vector2(0f, -110f * r.F), new Color(1f, 0.97f, 0.88f), 2.6f, 0.35f);
            Sprite2D ring = new Sprite2D();
            ring.Texture = VegetaFxKit.KiRing();
            ring.Material = Additive();
            ring.Position = r.Feet + new Vector2(0f, -2f * r.F);
            ring.Scale = new Vector2(0.4f, 0.12f) * r.F;
            ring.Modulate = new Color(1f, 0.95f, 0.85f, 0.9f);
            r.Root.AddChild(ring);
            Tween rt = ring.CreateTween();
            rt.SetParallel(true);
            rt.TweenProperty(ring, "scale", new Vector2(3.2f, 0.8f) * r.F, 0.45f).SetTrans(Tween.TransitionType.Expo).SetEase(Tween.EaseType.Out);
            rt.TweenProperty(ring, "modulate:a", 0f, 0.45f);
            FreeAfter(rt, ring);
        }

        // 2.0 s: the recover frame (base only)
        private static void Recover(Run r)
        {
            Sprite2D s = r.Real;
            if (!GodotObject.IsInstanceValid(s) || r.Creature.IsDead || r.Creature.HasPower<VegetaGreatApePower>())
            {
                return;
            }
            string hurt = VegetaSpriteChooser.HurtPose(r.Creature);
            if (hurt == BaseHurt && ResourceLoader.Exists(BaseRecover, ""))
            {
                s.Texture = ResourceLoader.Load<Texture2D>(BaseRecover, null, ResourceLoader.CacheMode.Reuse);
            }
        }

        // 2.4 s: idle again; the pose counter bumped at the start is balanced, the overlay goes
        private static void Finish(Run r)
        {
            Sprite2D s = r.Real;
            if (GodotObject.IsInstanceValid(s))
            {
                ulong id = s.GetInstanceId();
                VegetaCombatPresentation.GalickGunPoseOriginalTextures.Remove(id);
                VegetaPoseEventAndVfxFixes.RestoreIfLatest(s, false);
                s.Modulate = Colors.White;
            }
            if (r.Creature != null && !r.Creature.IsDead)
            {
                VegetaSpriteChooser.Show(r.Creature);
            }
            Free(r.Root);
        }

        // ------------------------------------------------------------ small effects
        private static Sprite2D Glow(Run r, Vector2 at, Color col, Vector2 scale)
        {
            Sprite2D s = new Sprite2D();
            s.Texture = VegetaFxKit.KiGlow();
            s.Material = Additive();
            s.Position = at;
            s.Modulate = col;
            s.Scale = scale * r.F;
            r.Root.AddChild(s);
            return s;
        }

        private static void Burst(Run r, Vector2 at, Color col, float size, float life)
        {
            Sprite2D s = Glow(r, at, new Color(col.R, col.G, col.B, 1f), Vector2.One * size * 0.3f);
            Tween t = s.CreateTween();
            t.SetParallel(true);
            t.TweenProperty(s, "scale", Vector2.One * size * r.F, life).SetTrans(Tween.TransitionType.Expo).SetEase(Tween.EaseType.Out);
            t.TweenProperty(s, "modulate:a", 0f, life);
            FreeAfter(t, s);
        }

        private static void Spark(Run r, Vector2 at, Color col)
        {
            Sprite2D p = new Sprite2D();
            p.Texture = VegetaFxKit.Dot();
            p.Material = Additive();
            p.Position = at;
            p.Modulate = new Color(col.R, col.G, col.B, 1f);
            float size = (float)GD.RandRange(0.4, 0.8) * 0.5f * r.F;
            p.Scale = new Vector2(size, size);
            r.Root.AddChild(p);
            Vector2 dir = Vector2.FromAngle((float)GD.RandRange(-Math.PI, 0.3));
            if (r.Flip) { dir.X = -dir.X; }
            Tween t = p.CreateTween();
            t.SetParallel(true);
            t.TweenProperty(p, "position", at + dir * (float)GD.RandRange(30.0, 70.0) * r.F, 0.35f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
            t.TweenProperty(p, "modulate:a", 0f, 0.35f);
            FreeAfter(t, p);
        }

        // ------------------------------------------------------------ tail images (built once)
        private static bool InPoly(float x, float y)
        {
            bool inside = false;
            for (int i = 0, j = TailPoly.Length - 1; i < TailPoly.Length; j = i++)
            {
                Vector2 a = TailPoly[i], b = TailPoly[j];
                if ((a.Y > y) != (b.Y > y) && x < (b.X - a.X) * (y - a.Y) / (b.Y - a.Y) + a.X)
                {
                    inside = !inside;
                }
            }
            return inside;
        }

        private static bool TailColoured(byte r, byte g, byte b, byte a)
        {
            if (a < 128)
            {
                return false;
            }
            int v = Math.Max(r, Math.Max(g, b));
            if (v < 36)
            {
                return true;                                  // black outline
            }
            return r > b + 10 && g < r * 0.82f;               // brown (not grey, blue or yellow)
        }

        private static bool BuildImages()
        {
            if (s_body != null && s_tail != null)
            {
                return true;
            }
            Texture2D src = ResourceLoader.Load<Texture2D>(ApeHurt, null, ResourceLoader.CacheMode.Reuse);
            if (src == null)
            {
                return false;
            }
            Image img = src.GetImage();
            if (img == null)
            {
                return false;
            }
            if (img.IsCompressed())
            {
                img.Decompress();
            }
            // the smooth pictures are packed with smaller copies, some without the full-size one: one plain picture in the size the game shows
            if (img.HasMipmaps()) { img.ClearMipmaps(); }
            img.Convert(Image.Format.Rgba8);
            if (img.GetWidth() != src.GetWidth()) { img.Resize(src.GetWidth(), src.GetHeight(), Image.Interpolation.Lanczos); }
            int w = img.GetWidth(), h = img.GetHeight();
            byte[] data = img.GetData();
            byte[] body = (byte[])data.Clone();
            int x0 = 290, y0 = 1040, rw = 530, rh = 500;
            byte[] tail = new byte[rw * rh * 4];
            double sx = 0, sy = 0; int n = 0;
            for (int y = y0; y < y0 + rh && y < h; y++)
            {
                for (int x = x0; x < x0 + rw && x < w; x++)
                {
                    if (!InPoly(x, y) || (x - Cut.X) * TailDir.X + (y - Cut.Y) * TailDir.Y <= 0f)
                    {
                        continue;
                    }
                    int k = (y * w + x) * 4;
                    if (data[k + 3] == 0) { continue; }   // only tail lies inside the outline past the cut: its soft edge goes too
                    int q = ((y - y0) * rw + (x - x0)) * 4;
                    tail[q] = data[k]; tail[q + 1] = data[k + 1]; tail[q + 2] = data[k + 2]; tail[q + 3] = data[k + 3];
                    body[k] = 0; body[k + 1] = 0; body[k + 2] = 0; body[k + 3] = 0;
                    sx += x; sy += y; n++;
                }
            }
            if (n == 0)
            {
                return false;
            }
            // a pale cut face on the stump, just behind the cut
            for (int y = 1040; y < 1220; y++)
            {
                for (int x = 620; x < 800; x++)
                {
                    float d = (x - Cut.X) * TailDir.X + (y - Cut.Y) * TailDir.Y;
                    int k = (y * w + x) * 4;
                    if (d > -10f && d <= 0f && InPoly(x, y) && TailColoured(data[k], data[k + 1], data[k + 2], data[k + 3]))
                    {
                        body[k] = 219; body[k + 1] = 158; body[k + 2] = 133; body[k + 3] = 255;
                    }
                }
            }
            s_body = ImageTexture.CreateFromImage(Image.CreateFromData(w, h, false, Image.Format.Rgba8, body));
            s_tailCenter = new Vector2((float)(sx / n), (float)(sy / n));
            // the tail re-centred on its centre of mass, so it spins around it
            int ox = (int)s_tailCenter.X - x0, oy = (int)s_tailCenter.Y - y0;
            int size = 2 * Math.Max(Math.Max(ox, rw - ox), Math.Max(oy, rh - oy));
            byte[] sq = new byte[size * size * 4];
            int dx = size / 2 - ox, dy = size / 2 - oy;
            for (int y = 0; y < rh; y++)
            {
                Array.Copy(tail, y * rw * 4, sq, ((y + dy) * size + dx) * 4, rw * 4);
            }
            s_tail = ImageTexture.CreateFromImage(Image.CreateFromData(size, size, false, Image.Format.Rgba8, sq));
            GD.Print("[Vegeta] tail cut images built: " + n + " tail pixels");
            return true;
        }
    }
}
