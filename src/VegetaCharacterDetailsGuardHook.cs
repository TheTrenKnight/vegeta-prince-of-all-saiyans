// VegetaCharacterDetailsGuardHook: game hook, prefix on CharacterModel.AddDetailsTo: skips empty detail lines so the character info
// panel does not show blanks.

using HarmonyLib;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using VegetaMod.VegetaCode.Cards;

namespace VegetaMod.VegetaCode.Patches;

[HarmonyPatch(typeof(CharacterModel), "AddDetailsTo")]
public static class VegetaCharacterDetailsGuardHook
{
	public static bool Prefix(CharacterModel __instance, LocString str)
	{
		return VegetaSmallCode.DetailsSafe(__instance, str);
	}
}
