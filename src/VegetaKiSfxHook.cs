using System;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using VegetaMod.VegetaCode.Characters;
using VegetaMod.VegetaCode.Powers;
using VegetaMod.VegetaCode.Cards;

namespace VegetaMod.VegetaCode.Presentation
{
    // Vegeta's ki sounds.
    [HarmonyPatch(typeof(VegetaPrideAndMutation), "CardPlayed")]
    public static class VegetaKiSfxHook
    {
        private const string Card = "VEGETAMOD-VEGETA_";

        public static void Postfix(Player player, CardPlay cardPlay)
        {
            try
            {
                CardModel card = cardPlay == null ? null : cardPlay.Card;
                string id = card == null || ((AbstractModel)card).Id == null ? null : ((AbstractModel)card).Id.Entry;
                if (player == null || player.Creature == null || id == null || card.Owner != player) { return; }
                if (!VegetaFxKit.IsVegeta(player.Creature) || VegetaGogetaPower.IsFused(player.Creature)) { return; }
                string name = SoundFor(id);
                if (name != null) { VegetaKiSfx.Play(player.Creature, name); }
            }
            catch (Exception ex)
            {
                GD.PrintErr("[Vegeta] ki sound skipped: " + ex.Message);
            }
        }

        public static string SoundFor(string id)
        {
            if (id == Card + "KI_BLAST") { return "vegeta_ki_blast"; }
            if (id == Card + "ENERGY_RINGS") { return "vegeta_energy_rings"; }
            if (id == Card + "GALICK_GUN" || id == Card + "FATHER_SON_GALICK_GUN") { return "vegeta_galick_gun"; }   // also the Great Ape's
            if (id == Card + "FINAL_SHINE_ATTACK") { return "vegeta_final_shine_attack"; }
            if (id == Card + "FINAL_FLASH") { return "vegeta_final_flash"; }
            if (id == Card + "GOD_FINAL_FLASH") { return "vegeta_god_final_flash"; }
            if (id == Card + "BIG_BANG_ATTACK") { return "vegeta_big_bang_attack"; }
            if (id == Card + "FINAL_EXPLOSION" || id == Card + "FULL_POWER_FINAL_EXPLOSION") { return "vegeta_final_explosion"; }
            if (id == Card + "SHINE_SHOT") { return "vegeta_shine_shot"; }
            if (id == Card + "EGO_BLAST") { return "vegeta_ego_blast"; }
            if (id == Card + "COUNTER_BLAST") { return "vegeta_counter_blast"; }
            if (id == Card + "RUTHLESS_ELIMINATION") { return "vegeta_ruthless_elimination"; }
            if (id == Card + "POWER_BALL") { return "vegeta_power_ball"; }
            if (id == Card + "HAKAI") { return "vegeta_hakai"; }
            if (id == Card + "PRINCE_OF_ALL_SAIYANS") { return "vegeta_prince"; }
            if (id == Card + "GREAT_APE_DESTRUCTION") { return "vegeta_great_ape_destruction"; }
            if (id == Card + "HIGH_SPEED_IMPACT") { return "vegeta_high_speed_impact"; }
            return null;
        }
    }
}
