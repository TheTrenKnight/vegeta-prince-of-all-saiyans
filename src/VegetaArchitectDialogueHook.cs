// VegetaArchitectDialogueHook: game hook, on TheArchitect.LoadDialogue: when the Architect has no lines for Vegeta, borrows the
// Ironclad's (VegetaHookWorks.BorrowArchitectLine).

using HarmonyLib;
using MegaCrit.Sts2.Core.Models.Events;
using VegetaMod.VegetaCode.Cards;

namespace VegetaMod.VegetaCode.Patches;

[HarmonyPatch(typeof(TheArchitect), "LoadDialogue")]
public static class VegetaArchitectDialogueHook
{
	private static void Postfix(TheArchitect __instance)
	{
		VegetaPatchCode.ArchitectDialogue(__instance);
	}
}
