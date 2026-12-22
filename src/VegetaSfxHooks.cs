// VegetaSfxHooks: game hooks: Vegeta's character-select transition sound replaces the game's wipe, and his voice line plays when he
// is selected.

using System;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Nodes.Screens.CharacterSelect;
using VegetaMod.VegetaCode.Cards;

namespace VegetaMod.VegetaCode.Patches;

[HarmonyPatch]
public static class VegetaSfxHooks
{
	[HarmonyPatch(typeof(SfxCmd), "Play", new Type[]
	{
		typeof(string),
		typeof(float)
	})]
	[HarmonyPrefix]
	public static bool SfxPlayPrefix(string sfx)
	{
		return VegetaPatchCode.TransitionSound(sfx);
	}

	[HarmonyPatch(typeof(NCharacterSelectButton), "Select")]
	[HarmonyPostfix]
	public static void SelectPostfix(NCharacterSelectButton __instance)
	{
		VegetaPatchCode.SelectVoice(__instance);
	}
}
