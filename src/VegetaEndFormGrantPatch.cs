using System;
using System.Threading.Tasks;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Hooks;
using VegetaMod.VegetaCode.Cards;

namespace VegetaMod.VegetaCode.Forms
{
    // Any form hands out End Transformation: after the game's "a card was played" hook finishes for a Vegeta player's card,
    // VegetaEndAnyForm.GrantAfter adds End Transformation to his hand when he is in a form and has none.
    [HarmonyPatch(typeof(Hook), "AfterCardPlayed")]
    public static class VegetaEndFormGrantPatch
    {
        public static void Postfix(ref Task __result, ICombatState combatState, PlayerChoiceContext choiceContext, CardPlay cardPlay)
        {
            try
            {
                if (__result == null || cardPlay == null || cardPlay.Card == null || cardPlay.Card.Owner == null) { return; }
                if (!(cardPlay.Card.Owner.Character is VegetaMod.VegetaCode.Characters.Vegeta)) { return; }
                __result = VegetaEndAnyForm.GrantAfter(__result, cardPlay);
            }
            catch (Exception ex) { GD.PrintErr("[Vegeta] End Transformation grant hook: " + ex.Message); }
        }
    }
}
