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
                bool form = VegetaFormSounds.CardPlayed(player.Creature, id);
                string name = form ? null : SoundFor(id);
                if (name != null) { VegetaKiSfx.PlayAfterUnlessNext(player.Creature, name, name == "vegeta_final_flash" || name == "vegeta_god_final_flash" ? VegetaMod.VegetaCode.Helpers.VegetaVoiceLanguage.FlashExtra : 0f); }
                VegetaSoundPicks.SayLine(player.Creature, id);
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
            if (id == Card + "CHARGE_KI" || id == Card + "BORN_A_PRINCE") { return "vegeta_charge_ki"; }
            if (id == Card + "END_TRANSFORMATION") { return "vegeta_power_down"; }
            if (id == Card + "BESTOW_KI") { return "vegeta_warm_swell"; }
            if (id == Card + "MAJIN_ENERGY") { return "vegeta_dark_power_up"; }
            if (id == Card + "POWER_OF_EGO") { return "vegeta_dark_surge"; }
            if (id == Card + "AWAKENING_TO_THE_DIVINE_REALM") { return "vegeta_beerus_wisdom"; }
            if (id == Card + "STRANGE_COUPLING") { return "vegeta_ignorance"; }
            if (id == Card + "PRINCE_STEP") { return "vegeta_spiritual_body"; }
            if (id == Card + "DEFENSIVE_HEAD_MOVEMENT") { return "vegeta_training"; }
            if (id == Card + "DISRUPTING_STRIKE") { return "vegeta_disrupting_strike"; }
            if (id == Card + "BEERUS_WISDOM") { return "vegeta_beerus_wisdom"; }
            if (id == Card + "IGNORANCE") { return "vegeta_ignorance"; }
            if (id == Card + "SENZU_BEAN") { return "vegeta_senzu_bean"; }
            if (id == Card + "SPIRITUAL_BODY") { return "vegeta_spiritual_body"; }
            if (id == Card + "WOUNDED_PRIDE") { return "vegeta_wounded_pride"; }
            // one sound for each kind of card
            if (id == Card + "SPIRIT_TRAINING" || id == Card + "DIVINE_TRAINING" || id == Card + "HYPERBOLIC_TIME_CHAMBER" || id == Card + "INTENSE_SPARRING" || id == Card + "GRAVITY_TRAINING") { return "vegeta_training"; }
            if (id == Card + "SLEEP" || id == Card + "RELUCTANT_PEACE" || id == Card + "FAMILY_OUTING" || id == Card + "RESTORATION_HEAL" || id == Card + "RESTORATION_REVIVE") { return "vegeta_calm"; }
            if (id == Card + "PURE_RAGE" || id == Card + "POWER_THROUGH_RAGE" || id == Card + "SAIYAN_WRATH" || id == Card + "PRINCES_RAMPAGE" || id == Card + "HYPER_MODE") { return "vegeta_rage"; }
            if (id == Card + "DRAGON_BALL_WISH_IMMORTALITY" || id == Card + "DRAGON_BALL_WISH_POWER" || id == Card + "DRAGON_BALL_WISH_RESTORATION" || id == Card + "BLACK_STAR_DRAGON_BALLS") { return "vegeta_wish"; }
            return null;
        }
    }
}
