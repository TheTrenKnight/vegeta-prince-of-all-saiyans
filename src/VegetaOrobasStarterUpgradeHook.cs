// VegetaOrobasStarterUpgradeHook: game hook, postfix on TouchOfOrobas.GetUpgradedStarterRelic: Touch of Orobas upgrades the Saiyan
// Scouter into Royal Pedigree.

using HarmonyLib;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;
using VegetaMod.VegetaCode.Cards;

namespace VegetaMod.VegetaCode.Patches;

[HarmonyPatch(typeof(TouchOfOrobas), "GetUpgradedStarterRelic")]
public static class VegetaOrobasStarterUpgradeHook
{
	public static void Postfix(RelicModel starterRelic, ref RelicModel __result)
	{
		VegetaSmallCode.TouchOfOrobas(starterRelic, ref __result);
	}
}
