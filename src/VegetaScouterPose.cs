using System;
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
    // - Scouter Reading: digits roll, settle on a random reading from 5 to 5000 and blink; a green scan line sweeps right.
    // - ITS OVER 9000!: the number climbs to 9000, passes it in red and shakes; the lens cracks (white flash, the box breaks into
    //   shards).
    // Not on fused Gogeta.
    public static class VegetaScouterPose
    {
        private const float Hold = 1.0f;
        private const string Reading = "VEGETAMOD-VEGETA_SCOUTER_READING";
        private const string Over = "VEGETAMOD-VEGETA_ITS_OVER_NINE_THOUSAND";
        // the lens in the scouter pose, as fractions of the picture (the same drawing for every form); the Great Ape: his eye
        private static readonly Vector2 Lens = new Vector2(0.4925f, 0.3747f);
        private static readonly Vector2 ApeEye = new Vector2(0.737f, 0.083f);   // the charge flex's eye
        private static readonly Vector2 Ssj3Eye = new Vector2(0.503f, 0.177f);
        private static readonly Dictionary<string, Vector2> Eyes = new Dictionary<string, Vector2>(StringComparer.Ordinal)
        {
            { "vegeta_combat_model_majin", new Vector2(0.5498f, 0.5207f) },
            { "vegeta_combat_model_super_saiyan_1", new Vector2(0.5371f, 0.5402f) },
            { "vegeta_combat_model_super_vegeta", new Vector2(0.5435f, 0.4738f) },
            { "vegeta_combat_model_super_saiyan_2", new Vector2(0.5093f, 0.6003f) },
            { "vegeta_combat_model_super_saiyan_god", new Vector2(0.5371f, 0.5783f) },
            { "vegeta_combat_model_super_saiyan_blue", new Vector2(0.5210f, 0.5212f) },
            { "vegeta_combat_model_super_saiyan_blue_evolved", new Vector2(0.5518f, 0.5490f) },
            { "vegeta_combat_model_super_saiyan_4", new Vector2(0.5820f, 0.4011f) },
            { "vegeta_combat_model_ultra_ego", new Vector2(0.5864f, 0.4626f) },
            { "vegeta_combat_model_ultra_ego_destroyer", new Vector2(0.6572f, 0.4523f) }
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
            VegetaHakaiVfx.SwapPose(me, model, pose, Hold);
            Rect2 rect = model.GetRect();
            Vector2 lens = model.ToGlobal(new Vector2(rect.GetCenter().X + (f.X - 0.5f) * 2048f, rect.Position.Y + rect.Size.Y * f.Y));
            Vector2 feet = model.ToGlobal(rect.Position + new Vector2(rect.Size.X * 0.5f, rect.Size.Y));
            Readout(room, model, lens, feet, over);
        }

        private static void Readout(NCombatRoom room, Sprite2D model, Vector2 lensG, Vector2 feetG, bool over)
        {
            Node layer = room == null ? null : room.CombatVfxContainer;
            if (layer == null) { return; }
            Make();
            float k = Mathf.Abs(model.GlobalScale.Y) / 0.085f;
            Node2D root = new Node2D();
            root.ZIndex = 30;
            layer.AddChild(root);
            Vector2 lens = root.ToLocal(lensG), feet = root.ToLocal(feetG);
            Rect2 vis = root.GetViewportRect();
            float right = root.ToLocal(root.ToGlobal(root.GetGlobalTransformWithCanvas().AffineInverse() * new Vector2(vis.Size.X, 0f))).X;
            Sprite2D glint = new Sprite2D(); glint.Texture = s_glow; glint.Material = s_add; glint.Modulate = new Color(1f, 0.6f, 0.6f, 0f); root.AddChild(glint);
            ColorRect box = new ColorRect(); box.Color = new Color(0.02f, 0.18f, 0.06f, 0f); box.Size = new Vector2(64f, 22f) * k; box.MouseFilter = Control.MouseFilterEnum.Ignore; root.AddChild(box);
            Label label = new Label(); label.AddThemeFontSizeOverride("font_size", Mathf.Max(8, (int)(15f * k))); label.AddThemeColorOverride("font_color", Green);
            label.Modulate = new Color(1f, 1f, 1f, 0f); label.MouseFilter = Control.MouseFilterEnum.Ignore; root.AddChild(label);
            ColorRect[] shards = new ColorRect[8];
            for (int i = 0; i < shards.Length; i++)
            {
                shards[i] = new ColorRect(); shards[i].Size = new Vector2(5f, 4f) * k; shards[i].Color = new Color(Green.R, Green.G, Green.B, 0f);
                shards[i].MouseFilter = Control.MouseFilterEnum.Ignore; root.AddChild(shards[i]);
            }
            ColorRect scan = new ColorRect(); scan.Size = new Vector2(3f, 150f) * k; scan.Color = new Color(Green.R, Green.G, Green.B, 0f); scan.MouseFilter = Control.MouseFilterEnum.Ignore; root.AddChild(scan);
            int reading = s_rng.Next(5, 5001);
            Vector2 at = lens + new Vector2(14f, -34f) * k;
            Tween tw = root.CreateTween();
            tw.TweenMethod(Callable.From<float>(delegate (float u)
            {
                if (!GodotObject.IsInstanceValid(root)) { return; }
                float gt = (u - 0.06f) / 0.16f;
                glint.Modulate = new Color(1f, 0.6f, 0.6f, 0f);
                if (gt >= 0f && gt <= 1f) { glint.Position = lens; glint.Scale = Vector2.One * (0.15f + 0.2f * gt) * k; glint.Modulate = new Color(1f, 0.6f, 0.6f, 1f - gt); }
                Vector2 shake = Vector2.Zero;
                bool show = u >= 0.12f && u < (over ? 0.70f : 1.06f);
                box.Color = new Color(box.Color.R, box.Color.G, box.Color.B, 0f); label.Modulate = new Color(1f, 1f, 1f, 0f);
                if (show)
                {
                    string text;
                    if (over)
                    {
                        float p = Mathf.Clamp((u - 0.12f) / 0.48f, 0f, 1f);
                        int num = (int)(1000f + 8000f * p * p);
                        if (u >= 0.60f)
                        {
                            num = 9001 + (int)((u - 0.60f) * 40000f);
                            shake = new Vector2((float)(s_rng.NextDouble() * 4.0 - 2.0), (float)(s_rng.NextDouble() * 4.0 - 2.0)) * k;
                            label.AddThemeColorOverride("font_color", Red);
                        }
                        else { label.AddThemeColorOverride("font_color", Green); }
                        text = num.ToString();
                    }
                    else
                    {
                        label.AddThemeColorOverride("font_color", Green);
                        if (u < 0.50f) { text = s_rng.Next(5, 5001).ToString(); }
                        else { text = Mathf.PosMod(u * 8f, 2f) < 1.4f ? reading.ToString() : ""; }
                    }
                    box.Position = at + shake; box.Color = new Color(box.Color.R, box.Color.G, box.Color.B, 0.75f);
                    label.Position = at + shake + new Vector2(5f, 1f) * k; label.Text = text; label.Modulate = new Color(1f, 1f, 1f, 1f);
                }
                float ct = (u - 0.70f) / 0.4f;
                for (int i = 0; i < shards.Length; i++)
                {
                    shards[i].Color = new Color(Green.R, Green.G, Green.B, 0f);
                    if (!over || ct < 0f || ct > 1f) { continue; }
                    float ang = Mathf.Tau * i / shards.Length + 0.3f;
                    shards[i].Position = at + new Vector2(32f, 11f) * k + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * (8f + 70f * ct) * k + new Vector2(0f, 40f * ct * ct) * k;
                    shards[i].Color = new Color(Green.R, Green.G, Green.B, 1f - ct);
                }
                if (over && ct >= 0f && ct <= 0.5f) { glint.Position = lens; glint.Scale = Vector2.One * (0.3f + 0.9f * ct) * k; glint.Modulate = new Color(1f, 1f, 1f, 1f - ct * 2f); }
                scan.Color = new Color(Green.R, Green.G, Green.B, 0f);
                float st = (u - 0.60f) / 0.40f;
                if (!over && st >= 0f && st <= 1f)
                {
                    scan.Position = new Vector2(lens.X + 20f * k + st * (right - lens.X), feet.Y - 160f * k);
                    scan.Color = new Color(Green.R, Green.G, Green.B, 0.8f * (1f - st));
                }
            }), 0.06f, 1.6f, 1.54f);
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
