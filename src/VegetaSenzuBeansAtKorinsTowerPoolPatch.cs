// VegetaSenzuBeansAtKorinsTowerPoolPatch: game hook, on RunManager.GenerateRooms: adds Vegeta's events to the run's event pool
// (VegetaHookWorks.PoolModEvents).

using HarmonyLib;
using MegaCrit.Sts2.Core.Runs;
using VegetaMod.VegetaCode.Cards;

namespace VegetaMod.VegetaCode.Patches;

[HarmonyPatch(typeof(RunManager), "GenerateRooms")]
public static class VegetaSenzuBeansAtKorinsTowerPoolPatch
{
	private static void Postfix(RunManager __instance)
	{
		VegetaPatchCode.AddEventsToPool(__instance);
	}
}
