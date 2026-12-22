// VegetaEnergyOrbReadyHook: game hook, postfix on NEnergyCounter._Ready: Vegeta's energy counter becomes the orange Dragon Ball
// (VegetaDragonBall).

using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Combat;
using VegetaMod.VegetaCode.Cards;
using VegetaMod.VegetaCode.Presentation;

namespace VegetaMod.VegetaCode.Patches;

[HarmonyPatch(typeof(NEnergyCounter), "_Ready")]
public static class VegetaEnergyOrbReadyHook
{

	public static void Postfix(NEnergyCounter __instance)
	{
		VegetaDragonBall.Counter(__instance);
	}
}
