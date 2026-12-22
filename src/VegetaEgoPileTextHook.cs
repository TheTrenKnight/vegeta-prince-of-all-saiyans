// VegetaEgoPileTextHook: game hook, postfix on CardModel.GetDescriptionForPile: adds the Ego keyword line to the card text
// (VegetaPatchCode.BlutzLine).

using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using MegaCrit.Sts2.Core.Models;
using VegetaMod.VegetaCode.Cards;

namespace VegetaMod.VegetaCode.Patches;

[HarmonyPatch]
public static class VegetaEgoPileTextHook
{
	private static IEnumerable<MethodBase> TargetMethods()
	{
		return VegetaPatchCode.CardTextMethods();
	}

	[HarmonyPostfix]
	public static void Postfix(CardModel __instance, ref string __result)
	{
		VegetaPatchCode.BlutzLine(__instance, ref __result);
	}
}
