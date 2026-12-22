// CellGamesEntryPatch: game hook, prefix on RunManager.EnterRoom: when the Architect's room would open for a party with Vegeta, the
// Cell Games open instead, once per run (VegetaRunAndUiHooks.CellGate, then VegetaFriezaChain.CellGate).

using System.Threading.Tasks;
using HarmonyLib;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using VegetaMod.VegetaCode.Cards;

namespace VegetaMod.VegetaCode.Patches;

[HarmonyPatch(typeof(RunManager), "EnterRoom")]
public static class CellGamesEntryPatch
{
	[HarmonyPrefix]
	public static bool Prefix(AbstractRoom room, RunManager __instance, ref Task __result)
	{
		return VegetaPatchCode.CellGate(room, __instance, ref __result);
	}
}
