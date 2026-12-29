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
            }
            catch (Exception ex)
            {
                GD.PrintErr("[Vegeta] block pose skipped: " + ex.Message);
            }
        }
    }
}
