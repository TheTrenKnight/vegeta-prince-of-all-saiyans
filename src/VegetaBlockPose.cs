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
    // Vegeta's block pose.
    // Run from VegetaCardPoses, right after VegetaFxDirector.CardPlayed; fused Gogeta has his own block (VegetaGogetaVisuals).
    public static class VegetaBlockPose
    {
        private const float Hold = 0.44f;
        private static readonly HashSet<string> Cards = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "VEGETAMOD-VEGETA_DEFEND", "VEGETAMOD-VEGETA_BIDING_RAGE", "VEGETAMOD-VEGETA_DEFENSIVE_FIGHTING",
            "VEGETAMOD-VEGETA_SAIYAN_PRIDE", "VEGETAMOD-VEGETA_SAIYAN_SPIRIT", "VEGETAMOD-VEGETA_STRANGE_COUPLING", "VEGETAMOD-VEGETA_UNSHAKEABLE_WILLPOWER",
            "VEGETAMOD-VEGETA_BATTLE_ARMOR", "VEGETAMOD-VEGETA_COMRADE_IN_BATTLE", "VEGETAMOD-VEGETA_POWER_OF_EGO", "VEGETAMOD-VEGETA_TRESPASS_INTO_THE_DOMAIN_OF_THE_GODS"
        };
        private static GradientTexture2D s_glow;
        private static CanvasItemMaterial s_add;

        public static void AfterCardPlayed(Player player, CardPlay cardPlay)
        {
            try
            {
                CardModel card = cardPlay == null ? null : cardPlay.Card;
                string id = card == null || ((AbstractModel)card).Id == null ? null : ((AbstractModel)card).Id.Entry;
                if (player == null || player.Creature == null || id == null || !Cards.Contains(id) || card.Owner != player) { return; }
                Creature me = player.Creature;
                if (!VegetaFxKit.IsVegeta(me) || VegetaGogetaPower.IsFused(me)) { return; }
                Block(me);
            }
            catch (Exception ex)
            {
                GD.PrintErr("[Vegeta] block pose skipped: " + ex.Message);
            }
        }

        private static void Block(Creature me)
        {
            try
            {
                if (me == null || me.IsDead) { return; }
                NCombatRoom room = NCombatRoom.Instance;
                NCreature node = room == null ? null : room.GetCreatureNode(me);
                Sprite2D model = node == null || node.Visuals == null ? null : node.Visuals.GetNodeOrNull<Sprite2D>(new NodePath("StaticModel"));
                if (model == null || !GodotObject.IsInstanceValid(model)) { return; }
                string attack = VegetaFormVisuals.ResolveAttackPosePath(me);
                if (string.IsNullOrEmpty(attack) || !attack.EndsWith("_attack_pose.png", StringComparison.Ordinal)) { return; }
                string pose = attack.Substring(0, attack.Length - "_attack_pose.png".Length) + "_block_pose.png";
                if (!ResourceLoader.Exists(pose, "")) { return; }
                VegetaHakaiVfx.SwapPose(me, model, pose, Hold);
                Flash(model, room);
            }
            catch (Exception ex)
            {
                GD.PrintErr("[Vegeta] block pose skipped: " + ex.Message);
            }
        }

        // a short pale flash on the crossed arms (the frame system shows the crossed pose 0.06 s in)
        private static void Flash(Sprite2D model, NCombatRoom room)
        {
            Node layer = room == null ? null : room.CombatVfxContainer;
            if (layer == null) { return; }
            if (s_glow == null)
            {
                Gradient g = new Gradient();
                g.SetColor(0, new Color(1f, 1f, 1f, 1f)); g.SetOffset(0, 0f);
                g.SetColor(1, new Color(0.8f, 0.9f, 1f, 0f)); g.SetOffset(1, 1f);
                g.AddPoint(0.4f, new Color(0.85f, 0.95f, 1f, 0.5f));
                s_glow = new GradientTexture2D();
                s_glow.Gradient = g; s_glow.Fill = GradientTexture2D.FillEnum.Radial;
                s_glow.FillFrom = new Vector2(0.5f, 0.5f); s_glow.FillTo = new Vector2(1f, 0.5f); s_glow.Width = 128; s_glow.Height = 128;
                s_add = new CanvasItemMaterial(); s_add.BlendMode = CanvasItemMaterial.BlendModeEnum.Add;
            }
            float s = Mathf.Abs(model.GlobalScale.Y);
            Rect2 rect = model.GetRect();
            Vector2 feet = model.ToGlobal(rect.Position + new Vector2(rect.Size.X / 2f, rect.Size.Y));
            Vector2 at = feet + new Vector2(0f, -2048f * s * 0.42f);
            Sprite2D f = new Sprite2D();
            f.Texture = s_glow; f.Material = s_add; f.ZIndex = 30; f.Modulate = new Color(1f, 1f, 1f, 0f);
            layer.AddChild(f);
            f.GlobalPosition = at;
            float k = s / 0.176f * 2f;
            Tween tw = f.CreateTween();
            tw.TweenMethod(Callable.From<float>(delegate (float t)
            {
                if (!GodotObject.IsInstanceValid(f)) { return; }
                float fl = t < 0.06f ? 0f : Mathf.Clamp(1f - (t - 0.06f) / 0.18f, 0f, 1f);
                f.GlobalScale = Vector2.One * (0.5f + 0.5f * (1f - fl)) * k;
                f.Modulate = new Color(1f, 1f, 1f, 0.85f * fl);
            }), 0f, 0.26f, 0.26f);
            tw.TweenCallback(Callable.From(new Action(delegate { if (GodotObject.IsInstanceValid(f)) { f.QueueFree(); } })));
        }
    }
}
