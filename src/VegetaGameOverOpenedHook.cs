// VegetaGameOverOpenedHook: game hook, postfix when the game-over screen opens: sets up Vegeta's pictures for it.

using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Screens.GameOverScreen;
using VegetaMod.VegetaCode.Cards;

namespace VegetaMod.VegetaCode.Patches;

[HarmonyPatch(typeof(NGameOverScreen), "AfterOverlayOpened")]
public static class VegetaGameOverOpenedHook
{
	public static void Postfix(NGameOverScreen __instance)
	{
		VegetaSmallCode.GameOverShown(__instance);
	}
}
