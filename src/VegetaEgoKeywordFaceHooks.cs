using System.Collections.Generic;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models;
using VegetaMod.VegetaCode.Cards;

namespace VegetaMod.VegetaCode.Patches;

public static class VegetaEgoKeywordFaceHooks
{
	public static void TryApply(Harmony harmony)
	{
		VegetaPatchCode.BlutzOnFaceSetUp(harmony);
	}

	public static void CanonicalKeywordsPostfix(CardModel __instance, ref IEnumerable<CardKeyword> __result)
	{
		VegetaPatchCode.AddBlutz(__instance, ref __result);
	}
}
