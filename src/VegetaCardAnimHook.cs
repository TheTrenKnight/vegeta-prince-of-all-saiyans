using System;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Models;
using VegetaMod.VegetaCode.Characters;
using VegetaMod.VegetaCode.Presentation;

namespace VegetaMod.VegetaCode.Patches
{
    // Vegeta's card animations for every card he plays.
    // The hook runs on every player's screen, as the relic's did.
    [HarmonyPatch(typeof(Hook), "BeforeCardPlayed")]
    public static class VegetaCardAnimHook
    {
        public static void Prefix(ICombatState combatState, CardPlay cardPlay)
        {
            try
            {
                CardModel card = cardPlay == null ? null : cardPlay.Card;
                Player owner = card == null ? null : card.Owner;
                if (owner == null || !(owner.Character is VegetaMod.VegetaCode.Characters.Vegeta)) { return; }
                if (VegetaSceneWait.EmptyRepeat(cardPlay)) { return; }
                VegetaCombatPresentation.TryPlayAttackWindup(owner, cardPlay);
            }
            catch (Exception ex)
            {
                GD.PrintErr("[Vegeta] card animation skipped: " + ex.Message);
            }
        }
    }
}
