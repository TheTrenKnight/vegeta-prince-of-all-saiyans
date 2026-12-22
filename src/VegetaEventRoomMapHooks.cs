// VegetaEventRoomMapHooks: game hook, postfixes on the map screen opening and closing: while it is open, the event room (when Vegeta
// is in the run or one of his events is showing) and the arena are hidden, then shown again.

using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;
using VegetaMod.VegetaCode.Cards;

namespace VegetaMod.VegetaCode.Patches;

public static class VegetaEventRoomMapHooks
{
	[HarmonyPatch(typeof(NMapScreen), "Open")]
	public static class HideEventRoomWhenMapOpens
	{
		public static void Postfix()
		{
			VegetaRunAndUiHooks.MapOpened();
		}
	}

	[HarmonyPatch(typeof(NMapScreen), "Close")]
	public static class ShowEventRoomWhenMapCloses
	{
		public static void Postfix()
		{
			VegetaRunAndUiHooks.MapClosed();
		}
	}
}
