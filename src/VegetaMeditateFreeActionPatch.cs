// Meditate first is easy: the Scouter tells the game the rest site is not over (VegetaGravityRoom.CampDone), and the game takes only
// Meditate away. The other order needs this patch: after Rest or Smith with Meditate still waiting, the Scouter also says "not
// over", but then the game leaves EVERY remaining action open, not just Meditate. So once the game has finished handling the chosen
// action, the remaining normal actions are taken off that player's list and only Meditate is left; the rest site screen builds its
// buttons from that list afterwards. This runs the same way on every player's game (the list is per player and is indexed over the
// network).
// Nothing happens below 400x (no Meditate), when Meditate is used or has no card to remove, or when something else is keeping the
// rest site open (another relic or mod that gives more rest site actions). (1000x gave every action until later the same day; it now
// works like the other levels.) The game method is private and found by name; if a game version does not have it in this shape the
// patch is skipped, and Meditate then stays a free action only when taken first.

using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Threading.Tasks;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.RestSite;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using VegetaMod.VegetaCode.Characters;
using VegetaMod.VegetaCode.Gravity;

namespace VegetaMod.VegetaCode.Patches;

[HarmonyPatch]
public static class VegetaMeditateFreeActionPatch
{
	private static MethodInfo s_target;

	private static bool Prepare()
	{
		if (s_target == null)
		{
			MethodInfo found = AccessTools.Method(typeof(RestSiteSynchronizer), "ChooseOption", new[] { typeof(Player), typeof(int) });
			if (found != null && found.ReturnType == typeof(Task<bool>)) { s_target = found; }
		}
		return s_target != null;
	}

	private static MethodBase TargetMethod()
	{
		return s_target;
	}

	private static void Postfix(RestSiteSynchronizer __instance, Player __0, ref Task<bool> __result)
	{
		if (__result == null || __instance == null || __0 == null) { return; }
		__result = Then(__result, __instance, __0);
	}

	// the game's own handling first, then ours; whoever waits for the choice waits for both.
	private static async Task<bool> Then(Task<bool> chosen, RestSiteSynchronizer sync, Player player)
	{
		bool used = await chosen;
		try
		{
			if (used) { LeaveOnlyMeditate(sync, player); }
		}
		catch (Exception ex)
		{
			VegetaLog.Caught(ex, "VegetaMeditateFreeActionPatch");
		}
		return used;
	}

	private static bool s_warned;

	private static void Missing(string what)
	{
		if (s_warned) { return; }
		s_warned = true;
		Godot.GD.PrintErr("[Vegeta] Meditate free-action patch: " + what + " not found in this game version; Meditate after Rest or Smith is not kept open.");
	}

	private static void LeaveOnlyMeditate(RestSiteSynchronizer sync, Player player)
	{
		if (!VegetaGravityRoom.OnlyMeditateLeft(player)) { return; }
		FieldInfo playersField = AccessTools.Field(typeof(RestSiteSynchronizer), "_playerCollection");
		FieldInfo sitesField = AccessTools.Field(typeof(RestSiteSynchronizer), "_restSites");
		if (playersField == null || sitesField == null) { Missing("RestSiteSynchronizer._playerCollection / _restSites"); return; }
		object players = playersField.GetValue(sync);
		IList sites = sitesField.GetValue(sync) as IList;
		MethodInfo slotOf = playersField.FieldType.GetMethod("GetPlayerSlotIndex", new[] { typeof(Player) });
		if (slotOf == null) { Missing("GetPlayerSlotIndex"); return; }
		if (players == null || sites == null) { return; }
		int slot = (int)slotOf.Invoke(players, new object[] { player });
		if (slot < 0 || slot >= sites.Count || sites[slot] == null) { return; }
		FieldInfo optionsField = AccessTools.Field(sites[slot].GetType(), "options");
		if (optionsField == null) { Missing("the rest site's options list"); return; }
		List<RestSiteOption> options = optionsField.GetValue(sites[slot]) as List<RestSiteOption>;
		if (options == null || !options.Exists(o => o is VegetaMeditateRestSiteOption)) { return; }
		int gone = options.RemoveAll(o => !(o is VegetaMeditateRestSiteOption));
		if (gone > 0) { Godot.GD.Print("[Vegeta] Gravity Room: Meditate is still on offer at this rest site; " + gone + " other action(s) closed."); }
	}
}
