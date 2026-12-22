using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Screens.CardSelection;
using VegetaMod.VegetaCode.Cards;

namespace VegetaMod.VegetaCode.Patches;

[HarmonyPatch(typeof(NCardGridSelectionScreen), "AfterOverlayOpened")]
public static class VegetaCardGridOpenedHook
{
	public static void Prefix()
	{
		VegetaSmallCode.CardPickOpening();
	}

	[HarmonyPatch(typeof(NCardGridSelectionScreen), "AfterOverlayClosed")]
	[HarmonyPostfix]
	public static void Postfix()
	{
		VegetaSmallCode.CardPickDone();
	}
}
