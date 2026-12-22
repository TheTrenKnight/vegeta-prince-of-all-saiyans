// VegetaCreatureReadyHook: game hook, postfix on NCreature._Ready: loads Vegeta's pose pictures ahead and shows his current form's
// look.

using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Combat;
using VegetaMod.VegetaCode.Cards;
using VegetaMod.VegetaCode.Presentation;

namespace VegetaMod.VegetaCode.Patches;

[HarmonyPatch(typeof(NCreature), "_Ready")]
public static class VegetaCreatureReadyHook
{
	public static void Postfix(NCreature __instance)
	{
		VegetaFrames.CreatureLook(__instance);
	}
}
