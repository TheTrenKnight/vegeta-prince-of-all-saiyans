// VegetaNotEnoughKiHook: game hook on UnplayableReasonExtensions.GetPlayerDialogueLine, the line a hero says when a card can't be
// played.
// Only the local player's own card play asks for this line, so the local player is the one who says it.

using System;
using System.Reflection;
using HarmonyLib;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Runs;
using VegetaMod.VegetaCode.Cards;
using VegetaMod.VegetaCode.Characters;

namespace VegetaMod.VegetaCode.Patches;

[HarmonyPatch]
public static class VegetaNotEnoughKiHook
{
	private const string Table = "combat_messages";

	private const string OurLine = "VEGETAMOD_NOT_ENOUGH_KI";

	private static MethodBase TargetMethod()
	{
		return AccessTools.Method(AccessTools.TypeByName("MegaCrit.Sts2.Core.Entities.Cards.UnplayableReasonExtensions"), "GetPlayerDialogueLine");
	}

	private static void Postfix(ref LocString __result)
	{
		try
		{
			if (__result == null || __result.LocEntryKey != "NOT_ENOUGH_STARS") { return; }
			RunState run = VegetaRunAndUiHooks.CurrentRun();
			if (run == null || !VegetaPatchCode.IsVegeta(LocalContext.GetMe(run.Players))) { return; }
			if (LocString.Exists(Table, OurLine)) { __result = new LocString(Table, OurLine); }
		}
		catch (Exception ex)
		{
			VegetaLog.Caught(ex, "VegetaNotEnoughKiHook");
		}
	}
}
