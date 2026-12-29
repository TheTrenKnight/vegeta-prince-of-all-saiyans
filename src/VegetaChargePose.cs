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
    // Vegeta's charge-up pose.
    // Run from VegetaCardPoses, right after VegetaFxDirector.CardPlayed; fused Gogeta keeps his own look.
    public static class VegetaChargePose
    {
        private const float Hold = 0.66f;
        public static readonly HashSet<string> Cards = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "VEGETAMOD-VEGETA_GRAVITY_TRAINING", "VEGETAMOD-VEGETA_HIGH_CLASS_WARRIOR", "VEGETAMOD-VEGETA_I_AM_THE_HYPE", "VEGETAMOD-VEGETA_POTENTIAL",
            "VEGETAMOD-VEGETA_ELITE_TRAINING", "VEGETAMOD-VEGETA_SAIYAN_WRATH", "VEGETAMOD-VEGETA_DIVINE_TRAINING", "VEGETAMOD-VEGETA_EGO_CHARGE",
            "VEGETAMOD-VEGETA_HUMBLING_EXPERIENCE", "VEGETAMOD-VEGETA_SUPER_ELITE", "VEGETAMOD-VEGETA_INTENSE_SPARRING", "VEGETAMOD-VEGETA_PRINCES_RAMPAGE",
            "VEGETAMOD-VEGETA_RELUCTANT_PEACE", "VEGETAMOD-VEGETA_ROAR", "VEGETAMOD-VEGETA_BLACK_STAR_DRAGON_BALLS", "VEGETAMOD-VEGETA_AWAKENING_TO_THE_DIVINE_REALM",
            "VEGETAMOD-VEGETA_EGO_BOOST", "VEGETAMOD-VEGETA_HYPERBOLIC_TIME_CHAMBER", "VEGETAMOD-VEGETA_MY_BULMA", "VEGETAMOD-VEGETA_POWER_THROUGH_RAGE",
            // Powers
            "VEGETAMOD-VEGETA_MAJIN_ENERGY", "VEGETAMOD-VEGETA_DEFENSIVE_HEAD_MOVEMENT", "VEGETAMOD-VEGETA_HYPER_MODE", "VEGETAMOD-VEGETA_NATURAL_CONFIDENCE",
            "VEGETAMOD-VEGETA_ZENKAI_BOOST", "VEGETAMOD-VEGETA_DRAGON_BALL_WISH_IMMORTALITY", "VEGETAMOD-VEGETA_FAMILY_OUTING", "VEGETAMOD-VEGETA_ME_VEGETA",
            "VEGETAMOD-VEGETA_PURE_RAGE", "VEGETAMOD-VEGETA_SADISTIC", "VEGETAMOD-VEGETA_INSIGHT_ULTRA_EGO",
            "VEGETAMOD-VEGETA_GOD_KI",
            "VEGETAMOD-VEGETA_CHARGE_KI", "VEGETAMOD-VEGETA_BORN_A_PRINCE", "VEGETAMOD-VEGETA_DRAGON_BALL_WISH_POWER",
            "VEGETAMOD-VEGETA_UNLOCKED_POTENTIAL"
        };
        private static readonly HashSet<string> Transforms = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "VEGETAMOD-VEGETA_MAJIN", "VEGETAMOD-VEGETA_SUPER_VEGETA", "VEGETAMOD-VEGETA_THE_LEGENDARY_SUPER_SAIYAN",
            "VEGETAMOD-VEGETA_SUPER_SAIYAN_GOD_TRANSFORM", "VEGETAMOD-VEGETA_ARTIFICIAL_MUTATION",
            "VEGETAMOD-VEGETA_ULTRA_EGO", "VEGETAMOD-VEGETA_ULTRA_EGO_DESTROYER",
            // End Transformation: he flexes, then his lower form shows
            "VEGETAMOD-VEGETA_END_TRANSFORMATION"
        };

        public static void AfterCardPlayed(Player player, CardPlay cardPlay)
        {
            try
            {
                CardModel card = cardPlay == null ? null : cardPlay.Card;
                string id = card == null || ((AbstractModel)card).Id == null ? null : ((AbstractModel)card).Id.Entry;
                bool transform = id != null && Transforms.Contains(id);
                if (player == null || player.Creature == null || id == null || !(Cards.Contains(id) || transform) || card.Owner != player) { return; }
                Creature me = player.Creature;
                if (!VegetaFxKit.IsVegeta(me) || VegetaGogetaPower.IsFused(me)) { return; }
                if (transform && (id != EndId || SteppingToSsj(me))) { HoldLook(me); }
                if (!transform || !VegetaTransformScene.Begin(me, id)) { Charge(me); }
                if ((id == "VEGETAMOD-VEGETA_CHARGE_KI" || id == "VEGETAMOD-VEGETA_BORN_A_PRINCE") && me.HasPower<VegetaGreatApePower>()) { VegetaApeHowl.Charge(me); }
                if (transform) { Reshow(me); }
            }
            catch (Exception ex)
            {
                GD.PrintErr("[Vegeta] charge pose skipped: " + ex.Message);
            }
        }

        // Blue -> Blue Evolved and Ultra Ego -> Destroyer remove the old form's power directly (not through the clears that hold his
        // look, VegetaFrames.HoldLook), so between the old form going and the new one arriving he showed base Vegeta for 0.5-1 s, on
        // both players' screens (End Transformation from SSJ2 to SSJ1 too).
        private const string EndId = "VEGETAMOD-VEGETA_END_TRANSFORMATION";

        // End Transformation from Super Saiyan 2 or 3 lands on a lower Super Saiyan stage (it flashed base too); from stage 1 or
        // Super Vegeta it ends in base Vegeta, so no hold there
        private static bool SteppingToSsj(Creature me)
        {
            string idle = null;
            try { idle = VegetaSpriteChooser.IdleSprite(me); } catch (Exception __caught1) { VegetaMod.VegetaCode.Characters.VegetaLog.Caught(__caught1, "VegetaChargePose"); }
            return idle != null && (idle.Contains("_super_saiyan_2") || idle.Contains("_super_saiyan_3"));
        }

        private static void HoldLook(Creature me)
        {
            try
            {
                VegetaFrames.HoldLook(me);
            }
            catch (Exception ex) { GD.PrintErr("[Vegeta] form look hold skipped: " + ex.Message); }
        }

        private static void Charge(Creature me)
        {
            if (me == null || me.IsDead) { return; }
            NCombatRoom room = NCombatRoom.Instance;
            NCreature node = room == null ? null : room.GetCreatureNode(me);
            Sprite2D model = node == null || node.Visuals == null ? null : node.Visuals.GetNodeOrNull<Sprite2D>(new NodePath("StaticModel"));
            if (model == null || !GodotObject.IsInstanceValid(model)) { return; }
            string attack = VegetaFormVisuals.ResolveAttackPosePath(me);
            if (string.IsNullOrEmpty(attack) || !attack.EndsWith("_attack_pose.png", StringComparison.Ordinal)) { return; }
            string pose = attack.Substring(0, attack.Length - "_attack_pose.png".Length) + "_charge_pose.png";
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
                        if (me == null || me.IsDead || VegetaGogetaPower.IsFused(me)) { return; }
                        VegetaFormVisuals.Refresh(me);
                    }
                    catch (Exception ex) { GD.PrintErr("[Vegeta] charge pose re-show skipped: " + ex.Message); }
                };
            }
        }
    }
}
