// VegetaDustyTomeObtainedHook: game hook, prefix on DustyTome.AfterObtained: for Vegeta the tome's Ancient card is Father-Son Galick
// Gun.

using HarmonyLib;
using MegaCrit.Sts2.Core.Models.Relics;
using VegetaMod.VegetaCode.Cards;

namespace VegetaMod.VegetaCode.Patches;

[HarmonyPatch(typeof(DustyTome), "AfterObtained")]
public static class VegetaDustyTomeObtainedHook
{
	[HarmonyPrefix]
	public static void Prefix(DustyTome __instance)
	{
		VegetaSmallCode.TomeBeforeObtained(__instance);
	}
}
