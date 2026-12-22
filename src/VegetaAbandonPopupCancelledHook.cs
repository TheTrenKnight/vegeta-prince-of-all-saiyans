// VegetaAbandonPopupCancelledHook: game hook, prefix on the "abandon run?" popup's No button: shows Vegeta's pictures again (they
// were hidden while the popup was open).

using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using VegetaMod.VegetaCode.Cards;

namespace VegetaMod.VegetaCode.Patches;

[HarmonyPatch(typeof(NAbandonRunConfirmPopup), "OnNoButtonPressed")]
public static class VegetaAbandonPopupCancelledHook
{
	public static void Prefix(NAbandonRunConfirmPopup __instance)
	{
		VegetaSmallCode.AbandonCancelled(__instance);
	}
}
