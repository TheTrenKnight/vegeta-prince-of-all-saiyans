// VegetaAbandonPopupOpenedHook: game hook, postfix when the "abandon run?" popup opens: hides Vegeta's pictures so they do not draw
// over it.

using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using VegetaMod.VegetaCode.Cards;

namespace VegetaMod.VegetaCode.Patches;

[HarmonyPatch(typeof(NAbandonRunConfirmPopup), "_EnterTree")]
public static class VegetaAbandonPopupOpenedHook
{
	public static void Postfix(NAbandonRunConfirmPopup __instance)
	{
		VegetaSmallCode.AbandonOpened(__instance);
	}
}
