using System;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Rooms;
using VegetaMod.VegetaCode.Characters;

namespace VegetaMod.VegetaCode.Patches
{
    // Vegeta's win line: when the combat screen shows a won fight, he says one of his two lines (VegetaVoiceLines.Won).
    [HarmonyPatch(typeof(NCombatUi), "OnCombatWon")]
    public static class VegetaVoiceWinPatch
    {
        public static void Postfix(CombatRoom room)
        {
            try
            {
                VegetaVoiceLines.Won(room);
            }
            catch (Exception __caught1) { VegetaMod.VegetaCode.Characters.VegetaLog.Caught(__caught1, "VegetaVoiceWinPatch");
            }
        }
    }
}
