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
    // Ego and Destroyer from dealing damage, take 2.
    [HarmonyPatch(typeof(Hook), "AfterDamageGiven")]
    public static class VegetaEgoOnHitGivenPatch
    {
        public static void Postfix(ref Task __result, PlayerChoiceContext choiceContext, Creature dealer, DamageResult results, Creature target, CardModel cardSource)
        {
            try
            {
                if (__result == null || target == null || dealer == null || results == null || results.UnblockedDamage <= 0)
                {
                    return;
                }
                Player owner = dealer.Player;
                if (owner == null || owner.Creature != dealer || !(owner.Character is VegetaMod.VegetaCode.Characters.Vegeta) || target.Side == dealer.Side)
                {
                    return;
                }
                __result = AfterHit(__result, choiceContext, owner, cardSource);
            }
            catch (Exception ex)
            {
                GD.PrintErr("[Vegeta] Ego on hit skipped: " + ex.Message);
            }
        }

        private static async Task AfterHit(Task original, PlayerChoiceContext choiceContext, Player owner, CardModel cardSource)
        {
            await original;
            await VegetaEgoPower.GainEgo(choiceContext, owner, 1m, cardSource);
            Creature self = owner.Creature;
            if (self != null && self.HasPower<VegetaUltraEgoPower>() && !self.HasPower<VegetaUltraEgoDestroyerPower>())
            {
                await VegetaDestroyerPower.Gain(choiceContext, owner, 1m);
            }
        }
    }
}
