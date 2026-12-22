// VegetaEventCommandHook: game hook, prefix on the dev console "event" command: lets it open Vegeta's events by their ids (testing).

using HarmonyLib;
using MegaCrit.Sts2.Core.DevConsole;
using MegaCrit.Sts2.Core.DevConsole.ConsoleCommands;
using MegaCrit.Sts2.Core.Entities.Players;
using VegetaMod.VegetaCode.Cards;

namespace VegetaMod.VegetaCode.Patches;

[HarmonyPatch(typeof(EventConsoleCmd), "Process")]
public static class VegetaEventCommandHook
{
	[HarmonyPrefix]
	public static bool Prefix(Player issuingPlayer, string[] args, ref CmdResult __result)
	{
		return VegetaPatchCode.EventCommand(issuingPlayer, args, ref __result);
	}
}
