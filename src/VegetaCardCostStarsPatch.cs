using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Cards;

namespace VegetaMod.VegetaCode.Presentation
{
    [HarmonyPatch(typeof(NCard), "UpdateEnergyCostVisuals")]
    public static class VegetaCardCostStarsPatch
    {
        public static void Postfix(NCard __instance)
        {
            VegetaOrbFx.CardStars((Node)(object)__instance);
        }
    }
}
