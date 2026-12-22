using System;
using System.Threading.Tasks;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Models;
using VegetaMod.VegetaCode.Powers;

namespace VegetaMod.VegetaCode.Patches
{
    // Feeds the Ego meter from the game's own "damage received" event, which runs for every hit in every combat, so the meter does
    // not depend on any relic (the old Ultra Ego roll only ran through the Saiyan Scouter). Only hits that take HP from a Vegeta
    // player are touched: the game's Task is replaced by one that first finishes it, then adds Ego.
    [HarmonyPatch(typeof(Hook), "AfterDamageReceived")]
    public static class VegetaEgoDamagePatch
    {
        public static void Postfix(ref Task __result, PlayerChoiceContext choiceContext, Creature target, DamageResult result, Creature dealer, CardModel cardSource)
        {
            Ego(ref __result, choiceContext, target, result, dealer, cardSource);
            VegetaDestroyerDamagePatch.Destroyer(ref __result, choiceContext, target, result, dealer, cardSource);
        }

        private static void Ego(ref Task __result, PlayerChoiceContext choiceContext, Creature target, DamageResult result, Creature dealer, CardModel cardSource)
        {
            try
            {
                if (__result == null || target == null || result == null || result.UnblockedDamage <= 0)
                {
                    return;
                }
                Player owner = target.Player;
                if (owner == null || owner.Creature != target || !(owner.Character is VegetaMod.VegetaCode.Characters.Vegeta))
                {
                    return;
                }
                __result = VegetaEgoPower.AfterDamage(__result, choiceContext, owner, target, result, dealer, cardSource);
            }
            catch (Exception ex)
            {
                GD.PrintErr("[Vegeta] Ego meter skipped a hit: " + ex.Message);
            }
        }
    }
}
