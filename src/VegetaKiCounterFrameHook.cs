// VegetaKiCounterFrameHook: game hook, postfix on NStarCounter._Process: gives Vegeta's Ki counter its star frame
// (VegetaRunAndUiHooks.StarCounterFrame).

using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Combat;
using VegetaMod.VegetaCode.Cards;

namespace VegetaMod.VegetaCode.Patches;

[HarmonyPatch(typeof(NStarCounter), "_Process")]
public static class VegetaKiCounterFrameHook
{
	private const string Star1 = "res://images/ui/combat/vegeta_energy_star.png";

	private const string Star2 = "res://images/ui/combat/vegeta_energy_star_layer_2.png";

	private const string Star3 = "res://images/ui/combat/vegeta_energy_star_layer_3.png";

	public static void Postfix(NStarCounter __instance)
	{
		VegetaPatchCode.StarCounterFrame(__instance);
	}
}
