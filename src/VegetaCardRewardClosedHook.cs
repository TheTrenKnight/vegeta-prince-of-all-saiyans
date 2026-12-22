// VegetaCardRewardClosedHook: game hook, on the card reward screen opening and closing: hides the room's Vegeta pictures under it
// and puts them back after.

using MegaCrit.Sts2.Core.Nodes.Screens.CardSelection;
using VegetaMod.VegetaCode.Cards;

namespace VegetaMod.VegetaCode.Patches;

public static class VegetaCardRewardClosedHook
{
	public static void Postfix(NCardRewardSelectionScreen __instance)
	{
		VegetaSmallCode.CardRewardOpened(__instance);
	}

	public static void AfterClosed(NCardRewardSelectionScreen __instance)
	{
		VegetaSmallCode.CardRewardClosed(__instance);
	}
}
