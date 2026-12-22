// VegetaShopRoomReadyHook: game hook, postfix on NMerchantRoom._Ready: shows Vegeta's own picture in the shop
// (VegetaHookWorks.ShopRoom).

using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using VegetaMod.VegetaCode.Cards;

namespace VegetaMod.VegetaCode.Patches;

[HarmonyPatch(typeof(NMerchantRoom), "_Ready")]
public static class VegetaShopRoomReadyHook
{
	private const string MerchantModelPath = "res://Vegeta/Images/Charui/vegeta_merchant_model.png";

	private const string FallbackModelPath = "res://Vegeta/Images/Charui/vegeta_combat_model.png";

	public static void Postfix(NMerchantRoom __instance)
	{
		VegetaPatchCode.MerchantRoom(__instance);
	}
}
