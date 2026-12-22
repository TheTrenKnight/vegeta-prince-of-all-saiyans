// VegetaMapOpenedHook: game hook, prefix on NMapScreen.Open: outside a fight (or as one ends), hides the room's Vegeta pictures and
// his body while the map is open.

using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;
using VegetaMod.VegetaCode.Cards;

namespace VegetaMod.VegetaCode.Patches;

[HarmonyPatch(typeof(NMapScreen), "Open")]
public static class VegetaMapOpenedHook
{
	public static void Prefix()
	{
		VegetaPatchCode.MapOpened();
	}
}
