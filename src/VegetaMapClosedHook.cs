// VegetaMapClosedHook: game hook, prefix / postfix on NMapScreen.Close: when the map closes without travelling, the room's Vegeta
// pictures come back (VegetaFormRetrieval.MapClosed).

using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;
using VegetaMod.VegetaCode.Cards;
using VegetaMod.VegetaCode.Forms;

namespace VegetaMod.VegetaCode.Patches;

[HarmonyPatch(typeof(NMapScreen), "Close")]
public static class VegetaMapClosedHook
{
	public static void Prefix(NMapScreen __instance, out bool __state)
	{
		__state = __instance.IsOpen;
	}

	public static void Postfix(NMapScreen __instance, bool __state)
	{
		VegetaFormRetrieval.MapClosed(__instance, __state);
	}
}
