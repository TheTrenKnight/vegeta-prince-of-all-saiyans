using System;
using System.Globalization;
using System.Collections.Generic;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using VegetaMod.VegetaCode.Characters;
using VegetaMod.VegetaCode.Powers;
using VegetaMod.VegetaCode.Cards;

namespace VegetaMod.VegetaCode.Presentation
{
    // Vegeta's scouter tap.
    // Held 1.0 s. A glint on the lens, then a green readout box beside his head:
    // - Scouter Reading: digits roll, settle on a random reading from 5 to 8,000 and blink; a green scan climbs every enemy.
    // Not on fused Gogeta.
    public static class VegetaScouterPose
    {
        private const float Hold = 1.0f;
        internal const int ScanSlot = 6, BreakSlot = 7;
        internal const float ScanLock = 0.83f;               // where the lock-on beep is in vegeta_scouter_scan
        private const string Reading = "VEGETAMOD-VEGETA_SCOUTER_READING";
        private const string Over = "VEGETAMOD-VEGETA_ITS_OVER_NINE_THOUSAND";
        // the lens in the scouter pose, as fractions of the picture (the same drawing for every form); the Great Ape: his eye
        private static readonly Vector2 Lens = new Vector2(0.5486f, 0.4075f);
        private static readonly Vector2 ApeEye = new Vector2(0.745f, 0.146f);   // the charge flex's eye
        private static readonly Vector2 Ssj3Eye = new Vector2(0.588f, 0.181f);
        private static readonly Dictionary<string, Vector2> Eyes = new Dictionary<string, Vector2>(StringComparer.Ordinal)
        {
            { "vegeta_combat_model_great_ape", new Vector2(0.7500f, 0.1426f) },
            { "vegeta_combat_model_majin", new Vector2(0.5488f, 0.5549f) },
            { "vegeta_combat_model_super_saiyan_1", new Vector2(0.5488f, 0.5549f) },
            { "vegeta_combat_model_super_vegeta", new Vector2(0.5433f, 0.5693f) },
            { "vegeta_combat_model_super_saiyan_2", new Vector2(0.5488f, 0.5549f) },
            { "vegeta_combat_model_super_saiyan_god", new Vector2(0.5500f, 0.6010f) },
            { "vegeta_combat_model_super_saiyan_blue", new Vector2(0.5225f, 0.6255f) },
            { "vegeta_combat_model_super_saiyan_blue_evolved", new Vector2(0.5396f, 0.6836f) },
            { "vegeta_combat_model_super_saiyan_3", new Vector2(0.5742f, 0.1840f) },
            { "vegeta_combat_model_super_saiyan_4", new Vector2(0.6221f, 0.4736f) },
            { "vegeta_combat_model_ultra_ego", new Vector2(0.5488f, 0.5549f) },
            { "vegeta_combat_model_ultra_ego_destroyer", new Vector2(0.5515f, 0.5093f) }
        };
        private static readonly Color Green = new Color(0.35f, 1f, 0.45f);
        private static readonly Color Red = new Color(1f, 0.3f, 0.25f);
        private static readonly Random s_rng = new Random();
        private static GradientTexture2D s_glow;
        private static CanvasItemMaterial s_add;

        public static void AfterPick(CardModel card)
        {
            try
            {
                Player player = card == null ? null : card.Owner;
                string id = card == null || ((AbstractModel)card).Id == null ? null : ((AbstractModel)card).Id.Entry;
                if (player == null || player.Creature == null || id == null) { return; }
                bool over = string.Equals(id, Over, StringComparison.OrdinalIgnoreCase);
                if (!over && !string.Equals(id, Reading, StringComparison.OrdinalIgnoreCase)) { return; }
                Creature me = player.Creature;
                if (!VegetaFxKit.IsVegeta(me) || VegetaGogetaPower.IsFused(me)) { return; }
                Tap(me, over);
            }
            catch (Exception ex)
            {
                GD.PrintErr("[Vegeta] scouter pose skipped: " + ex.Message);
            }
        }

        // for the scan after his fly-in (VegetaLandingScan): base Vegeta's lens on the screen, the readout's glow
        internal static Vector2 BaseLens(Sprite2D model) { return LensOn(model, Lens); }
        internal static Texture2D Glow { get { Make(); return s_glow; } }
        internal static Material Add { get { Make(); return s_add; } }

        private static Vector2 LensOn(Sprite2D model, Vector2 f)
        {
            Rect2 rect = model.GetRect();
            float side = model.FlipH ? -1f : 1f;
            return model.ToGlobal(new Vector2(rect.GetCenter().X + side * (f.X - 0.5f) * 2048f, rect.Position.Y + rect.Size.Y * f.Y));
        }

        private static void Tap(Creature me, bool over)
        {
            if (me == null || me.IsDead) { return; }
            NCombatRoom room = NCombatRoom.Instance;
            NCreature node = room == null ? null : room.GetCreatureNode(me);
            Sprite2D model = node == null || node.Visuals == null ? null : node.Visuals.GetNodeOrNull<Sprite2D>(new NodePath("StaticModel"));
            if (model == null || !GodotObject.IsInstanceValid(model)) { return; }
            string attack = VegetaFormVisuals.ResolveAttackPosePath(me);
            if (string.IsNullOrEmpty(attack) || !attack.EndsWith("_attack_pose.png", StringComparison.Ordinal)) { return; }
            string stem = attack.Substring(0, attack.Length - "_attack_pose.png".Length);
            string name = stem.Substring(stem.LastIndexOf('/') + 1);
            string pose; Vector2 f;
            Vector2 eye;
            if (name == "vegeta_combat_model" && ResourceLoader.Exists(stem + "_scouter_pose.png", "")) { pose = stem + "_scouter_pose.png"; f = Lens; }
            else if (Eyes.TryGetValue(name, out eye) && ResourceLoader.Exists(stem + "_scouter_tap.png", "")) { pose = stem + "_scouter_tap.png"; f = eye; }
            else { pose = stem + "_charge_pose.png"; f = name == "vegeta_combat_model_super_saiyan_3" ? Ssj3Eye : ApeEye; }
            if (!ResourceLoader.Exists(pose, "")) { return; }
            VegetaHakaiVfx.SwapPose(me, model, pose, over ? VegetaScouterScan.Crack + 0.36f : Hold);
            Vector2 lens = LensOn(model, f);
            Readout(room, me, model, lens, over, stem, pose);
        }

        private static void Readout(NCombatRoom room, Creature me, Sprite2D model, Vector2 lensG, bool over, string stem, string pose)
        {
            Node layer = room == null ? null : room.CombatVfxContainer;
            if (layer == null) { return; }
            Make();
            float k = Mathf.Abs(model.GlobalScale.Y) / 0.085f;
            Node2D root = new Node2D();
            root.ZIndex = 30;
            layer.AddChild(root);
            Vector2 lens = root.ToLocal(lensG);
            float sky = root.ToLocal(root.ToGlobal(root.GetGlobalTransformWithCanvas().AffineInverse() * Vector2.Zero)).Y;   // the top of the screen
            Sprite2D glint = new Sprite2D(); glint.Texture = s_glow; glint.Material = s_add; glint.Modulate = new Color(1f, 0.6f, 0.6f, 0f); root.AddChild(glint);
            VegetaScouterScan scan = new VegetaScouterScan(root, lens, sky, k, over, me.CombatState == null ? null : me.CombatState.HittableEnemies);
            VegetaScouterCrush crush = over ? VegetaScouterCrush.Make(root, me, model, stem, pose, lensG) : null;
            float end = crush == null ? 1.6f : VegetaScouterScan.Crack + VegetaScouterCrush.Length;
            VegetaRescan.Batch rings = VegetaRescan.Lenses(root, me.CombatState == null ? new Creature[0] : (IEnumerable<Creature>)me.CombatState.HittableEnemies, true);
            Vector2 zoom = root.GetGlobalTransform().Scale, corner = root.ToGlobal(lens + new Vector2(14f, -12f) * k);
            float wide = 134f * VegetaScanLens.U, high = VegetaScanLens.High * VegetaScanLens.U;
            Rect2 at = new Rect2(Mathf.Clamp(corner.X, 6f, root.GetViewportRect().Size.X - 6f - wide), Mathf.Max(84f, corner.Y + 2f - high), wide, high);
            string number = ""; float heat = 0f, crack = 0f, burst = -1f, clock = 0f; bool rolls = true; Vector2 shake = Vector2.Zero;
            Control tag = new Control { MouseFilter = Control.MouseFilterEnum.Ignore, Visible = false };
            tag.Draw += () =>
            {
                if (burst >= 0f) { VegetaScanLens.Burst(tag, at, burst); return; }
                VegetaScanLens.Lens(tag, new Rect2(at.Position + shake, at.Size), number, 23f * VegetaScanLens.U, VegetaScanLens.Ink, 0, clock, rolls, heat, crack, 48f);
            };
            root.AddChild(tag);
            tag.Position = root.ToLocal(Vector2.Zero); tag.Scale = new Vector2(1f / Mathf.Max(0.01f, zoom.X), 1f / Mathf.Max(0.01f, zoom.Y));
            root.MoveChild(glint, -1); root.MoveChild(tag, -1);   // the readout stays on top of it
            int reading = s_rng.Next(5, 8001), roll = reading, rolled = -1;
            int heard = 0;
            Tween tw = root.CreateTween();
            tw.TweenMethod(Callable.From<float>(delegate (float u)
            {
                if (!GodotObject.IsInstanceValid(root)) { return; }
                float gt = (u - 0.06f) / 0.16f;
                glint.Modulate = new Color(1f, 0.6f, 0.6f, 0f);
                if (gt >= 0f && gt <= 1f) { glint.Position = lens; glint.Scale = Vector2.One * (0.15f + 0.2f * gt) * k; glint.Modulate = new Color(1f, 0.6f, 0.6f, 1f - gt); }
                if (!over && heard == 0 && u >= 0.10f) { heard = 1; VegetaKiSfx.PlayFrom(me, "vegeta_scouter_reading", ScanSlot, 0f); }                    // its beeps at .50, as the reading stands
                if (over && heard == 0 && u >= 0.12f) { heard = 1; VegetaKiSfx.PlayFrom(me, "vegeta_scouter_scan", ScanSlot, ScanLock - 0.48f); }           // its beep at .60
                if (over && heard == 1 && u >= 0.60f) { heard = 2; VegetaSoundPicks.SayOver(me); }                                                       // past 9,000: "It's over 9000!"
                if (over && heard == 2 && u >= VegetaScouterScan.Crack + 0.02f) { heard = 3; VegetaKiSfx.PlayOn(me, "vegeta_scouter_crush", BreakSlot); }   // cracks in his hand, gone at 1.72
                const float bang = VegetaScouterScan.Crack;
                float shown = VegetaKiPen.Soft(VegetaKiPen.Win(u, 0.10f, 0.18f)) * (over ? 1f : 1f - VegetaKiPen.Soft(VegetaKiPen.Win(u, 0.98f, 1.09f)));
                clock = u; burst = over && u >= bang ? u - bang : -1f;
                tag.Visible = shown > 0.01f && burst < VegetaScanLens.BurstEnd;
                if (over)
                {
                    float p = Mathf.Clamp((u - 0.12f) / 0.48f, 0f, 1f), wild = 2.6f * VegetaKiPen.Win(u, 0.6f, 0.66f) * (1f + VegetaKiPen.Win(u, 0.8f, 1f));
                    number = (u >= 0.60f ? 9001 + (int)((u - 0.60f) * 10000f) : (int)(1000f + 8000f * p * p)).ToString("N0", CultureInfo.InvariantCulture);
                    heat = VegetaKiPen.Soft(VegetaKiPen.Win(u, 0.58f, 0.64f)); crack = VegetaKiPen.Win(u, 0.74f, 1f);
                    shake = new Vector2((float)s_rng.NextDouble() - 0.5f, (float)s_rng.NextDouble() - 0.5f) * (2f * wild * VegetaScanLens.U);
                }
                else
                {
                    rolls = u < 0.50f;
                    if (rolls && (int)(u * 25f) != rolled) { rolled = (int)(u * 25f); roll = s_rng.Next(5, 8001); }
                    number = (rolls ? roll : reading).ToString("N0", CultureInfo.InvariantCulture);
                }
                if (tag.Visible) { tag.Modulate = new Color(1f, 1f, 1f, shown); tag.QueueRedraw(); }
                VegetaRescan.Tell(rings, u - 0.1f, burst >= 0f ? 0f : shown);
                float ct = (u - bang) / 0.4f;
                if (over && crush == null && ct >= 0f && ct <= 0.6f) { glint.Position = lens; glint.Scale = Vector2.One * (0.3f + 0.9f * ct) * 1.2f * k; glint.Modulate = new Color(1f, 1f, 1f, 1f - ct / 0.6f); }
                scan.Show(u);
                if (crush != null) { crush.Show(u - VegetaScouterScan.Crack); }
            }), 0.06f, end, end - 0.06f);
            tw.TweenCallback(Callable.From(new Action(delegate { if (GodotObject.IsInstanceValid(root)) { root.QueueFree(); } })));
        }

        private static void Make()
        {
            if (s_glow != null) { return; }
            Gradient g = new Gradient();
            g.SetColor(0, new Color(1f, 1f, 1f, 1f)); g.SetOffset(0, 0f);
            g.SetColor(1, new Color(1f, 1f, 1f, 0f)); g.SetOffset(1, 1f);
            g.AddPoint(0.35f, new Color(1f, 1f, 1f, 0.6f));
            s_glow = new GradientTexture2D();
            s_glow.Gradient = g; s_glow.Fill = GradientTexture2D.FillEnum.Radial;
            s_glow.FillFrom = new Vector2(0.5f, 0.5f); s_glow.FillTo = new Vector2(1f, 0.5f); s_glow.Width = 128; s_glow.Height = 128;
            s_add = new CanvasItemMaterial(); s_add.BlendMode = CanvasItemMaterial.BlendModeEnum.Add;
        }
    }
}
