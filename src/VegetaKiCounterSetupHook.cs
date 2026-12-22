// VegetaKiCounterSetupHook: game hook, postfix on NStarCounter.Initialize: Vegeta's Ki counter gets his star art and tooltip.

using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Nodes.Combat;
using VegetaMod.VegetaCode.Cards;

namespace VegetaMod.VegetaCode.Patches;

[HarmonyPatch(typeof(NStarCounter), "Initialize")]
public static class VegetaKiCounterSetupHook
{
	private const string Star1 = "res://images/ui/combat/vegeta_energy_star.png";

	private const string Star2 = "res://images/ui/combat/vegeta_energy_star_layer_2.png";

	private const string Star3 = "res://images/ui/combat/vegeta_energy_star_layer_3.png";

	public static void Postfix(NStarCounter __instance, Player player)
	{
		VegetaPatchCode.StarCounterSetUp(__instance, player);
	}
}
