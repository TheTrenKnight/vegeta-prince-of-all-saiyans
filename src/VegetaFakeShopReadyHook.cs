// VegetaFakeShopReadyHook: game hook, postfix on NFakeMerchant._Ready: shows Vegeta's own picture at the fake merchant event
// (VegetaPatchCode.FakeMerchant).

using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Events.Custom;
using VegetaMod.VegetaCode.Cards;

namespace VegetaMod.VegetaCode.Patches;

[HarmonyPatch(typeof(NFakeMerchant), "_Ready")]
public static class VegetaFakeShopReadyHook
{
	private const string MerchantModelPath = "res://Vegeta/Images/Charui/vegeta_merchant_model.png";

	private const string FallbackModelPath = "res://Vegeta/Images/Charui/vegeta_combat_model.png";

	public static void Postfix(NFakeMerchant __instance)
	{
		VegetaPatchCode.FakeMerchant(__instance);
	}
}
