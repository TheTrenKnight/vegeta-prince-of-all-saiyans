using System.Collections.Generic;
using HarmonyLib;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;
using VegetaMod.VegetaCode.Cards.Ancient;
using VegetaMod.VegetaCode.Cards.Uncommon;
using VegetaMod.VegetaCode.Cards.Basic;

namespace VegetaMod.VegetaCode.Patches
{
    // Archaic Tooth: the relic Orobas offers turns a starter card into its Ancient version (Bash -> Break, Dualcast -> Quadcast,
    // ...) from the list this getter builds each time.
    [HarmonyPatch(typeof(ArchaicTooth), "TranscendenceUpgrades", MethodType.Getter)]
    public static class VegetaArchaicToothHook
    {
        public static void Postfix(Dictionary<ModelId, CardModel> __result)
        {
            if (__result == null)
            {
                return;
            }
            ModelId chargeKi = ((AbstractModel)ModelDb.Card<VegetaChargeKi>()).Id;
            if (!__result.ContainsKey(chargeKi))
            {
                __result.Add(chargeKi, (CardModel)(object)ModelDb.Card<VegetaBornAPrince>());
            }
        }
    }
}
