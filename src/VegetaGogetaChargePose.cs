using System;
using System.Collections.Generic;
using System.Reflection;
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
    // Gogeta's charge-up pose.
    public static class VegetaGogetaChargePose
    {
        private const float Hold = 0.66f;
        private static readonly HashSet<string> Cards = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "VEGETAMOD-VEGETA_GOGETA_CHARGE_KI" };
        private static readonly HashSet<string> Transforms = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "VEGETAMOD-VEGETA_SUPER_SAIYAN_GOGETA", "VEGETAMOD-VEGETA_SUPER_SAIYAN4_GOGETA", "VEGETAMOD-VEGETA_GOGETA_BLUE"
        };
        private static readonly HashSet<string> VegitoCards = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "VEGETAMOD-VEGETA_VEGITO_CHARGE_KI", "VEGETAMOD-VEGETA_SUPER_SAIYAN_VEGITO", "VEGETAMOD-VEGETA_SUPER_SAIYAN4_VEGITO", "VEGETAMOD-VEGETA_VEGITO_BLUE"
        };

        public static void AfterCardPlayed(Player player, CardPlay cardPlay)
        {
            try
            {
                CardModel card = cardPlay == null ? null : cardPlay.Card;
                string id = card == null || ((AbstractModel)card).Id == null ? null : ((AbstractModel)card).Id.Entry;
                if (player == null || player.Creature == null || id == null || card.Owner != player) { return; }
                if (VegitoCards.Contains(id))
                {
                    if (VegetaFxKit.IsVegeta(player.Creature) && VegetaGogetaPower.IsVegito(player.Creature)) 
                    {
                        if (!VegetaTransformScene.Begin(player.Creature, id)) { VegetaVegitoChargePose.Play(player.Creature); }
                    }
                    return;
                }
                bool transform = Transforms.Contains(id);
                if (!transform && !Cards.Contains(id)) { return; }
                Creature me = player.Creature;
                if (!VegetaFxKit.IsVegeta(me) || !VegetaGogetaPower.IsFused(me)) { return; }
                if (transform) { HoldLook(me); }
                if (!transform || !VegetaTransformScene.Begin(me, id)) { Charge(me); }
                if (transform) { Reshow(me); }
            }
            catch (Exception ex)
            {
                GD.PrintErr("[Vegeta] Gogeta charge pose skipped: " + ex.Message);
            }
        }

        // Super Gogeta -> SSJ4 Gogeta / Gogeta Blue removes the old form first, so he showed plain Gogeta for ~0.6 s on both
        // screens.

        private static void HoldLook(Creature me)
        {
            try
            {
                VegetaFrames.HoldLook(me);
            }
            catch (Exception ex) { GD.PrintErr("[Vegeta] Gogeta look hold skipped: " + ex.Message); }
        }

        private static Sprite2D Model(Creature me)
        {
            NCombatRoom room = NCombatRoom.Instance;
            NCreature node = room == null ? null : room.GetCreatureNode(me);
            Sprite2D model = node == null || node.Visuals == null ? null : node.Visuals.GetNodeOrNull<Sprite2D>(new NodePath("StaticModel"));
            return model != null && GodotObject.IsInstanceValid(model) ? model : null;
        }

        private static void Charge(Creature me)
        {
            if (me == null || me.IsDead) { return; }
            Sprite2D model = Model(me);
            if (model == null) { return; }
            string stand = VegetaGogetaVisuals.ModelPath(me);
            if (string.IsNullOrEmpty(stand) || !stand.EndsWith(".png", StringComparison.Ordinal)) { return; }
            string pose = stand.Substring(0, stand.Length - 4) + "_charge_pose.png";
            if (!ResourceLoader.Exists(pose, "")) { return; }
            VegetaHakaiVfx.SwapPose(me, model, pose, Hold);
        }

        private static void Reshow(Creature me)
        {
            SceneTree tree = Engine.GetMainLoop() as SceneTree;
            if (tree == null) { return; }
            foreach (double at in new[] { Hold - 0.04, 2.6 })
            {
                tree.CreateTimer(at, true, false, false).Timeout += delegate
                {
                    try
                    {
                        if (me == null || me.IsDead || !VegetaGogetaPower.IsFused(me)) { return; }
                        VegetaFormVisuals.Refresh(me);
                    }
                    catch (Exception ex) { GD.PrintErr("[Vegeta] Gogeta charge re-show skipped: " + ex.Message); }
                };
            }
        }
    }
}
