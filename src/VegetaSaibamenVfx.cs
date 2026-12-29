using System;
using System.Collections.Generic;
using System.Reflection;
using Godot;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using VegetaMod.VegetaCode.Characters;
using MegaCrit.Sts2.Core.Nodes.Vfx.Utilities;
using VegetaMod.VegetaCode.Cards;

namespace VegetaMod.VegetaCode.Presentation
{
    public static class VegetaSaibamenVfx
    {
        public const string SaibamanTexturePath = "res://Vegeta/Images/Vfx/vegeta_saibaman.png";
        public const string SaibamanLeapTexturePath = "res://Vegeta/Images/Vfx/vegeta_saibaman_leap.png";

        private const float BaseSpriteScale = 0.176f;
        private const float SaiScale = 0.339f;         // S: 60 % of Vegeta's idle height (211.5 game px)
        private const float LeapScale = 0.4407f;       // L = 1.30 S
        private const float SaiFoot = 626f;            // feet row of vegeta_saibaman.png (438x629)
        private const float SaiVisH = 624f;
        private const float StandChest = 336f;         // feet -> chest of the standing cut-out (texture px)
        private static readonly Vector2 LeapPivot = new Vector2(300f, 200f);   // chest in vegeta_saibaman_leap.png (558x428)
        private static readonly Vector2 HandFromFist = new Vector2(-31f, -4f);  // 1008e fist point -> seed start (base: (925, -16) local)
        private const float PlantBefore = 230f;
        private const float PlantDy = 8f;
        private const float Grav = 2200f;

        private const double SeedT0 = 0.06, SeedUp = 0.165, SeedDown = 0.275, SinkT = 0.14;
        private const double CrackT0 = 0.62, BurstT = 0.86, RiseDur = 0.30, CrouchT = 1.16, JumpT = 1.22;
        private const double FlyUp = 0.22, FlyDown = 0.12, SwapT = 1.30, GrabT = 1.56, BoomT = 1.94, Cling = 0.38, EndT = 2.85;

        private static readonly Color Dirt = new Color(0.38f, 0.28f, 0.18f);
        private static readonly Color DirtDark = new Color(0.24f, 0.17f, 0.11f);
        private static readonly Color Rock = new Color(0.46f, 0.40f, 0.33f);
        private static readonly Color GreenDark = new Color(0.22f, 0.33f, 0.10f);
        private static readonly Color Green = new Color(0.45f, 0.62f, 0.20f);
        private static readonly Color Claw = new Color(0.40f, 0.85f, 0.72f);

        private static readonly float[][] Clods = Table("-170 -230 4 7; -90 -300 3 -6; -30 -340 3 5; 40 -320 4 -8; 110 -280 3 6; 180 -200 4 -5");
        // burst chunks: vx, vy, size, spin, colour (0 Dirt, 1 DirtDark, 2 Rock)
        private static readonly float[][] Chunks = Table("-300 -560 9 6 0; -220 -680 7 -8 1; -150 -760 11 5 2; -90 -820 6 -4 0; -40 -880 8 9 1; 30 -900 10 -7 2; " +
            "80 -840 7 4 0; 140 -780 12 -6 1; 200 -700 6 8 2; 260 -620 9 -5 0; 320 -520 8 7 1; -10 -960 5 -9 2");
        // Saibaman debris: vx, vy, size, spin, colour (3 GreenDark, 4 Green, 5 Claw)
        private static readonly float[][] Debris = Table("-420 -520 8 9 3; -300 -700 6 -7 4; -160 -820 7 6 5; -40 -760 9 -8 3; 90 -800 6 7 4; 220 -720 8 -6 3; " +
            "340 -560 7 8 5; 430 -380 6 -9 4; -470 -300 7 7 3");
        // smaller bursts round the big one: dx, dy, delay
        private static readonly float[][] Lobes = Table("-80 -25 0; 70 -45 0.03; -45 60 0.05; 65 50 0.02; 5 -95 0.06");
        private static readonly Vector2[][] Cracks = {
            new Vector2[] { new Vector2(0, 0), new Vector2(-22, 3), new Vector2(-38, -1), new Vector2(-58, 4), new Vector2(-74, 2) },
            new Vector2[] { new Vector2(0, 0), new Vector2(18, -2), new Vector2(34, 3), new Vector2(52, -1), new Vector2(72, 3) },
            new Vector2[] { new Vector2(0, 0), new Vector2(-10, 6), new Vector2(-24, 10), new Vector2(-31, 15) },
            new Vector2[] { new Vector2(0, 0), new Vector2(12, 6), new Vector2(21, 11), new Vector2(35, 14) },
            new Vector2[] { new Vector2(0, 0), new Vector2(-7, -3), new Vector2(-15, -4) },
            new Vector2[] { new Vector2(0, 0), new Vector2(8, -3), new Vector2(17, -5) } };
        private static readonly Vector2[] ShakePat = {
            new Vector2(1, 0), new Vector2(-1, 0.6f), new Vector2(0.6f, -1), new Vector2(-0.6f, 1), new Vector2(1, 0.6f), new Vector2(-1, -0.6f) };
        private static readonly float[] PolyR = Table("1.0 0.8 1.1 0.85 0.95")[0];
        private static readonly float[] PolyA = Table("0 10 -8 12 -5")[0];

        private const Tween.TransitionType Linear = Tween.TransitionType.Linear;
        private const Tween.TransitionType Sine = Tween.TransitionType.Sine;
        private const Tween.TransitionType Quad = Tween.TransitionType.Quad;
        private const Tween.TransitionType Expo = Tween.TransitionType.Expo;
        private const Tween.TransitionType Back = Tween.TransitionType.Back;
        private const Tween.EaseType In = Tween.EaseType.In;
        private const Tween.EaseType Out = Tween.EaseType.Out;
        private const Tween.EaseType InOut = Tween.EaseType.InOut;

        private const string FlatTintCode = "shader_type canvas_item;\nuniform vec4 tint : source_color = vec4(1.0, 0.97, 0.72, 1.0);\nvoid fragment() {\n\tCOLOR.rgb = tint.rgb;\n}\n";

        private static Shader s_flatTint;
        private static readonly Dictionary<string, Texture2D> s_tex = new Dictionary<string, Texture2D>();
        // replaces TryPlayBigBangAttackVfx(player, cardPlay, visualsRoot, staticModel, DragonTint) in the skill branch
        public static void Saibamen(Player player, CardPlay cardPlay, Node visualsRoot, Sprite2D staticModel, Color? tint)
        {
            try
            {
                Play(player, cardPlay, visualsRoot, staticModel);
            }
            catch (Exception ex)
            {
                GD.PrintErr("[Vegeta][Vfx] Saibamen failed: " + ex.Message);
            }
        }

        private static void Play(Player player, CardPlay cardPlay, Node visualsRoot, Sprite2D staticModel)
        {
            Node2D anchor = visualsRoot as Node2D;
            if (anchor == null || staticModel == null || player == null || !GodotObject.IsInstanceValid(staticModel))
            {
                return;
            }
            Texture2D sai = ResourceLoader.Load<Texture2D>(SaibamanTexturePath);
            Texture2D leapTex = ResourceLoader.Load<Texture2D>(SaibamanLeapTexturePath);
            if (sai == null || leapTex == null)
            {
                GD.PrintErr("[Vegeta][Vfx] Saibamen textures missing");
                return;
            }
            Creature target = Get("ResolvePrimaryBeamTarget", () => VegetaCombatPresentation.ResolvePrimaryBeamTarget(player, cardPlay)) as Creature;
            if (target == null)
            {
                return;
            }
            Vector2 chest;
            if (!Chest(target, out chest))
            {
                return;
            }

            float dir = staticModel.FlipH ? -1f : 1f;
            Vector2 fist = VegetaKiFistFlight.FistFor(null);      // base attack pose fist (VegetaFrames.BaseFist)
            try
            {
                if (player.Creature != null)
                {
                    fist = VegetaKiFistFlight.FistFor(VegetaFormVisuals.ResolveAttackPosePath(player.Creature));
                }
            }
            catch (Exception __caught1) { VegetaMod.VegetaCode.Characters.VegetaLog.Caught(__caught1, "VegetaSaibamenVfx");
            }
            Vector2 handLocal = fist - new Vector2(1024f, 1024f) + HandFromFist;
            Vector2 hand = staticModel.ToGlobal(new Vector2(handLocal.X * dir, handLocal.Y));
            Rect2 rect = staticModel.GetRect();
            float floorY = staticModel.ToGlobal(new Vector2(0f, rect.End.Y)).Y;
            float k = Mathf.Abs(staticModel.GlobalScale.Y) / BaseSpriteScale;
            float S = SaiScale * k;
            float L = LeapScale * k;
            Vector2 P = new Vector2(chest.X - PlantBefore * dir, floorY + PlantDy);
            Vector2 G = chest + new Vector2(-20f * dir, -38f);
            Vector2 Q0 = P + new Vector2(0f, -StandChest * S);

            Node parent = null;
            NCombatRoom room = NCombatRoom.Instance;
            if (room != null && room.CombatVfxContainer != null && GodotObject.IsInstanceValid(room.CombatVfxContainer))
            {
                parent = room.CombatVfxContainer;
            }
            if (parent == null)
            {
                parent = anchor;
            }
            Node2D root = new Node2D();
            root.Name = "VegetaSaibamenFx";
            parent.AddChild(root);
            root.GlobalTransform = Transform2D.Identity;
            Tween tw = root.CreateTween();
            tw.SetParallel(true);
            Build(root, tw, sai, leapTex, hand, P, G, Q0, S, L, dir);
            VegetaMod.VegetaCode.Presentation.VegetaKiSfx.PlayAfter(player.Creature, "vegeta_saibaman", (float)BoomT - 0.31f, 5);
            tw.TweenCallback(Callable.From(new Action(() => Free(root)))).SetDelay(EndT);
        }

        // the whole effect, built into root (global coordinates) on the parallel tween tw; shared with nothing
        private static void Build(Node2D root, Tween tw, Texture2D sai, Texture2D leapTex, Vector2 hand, Vector2 P, Vector2 G, Vector2 Q0, float S, float L, float dir)
        {
            CanvasItemMaterial add = new CanvasItemMaterial();
            add.BlendMode = CanvasItemMaterial.BlendModeEnum.Add;      // = VegetaCombatPresentation.CreateAdditiveMaterial()

            // ground clip: its bottom edge is the ground line P.Y; the seed body and the rising Saibaman are inside it
            Control clip = new Control();
            clip.ClipContents = true;
            clip.Position = new Vector2(P.X - 400f, P.Y - 800f);
            clip.Size = new Vector2(800f, 800f);
            clip.ZIndex = 30;
            clip.MouseFilter = Control.MouseFilterEnum.Ignore;
            root.AddChild(clip);
            Vector2 cp = clip.Position;

            // ---- 1. seed (0.06 - 0.64) ----
            Vector2 land = new Vector2(P.X, P.Y - 5f);
            float apexY = hand.Y - 110f;
            double landT = SeedT0 + SeedUp + SeedDown;   // 0.50
            Sprite2D body = Spr(clip, Radial("seed", 32, "0 0.45 0.8 1",
                new Color[] { new Color(0.92f, 1f, 0.70f, 1f), new Color(0.45f, 0.85f, 0.25f, 1f), new Color(0.18f, 0.45f, 0.10f, 1f), new Color(0.18f, 0.45f, 0.10f, 0f) }),
                hand - cp, new Vector2(0.7f, 0.5f), 1f, 0, null);
            Sprite2D sglow = Spr(root, GreenGlow(), hand, Vector2.One * 0.3f, 0f, 25, add);
            Window(tw, body, SeedT0, landT + SinkT);
            Window(tw, sglow, SeedT0, landT + SinkT);
            Prop(tw, body, "rotation", Mathf.Tau * 2f, SeedUp + SeedDown, SeedT0, Linear, In);
            foreach (Node2D n in new Node2D[] { body, sglow })
            {
                Vector2 off = n == body ? cp : Vector2.Zero;
                Prop(tw, n, "position:x", land.X - off.X, SeedUp + SeedDown, SeedT0, Linear, In);
                Prop(tw, n, "position:y", apexY - off.Y, SeedUp, SeedT0, Quad, Out);
                Prop(tw, n, "position:y", land.Y - off.Y, SeedDown, SeedT0 + SeedUp, Quad, In);
                Prop(tw, n, "position:y", land.Y + 13f - off.Y, SinkT, landT, Quad, In);
            }
            Prop(tw, sglow, "scale", Vector2.One * 0.55f, 0.1, SeedT0, Quad, Out);
            Prop(tw, sglow, "modulate:a", 0.85f, 0.05, SeedT0, Sine, Out);
            Prop(tw, sglow, "modulate:a", 0f, SinkT, landT, Sine, In);
            // trail motes: one every 0.035 s from 0.08, each 0.2 s
            for (int i = 0; i < 12; i++)
            {
                double ts = 0.08 + i * 0.035;
                Sprite2D m = Spr(root, GreenGlow(), SeedPos(ts, hand, land, apexY), Vector2.One * 0.3f, 0.75f, 24, add);
                Window(tw, m, ts, ts + 0.2);
                Prop(tw, m, "scale", Vector2.One * 0.08f, 0.2, ts, Linear, In);
                Prop(tw, m, "modulate:a", 0f, 0.2, ts, Linear, In);
            }

            // ---- 2. plant (0.50 - 1.25) ----
            Sprite2D puff = Spr(root, DustTex(), P + new Vector2(0f, -6f), new Vector2(0.3f, 0.3f), 0.8f, 26, null);
            Window(tw, puff, landT, landT + 0.3);
            Prop(tw, puff, "scale", new Vector2(1.4f, 0.8f), 0.3, landT, Quad, Out);
            Prop(tw, puff, "modulate:a", 0f, 0.3, landT, Sine, In);
            foreach (float[] c in Clods)
            {
                Chunk(root, tw, P + new Vector2(0f, -3f), c[0] * dir, c[1], c[2], c[3] * dir, DirtDark, landT, 0.34, 0.12, 26);
            }
            // ground glow under the cracks
            Sprite2D gglow = Spr(root, GreenGlow(), P + new Vector2(0f, 2f), new Vector2(2.2f, 0.55f), 0f, 21, add);
            Window(tw, gglow, 0.60, 1.25);
            Prop(tw, gglow, "modulate:a", 0.8f, 0.24, 0.60, Sine, In);
            Prop(tw, gglow, "modulate:a", 1f, 0.08, BurstT, Quad, Out);
            Prop(tw, gglow, "scale", new Vector2(3.08f, 0.77f), 0.08, BurstT, Quad, Out);
            Prop(tw, gglow, "modulate:a", 0f, 1.25 - BurstT - 0.08, BurstT + 0.08, Sine, In);
            // cracks: grow 0.3 -> 1 (Expo Out 0.14 from 0.62), tremble 0.70-0.86, fade 0.86-1.10
            Node2D crack = new Node2D();
            crack.Position = P;
            crack.Scale = Vector2.One * 0.3f;
            crack.ZIndex = 22;
            crack.Visible = false;
            root.AddChild(crack);
            foreach (Vector2[] pts in Cracks)
            {
                Line2D edge = new Line2D();
                edge.Points = Mirror(pts, dir);
                edge.Width = 7f;
                edge.DefaultColor = new Color(0.12f, 0.09f, 0.06f, 0.9f);
                edge.JointMode = Line2D.LineJointMode.Round;
                crack.AddChild(edge);
                Line2D core = new Line2D();
                core.Points = Mirror(pts, dir);
                core.Width = 3f;
                core.DefaultColor = new Color(0.55f, 1f, 0.45f, 0f);
                core.SelfModulate = new Color(1f, 1f, 1f, 0.75f);
                core.Material = add;
                core.JointMode = Line2D.LineJointMode.Round;
                crack.AddChild(core);
                Prop(tw, core, "default_color:a", 1f, 0.14, CrackT0, Sine, Out);
                Prop(tw, core, "self_modulate:a", 1f, 0.16, 0.70, Sine, In);
            }
            Window(tw, crack, CrackT0, BurstT + 0.24);
            Prop(tw, crack, "scale", Vector2.One, 0.14, CrackT0, Expo, Out);
            Prop(tw, crack, "modulate:a", 0f, 0.24, BurstT, Sine, In);
            for (int i = 0; i < 5; i++)
            {
                float x = P.X + (i == 4 ? 0f : (i % 2 == 0 ? 3f : -3f));
                Node2D cr = crack;
                tw.TweenCallback(Callable.From(new Action(() => { if (GodotObject.IsInstanceValid(cr)) { cr.Position = new Vector2(x, cr.Position.Y); } }))).SetDelay(0.70 + i * 0.04);
            }

            // ---- 3. burst (0.86) ----
            Sprite2D hole = Spr(root, DarkTex(), P + new Vector2(0f, 3f), new Vector2(1.6f, 0.35f), 0f, 20, null);
            Window(tw, hole, BurstT, 1.98);
            Prop(tw, hole, "modulate:a", 1f, 0.06, BurstT, Quad, Out);
            Prop(tw, hole, "modulate:a", 0f, 0.38, 1.60, Sine, In);
            Sprite2D flash = Spr(root, GreenGlow(), P + new Vector2(0f, -20f), Vector2.One * 0.4f, 1f, 31, add);
            Window(tw, flash, BurstT, BurstT + 0.32);
            Prop(tw, flash, "scale", Vector2.One * 2.6f, 0.32, BurstT, Back, Out);
            Prop(tw, flash, "modulate:a", 0f, 0.32, BurstT, Sine, In);
            foreach (Vector2 o in new Vector2[] { new Vector2(-44f, 0f), new Vector2(0f, -16f), new Vector2(44f, 0f) })
            {
                Sprite2D d = Spr(root, DustTex(), P + new Vector2(o.X * dir, o.Y), Vector2.One * 0.6f, 0.7f, 32, null);
                Window(tw, d, BurstT, BurstT + 0.45);
                Prop(tw, d, "scale", Vector2.One * 1.8f, 0.45, BurstT, Quad, Out);
                Prop(tw, d, "modulate:a", 0f, 0.45, BurstT, Sine, In);
            }
            Color[] rockCols = { Dirt, DirtDark, Rock };
            foreach (float[] c in Chunks)
            {
                Chunk(root, tw, P + new Vector2(0f, -6f), c[0] * dir, c[1], c[2], c[3] * dir, rockCols[(int)c[4]], BurstT, 0.62, 0.2, 28);
            }

            // ---- the Saibaman out of the ground (in the clip): rise 0.86-1.16, crouch 1.16-1.22 ----
            Sprite2D rise = new Sprite2D();
            rise.Texture = sai;
            rise.TextureFilter = CanvasItem.TextureFilterEnum.LinearWithMipmaps;
            rise.Centered = false;
            rise.FlipH = dir < 0f;
            rise.Offset = new Vector2(-sai.GetWidth() * 0.5f, -SaiFoot);
            rise.Position = new Vector2(P.X, P.Y + SaiVisH * S + 10f) - cp;
            rise.Scale = new Vector2(0.86f * S, 1.16f * S);
            rise.Visible = false;
            clip.AddChild(rise);
            Window(tw, rise, BurstT, JumpT);
            Prop(tw, rise, "position:y", P.Y - cp.Y, RiseDur, BurstT, Back, Out);
            Prop(tw, rise, "scale", new Vector2(S, S), RiseDur, BurstT, Quad, Out);
            Prop(tw, rise, "scale", new Vector2(1.12f * S, 0.86f * S), 0.06, CrouchT, Quad, Out);
            // his ground shadow: in 0.96, follows the launch and fades 1.22-1.42
            Sprite2D shadow = Spr(root, DarkTex(), new Vector2(P.X, P.Y + 2f), new Vector2(1.7f, 0.32f), 0f, 21, null);
            Window(tw, shadow, BurstT, JumpT + 0.20);
            Prop(tw, shadow, "modulate:a", 0.55f, 0.12, BurstT + 0.1, Quad, Out);
            Prop(tw, shadow, "position:x", G.X, FlyUp + FlyDown, JumpT, Linear, In);
            Prop(tw, shadow, "scale", new Vector2(1.7f, 0.32f) * 0.6f, 0.20, JumpT, Quad, Out);
            Prop(tw, shadow, "modulate:a", 0f, 0.20, JumpT, Quad, Out);

            // ---- 4. leap (1.22 - 1.56): flight node = his chest, in front of the enemy ----
            Node2D fly = new Node2D();
            fly.Name = "SaibamanFlight";
            fly.Position = Q0;
            fly.ZIndex = 33;
            fly.Visible = false;
            root.AddChild(fly);
            Window(tw, fly, JumpT, BoomT);
            Prop(tw, fly, "position:x", G.X, FlyUp + FlyDown, JumpT, Linear, In);
            Prop(tw, fly, "position:y", G.Y - 45f, FlyUp, JumpT, Quad, Out);
            Prop(tw, fly, "position:y", G.Y, FlyDown, JumpT + FlyUp, Quad, In);
            // (a) standing cut-out: launch stretch, then pulls wide and fades
            Sprite2D stand = new Sprite2D();
            stand.Texture = sai;
            stand.TextureFilter = CanvasItem.TextureFilterEnum.LinearWithMipmaps;
            stand.Centered = false;
            stand.FlipH = dir < 0f;
            stand.Offset = new Vector2(-sai.GetWidth() * 0.5f, -SaiFoot);
            stand.Position = new Vector2(0f, StandChest * S);
            stand.Scale = new Vector2(1.12f * S, 0.86f * S);
            fly.AddChild(stand);
            Prop(tw, stand, "scale", new Vector2(0.9f * S, 1.12f * S), SwapT - JumpT, JumpT, Quad, Out);
            Prop(tw, stand, "rotation", 0.12f * dir, SwapT - JumpT, JumpT, Sine, Out);
            Prop(tw, stand, "scale", new Vector2(1.30f * S, 1.05f * S), 0.10, SwapT, Quad, Out);
            Prop(tw, stand, "modulate:a", 0f, 0.08, SwapT, Linear, In);
            Hide(tw, stand, SwapT + 0.10);
            // (b) leap pose, origin at his chest
            Sprite2D leap = new Sprite2D();
            leap.Texture = leapTex;
            leap.TextureFilter = CanvasItem.TextureFilterEnum.LinearWithMipmaps;
            leap.Centered = false;
            leap.FlipH = dir < 0f;
            leap.Offset = dir > 0f ? -LeapPivot : new Vector2(-(leapTex.GetWidth() - LeapPivot.X), -LeapPivot.Y);
            leap.Scale = new Vector2(0.70f * L, 0.80f * L);
            leap.Rotation = 0.12f * dir;
            leap.Modulate = new Color(1f, 1f, 1f, 0f);
            fly.AddChild(leap);
            Prop(tw, leap, "modulate:a", 1f, 0.06, SwapT, Quad, Out);
            Prop(tw, leap, "scale", new Vector2(1.12f * L, 1.08f * L), 0.10, SwapT, Quad, Out);       // limbs extend
            Prop(tw, leap, "scale", new Vector2(L, L), 0.12, SwapT + 0.10, Sine, InOut);
            Prop(tw, leap, "rotation", 0f, 0.20, SwapT, Sine, Out);

            // ---- 5. grab + cling (1.56 - 1.94) ----
            Prop(tw, leap, "scale", new Vector2(1.08f * L, 0.94f * L), 0.05, GrabT, Quad, Out);
            Prop(tw, leap, "scale", new Vector2(L, L), 0.10, GrabT + 0.05, Sine, Out);
            Prop(tw, leap, "scale", new Vector2(1.06f * L, 1.06f * L), BoomT - GrabT - 0.15, GrabT + 0.15, Quad, In);
            for (int i = 0; i < 13; i++)
            {
                Vector2 sp = ShakePat[i % ShakePat.Length] * (1.5f + 3f * (i * 0.03f) / (float)Cling);
                Sprite2D lp = leap;
                tw.TweenCallback(Callable.From(new Action(() => { if (GodotObject.IsInstanceValid(lp)) { lp.Position = sp; } }))).SetDelay(GrabT + i * 0.03);
            }
            if (s_flatTint == null)
            {
                s_flatTint = new Shader();
                s_flatTint.Code = FlatTintCode;
            }
            ShaderMaterial flat = new ShaderMaterial();
            flat.Shader = s_flatTint;
            flat.SetShaderParameter("tint", new Color(1f, 0.97f, 0.72f, 1f));
            Sprite2D glowOv = new Sprite2D();
            glowOv.Texture = leapTex;
            glowOv.TextureFilter = CanvasItem.TextureFilterEnum.LinearWithMipmaps;
            glowOv.Centered = false;
            glowOv.FlipH = leap.FlipH;
            glowOv.Offset = leap.Offset;
            glowOv.Material = flat;
            glowOv.Modulate = new Color(1f, 1f, 1f, 0f);
            leap.AddChild(glowOv);
            Prop(tw, glowOv, "modulate:a", 0.85f, Cling, GrabT, Quad, In);
            Sprite2D cling = Spr(fly, Radial("cling", 128, "0 1", new Color[] { new Color(1f, 1f, 0.90f, 0.95f), new Color(1f, 0.85f, 0.35f, 0f) }),
                Vector2.Zero, Vector2.One * 0.8f, 0f, 1, add);
            Prop(tw, cling, "scale", Vector2.One * 2.4f, Cling, GrabT, Quad, In);
            Prop(tw, cling, "modulate:a", 0.9f, Cling, GrabT, Quad, In);
            for (int j = 0; j < 10; j++)
            {
                Color f = new Color(1f, 1f, 1f, j % 2 == 0 ? 1f : 0.55f);
                Sprite2D ov = glowOv;
                Sprite2D cg = cling;
                tw.TweenCallback(Callable.From(new Action(() =>
                {
                    if (GodotObject.IsInstanceValid(ov)) { ov.SelfModulate = f; }
                    if (GodotObject.IsInstanceValid(cg)) { cg.SelfModulate = f; }
                }))).SetDelay(GrabT + j * 0.04);
            }

            // ---- 6. self-destruct at E = G (1.94) ----
            Explosion(root, tw, G, P.Y, dir, L / LeapScale);
        }

        private static void Explosion(Node2D root, Tween tw, Vector2 E, float groundY, float dir, float unit)
        {
            double B = BoomT;
            tw.TweenCallback(Callable.From(new Action(() => { if (GodotObject.IsInstanceValid(root)) { VegetaKiBlows.Saibaman(root, E, groundY, unit, dir, Lobes); } }))).SetDelay(B);
            // bits of him (behind the fire)
            Color[] cols = { Dirt, DirtDark, Rock, GreenDark, Green, Claw };
            foreach (float[] c in Debris)
            {
                Chunk(root, tw, E, c[0] * dir, c[1], c[2] * 1.25f, c[3] * dir, cols[(int)c[4]], B, 0.70, 0.25, 35);
            }
        }

        private static float[][] Table(string text)
        {
            string[] rows = text.Split(';');
            float[][] r = new float[rows.Length][];
            for (int i = 0; i < rows.Length; i++)
            {
                string[] cells = rows[i].Trim().Split(' ');
                r[i] = new float[cells.Length];
                for (int j = 0; j < cells.Length; j++)
                {
                    r[i][j] = float.Parse(cells[j], System.Globalization.CultureInfo.InvariantCulture);
                }
            }
            return r;
        }
        // ---------- helpers ----------
        private static float QuadOut(double p) { return (float)(1.0 - (1.0 - p) * (1.0 - p)); }
        private static float QuadIn(double p) { return (float)(p * p); }

        private static Vector2 SeedPos(double t, Vector2 hand, Vector2 land, float apexY)
        {
            float x = hand.X + (land.X - hand.X) * (float)Math.Min(1.0, Math.Max(0.0, (t - SeedT0) / (SeedUp + SeedDown)));
            float y;
            if (t < SeedT0 + SeedUp)
            {
                y = hand.Y + (apexY - hand.Y) * QuadOut(Math.Max(0.0, (t - SeedT0) / SeedUp));
            }
            else
            {
                y = apexY + (land.Y - apexY) * QuadIn(Math.Min(1.0, (t - SeedT0 - SeedUp) / SeedDown));
            }
            return new Vector2(x, y);
        }

        private static Vector2[] Mirror(Vector2[] pts, float dir)
        {
            Vector2[] r = new Vector2[pts.Length];
            for (int i = 0; i < pts.Length; i++)
            {
                r[i] = new Vector2(pts[i].X * dir, pts[i].Y);
            }
            return r;
        }

        // a dirt / rock / debris pentagon on an exact parabola (g 2200) from plain tweens
        private static void Chunk(Node2D root, Tween tw, Vector2 origin, float vx, float vy, float size, float spin, Color col, double t0, double life, double fade, int z)
        {
            Polygon2D p = new Polygon2D();
            Vector2[] poly = new Vector2[5];
            for (int k = 0; k < 5; k++)
            {
                float a = Mathf.DegToRad(k * 72f + PolyA[k]);
                poly[k] = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * size * PolyR[k];
            }
            p.Polygon = poly;
            p.Color = col;
            p.Position = origin;
            p.ZIndex = z;
            p.Visible = false;
            root.AddChild(p);
            double tu = -vy / Grav;
            float h = vy * vy / (2f * Grav);
            double td = life - tu;
            float drop = (float)(0.5 * Grav * td * td);
            Window(tw, p, t0, t0 + life);
            Prop(tw, p, "position:x", origin.X + vx * (float)life, life, t0, Linear, In);
            Prop(tw, p, "position:y", origin.Y - h, tu, t0, Quad, Out);
            Prop(tw, p, "position:y", origin.Y - h + drop, td, t0 + tu, Quad, In);
            Prop(tw, p, "rotation", spin * (float)life, life, t0, Linear, In);
            Prop(tw, p, "color:a", 0f, fade, t0 + life - fade, Linear, In);
        }

        private static Sprite2D Spr(Node parent, Texture2D tex, Vector2 pos, Vector2 scale, float alpha, int z, Material mat)
        {
            Sprite2D s = new Sprite2D();
            s.Texture = tex;
            s.Centered = true;
            if (mat != null)
            {
                s.Material = mat;
            }
            s.Modulate = new Color(1f, 1f, 1f, alpha);
            s.Position = pos;
            s.Scale = scale;
            s.ZIndex = z;
            parent.AddChild(s);
            return s;
        }

        private static void Prop(Tween tw, GodotObject node, string prop, Variant to, double dur, double at, Tween.TransitionType trans, Tween.EaseType ease)
        {
            PropertyTweener t = tw.TweenProperty(node, prop, to, dur);
            t.SetTrans(trans);
            t.SetEase(ease);
            if (at > 0.0)
            {
                t.SetDelay(at);
            }
        }

        // hidden until t0, hidden again at t1
        private static void Window(Tween tw, CanvasItem node, double t0, double t1)
        {
            node.Visible = false;
            tw.TweenCallback(Callable.From(new Action(() => { if (GodotObject.IsInstanceValid(node)) { node.Visible = true; } }))).SetDelay(t0);
            Hide(tw, node, t1);
        }

        private static void Hide(Tween tw, CanvasItem node, double t)
        {
            tw.TweenCallback(Callable.From(new Action(() => { if (GodotObject.IsInstanceValid(node)) { node.Visible = false; } }))).SetDelay(t);
        }

        private static void Free(Node node)
        {
            if (node != null && GodotObject.IsInstanceValid(node))
            {
                node.QueueFree();
            }
        }

        private static Texture2D Radial(string key, int size, string offsets, Color[] colors)
        {
            Texture2D t;
            if (s_tex.TryGetValue(key, out t) && t != null && GodotObject.IsInstanceValid(t))
            {
                return t;
            }
            Gradient g = new Gradient();
            g.Offsets = Table(offsets)[0];
            g.Colors = colors;
            GradientTexture2D gt = new GradientTexture2D();
            gt.Width = size;
            gt.Height = size;
            gt.Fill = GradientTexture2D.FillEnum.Radial;
            gt.FillFrom = new Vector2(0.5f, 0.5f);
            gt.FillTo = new Vector2(0.5f, 0f);
            gt.Gradient = g;
            s_tex[key] = gt;
            return gt;
        }

        private static Texture2D GreenGlow()
        {
            return Radial("glow", 128, "0 1", new Color[] { new Color(0.60f, 1f, 0.45f, 0.9f), new Color(0.10f, 0.80f, 0.20f, 0f) });
        }

        private static Texture2D DustTex()
        {
            return Radial("dust", 64, "0 1", new Color[] { new Color(0.55f, 0.47f, 0.36f, 0.75f), new Color(0.55f, 0.47f, 0.36f, 0f) });
        }

        private static Texture2D DarkTex()
        {
            return Radial("dark", 64, "0 0.6 1",
                new Color[] { new Color(0.03f, 0.025f, 0.02f, 0.9f), new Color(0.03f, 0.025f, 0.02f, 0.6f), new Color(0.03f, 0.025f, 0.02f, 0f) });
        }

        private static bool Chest(Creature creature, out Vector2 at)
        {
            at = Vector2.Zero;
            try
            {
                return VegetaCombatPresentation.TryGetCreatureChestWorld(creature, out at);
            }
            catch (Exception ex)
            {
                GD.PrintErr("[Vegeta][Vfx] Saibamen helper " + "TryGetCreatureChestWorld skipped: " + ex.Message);
                return false;
            }
        }

        private static object Get(string name, Func<object> call)
        {
        	try
        	{
        		return call();
        	}
        	catch (Exception ex)
        	{
        		GD.PrintErr("[Vegeta][Vfx] Saibamen helper " + name + " skipped: " + ex.Message);
        		return null;
        	}
        }

    }
}
