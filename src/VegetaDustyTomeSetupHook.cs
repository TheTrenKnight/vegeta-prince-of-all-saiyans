// VegetaDustyTomeSetupHook: game hook, postfix on DustyTome.SetupForPlayer: for Vegeta the tome's Ancient card is Father-Son Galick
// Gun.

using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models.Relics;
using VegetaMod.VegetaCode.Cards;

namespace VegetaMod.VegetaCode.Patches;

[HarmonyPatch(typeof(DustyTome), "SetupForPlayer")]
public static class VegetaDustyTomeSetupHook
{
	[HarmonyPostfix]
	public static void Postfix(DustyTome __instance, Player player)
	{
		VegetaSmallCode.TomeAncientCard(__instance, player);
	}
}
