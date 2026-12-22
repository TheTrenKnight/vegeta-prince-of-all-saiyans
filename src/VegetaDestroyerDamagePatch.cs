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
    // Feeds the Destroyer meter from the game's own "damage received" event, like VegetaEgoDamagePatch feeds Ego: only hits that
    // take HP from a Vegeta player in Ultra Ego form are touched; the game's Task is finished first.
    public static class VegetaDestroyerDamagePatch
    {
        public static void Destroyer(ref Task __result, PlayerChoiceContext choiceContext, Creature target, DamageResult result, Creature dealer, CardModel cardSource)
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
                if (!target.HasPower<VegetaUltraEgoPower>() || target.HasPower<VegetaUltraEgoDestroyerPower>())
                {
                    return;
                }
                __result = VegetaDestroyerPower.AfterDamage(__result, choiceContext, owner, target, result, dealer, cardSource);
            }
            catch (Exception ex)
            {
                GD.PrintErr("[Vegeta] Destroyer meter skipped a hit: " + ex.Message);
            }
        }
    }
}
