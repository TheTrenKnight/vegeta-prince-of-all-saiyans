// VegetaCardReloadKiIconHook: game hook, postfix on NCard.Reload: draws Vegeta's Ki icon and cost on his cards
// (VegetaRunAndUiHooks.CardIcons).

using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Cards;
using VegetaMod.VegetaCode.Cards;

namespace VegetaMod.VegetaCode.Patches;

[HarmonyPatch(typeof(NCard), "Reload")]
public static class VegetaCardReloadKiIconHook
{
	private const string EnergyIcon = "res://images/packed/sprite_fonts/vegeta_energy_icon.png";

	private const string Star1 = "res://images/ui/combat/vegeta_energy_star.png";

	private const string Star2 = "res://images/ui/combat/vegeta_energy_star_layer_2.png";

	private const string Star3 = "res://images/ui/combat/vegeta_energy_star_layer_3.png";

	public static void Postfix(NCard __instance)
	{
		VegetaPatchCode.CardIcons(__instance);
	}
}
