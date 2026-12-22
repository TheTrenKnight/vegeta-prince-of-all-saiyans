// VegetaReviveAnimHook: game hook, postfix on NCreature.StartReviveAnim: puts Vegeta's current form's look back when he revives.

using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Combat;
using VegetaMod.VegetaCode.Cards;

namespace VegetaMod.VegetaCode.Patches;

[HarmonyPatch(typeof(NCreature), "StartReviveAnim")]
public static class VegetaReviveAnimHook
{
	public static void Postfix(NCreature __instance)
	{
		VegetaSmallCode.CreatureLook(__instance);
	}
}
