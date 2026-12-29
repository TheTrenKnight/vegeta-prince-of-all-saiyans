using System;
using System.Threading.Tasks;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Hooks;

namespace VegetaMod.VegetaCode.Forms
{
    [HarmonyPatch(typeof(Hook), "AfterCardPlayed")]
    public static class VegetaFullHandPatch
    {
        [HarmonyPriority(Priority.Last)]
        public static void Postfix(ref Task __result, CardPlay cardPlay)
        {
            try
            {
                if (__result == null || cardPlay == null || cardPlay.Card == null || cardPlay.Card.Owner == null) { return; }
                if (!(cardPlay.Card.Owner.Character is VegetaMod.VegetaCode.Characters.Vegeta)) { return; }
                __result = VegetaEndAnyForm.FullHandAfter(__result, cardPlay);
            }
            catch (Exception ex) { GD.PrintErr("[Vegeta] full hand hook: " + ex.Message); }
        }
    }
}
