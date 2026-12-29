using System;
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
    // Vegeta's Dive Kick.
    public static class VegetaDiveKickPose
    {
        public const string Card = "VEGETAMOD-VEGETA_DIVE_KICK";
        // Dragon Throw too: the same punch with <standing>_dragonthrow_pose.png (the throw) held 0.4 s, led in by reach / grab /
        // swing and out by recover (VegetaFrames.VegetaDragonThrow)
        public const string Throw = "VEGETAMOD-VEGETA_DRAGON_THROW";
        // Supermassive Uppercut too: the same punch with <standing>_uppercut_pose.png held 0.45 s, led in by crouch / coil and out
        // by recover (VegetaFrames.VegetaUppercut)
        public const string Uppercut = "VEGETAMOD-VEGETA_SUPERMASSIVE_UPPERCUT";

        public static void AfterCardPlayed(Player player, CardPlay cardPlay)
        {
            try
            {
                CardModel card = cardPlay == null ? null : cardPlay.Card;
                string id = card == null || ((AbstractModel)card).Id == null ? null : ((AbstractModel)card).Id.Entry;
                if (player == null || player.Creature == null || (id != Card && id != Throw && id != Uppercut) || card.Owner != player) { return; }
                bool kick = id == Card;
                Creature me = player.Creature;
                if (!VegetaFxKit.IsVegeta(me) || VegetaGogetaPower.IsFused(me) || me.IsDead) { return; }
                NCombatRoom room = NCombatRoom.Instance;
                NCreature node = room == null ? null : room.GetCreatureNode(me);
                Sprite2D model = node == null || node.Visuals == null ? null : node.Visuals.GetNodeOrNull<Sprite2D>(new NodePath("StaticModel"));
                if (model == null || !GodotObject.IsInstanceValid(model)) { return; }
                string attack = VegetaFormVisuals.ResolveAttackPosePath(me);
                if (string.IsNullOrEmpty(attack) || !attack.EndsWith("_attack_pose.png", StringComparison.Ordinal)) { return; }
                string pose = attack.Substring(0, attack.Length - "_attack_pose.png".Length) + (kick ? "_divekick_pose.png" : id == Uppercut ? "_uppercut_pose.png" : "_dragonthrow_pose.png");
                VegetaPoseAttacks.Melee(player, cardPlay, id, me, model, node.Visuals, ResourceLoader.Exists(pose, "") ? pose : attack, kick ? 0.61f : id == Uppercut ? 0.59f : 0.62f);
                if (id == Throw) { VegetaDragonThrowSwoosh.Start(model, pose, false); }
            }
            catch (Exception ex)
            {
                GD.PrintErr("[Vegeta] Dive Kick skipped: " + ex.Message);
            }
        }

        private static Sprite2D ThrowModel(CardModel card, out Creature me, out NCreature node)
        {
            me = card == null || card.Owner == null ? null : card.Owner.Creature;
            node = null;
            if (me == null || !VegetaFxKit.IsVegeta(me) || VegetaGogetaPower.IsFused(me) || me.IsDead) { return null; }
            NCombatRoom room = NCombatRoom.Instance;
            node = room == null ? null : room.GetCreatureNode(me);
            Sprite2D model = node == null || node.Visuals == null ? null : node.Visuals.GetNodeOrNull<Sprite2D>(new NodePath("StaticModel"));
            return model != null && GodotObject.IsInstanceValid(model) ? model : null;
        }

        public static void HoldThrow(CardModel card)
        {
            try
            {
                Creature me;
                NCreature node;
                Sprite2D model = ThrowModel(card, out me, out node);
                if (model != null) { VegetaRunUp.WaitForSecond(me); VegetaPoseHold.Bump(model, null, 1.1f); }
            }
            catch (Exception ex)
            {
                GD.PrintErr("[Vegeta] Dragon Throw hold skipped: " + ex.Message);
            }
        }

        public static void ReleaseThrow(CardModel card)
        {
            try
            {
                Creature me;
                NCreature node;
                Sprite2D model = ThrowModel(card, out me, out node);
                if (model != null) { VegetaRunUp.Leave(me); VegetaPoseHold.Release(model); }
            }
            catch (Exception ex)
            {
                GD.PrintErr("[Vegeta] Dragon Throw release skipped: " + ex.Message);
            }
        }

        public static void SecondThrow(CardModel card, CardPlay cardPlay)
        {
            try
            {
                Creature me;
                NCreature node;
                Sprite2D model = ThrowModel(card, out me, out node);
                if (model == null) { return; }
                string attack = VegetaFormVisuals.ResolveAttackPosePath(me);
                if (string.IsNullOrEmpty(attack) || !attack.EndsWith("_attack_pose.png", StringComparison.Ordinal)) { return; }
                string pose = attack.Substring(0, attack.Length - "_attack_pose.png".Length) + "_dragonthrow_pose.png";
                if (!ResourceLoader.Exists(pose, "")) { pose = attack; }
                VegetaHakaiVfx.SwapPose(me, model, pose, 0.48f);
                VegetaFrames.ReplayLastLead(model, pose, 0.08f);
                VegetaDragonThrowSwoosh.Start(model, pose, true);
                VegetaPoseAttacks.MeleeMotion(card.Owner, cardPlay, Throw, me, model, node.Visuals);
            }
            catch (Exception ex)
            {
                GD.PrintErr("[Vegeta] Dragon Throw second throw skipped: " + ex.Message);
            }
        }
    }
}
