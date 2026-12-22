// VegetaDeathAnimHook: game hook, postfix on NCreature.StartDeathAnim: switches Vegeta to his defeated look.

using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Combat;
using VegetaMod.VegetaCode.Cards;

namespace VegetaMod.VegetaCode.Patches;

[HarmonyPatch(typeof(NCreature), "StartDeathAnim")]
public static class VegetaDeathAnimHook
{
	public static void Postfix(NCreature __instance)
	{
		VegetaSmallCode.CreatureLook(__instance);
	}
}
