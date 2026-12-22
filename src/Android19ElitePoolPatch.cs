// Android19ElitePoolPatch: game hook, on RunManager.GenerateRooms (new runs only; a loaded run keeps its saved elite order): puts
// the Android 19 elite into the Underdocks (Act 1b) elite order, as if he were a fourth Underdocks elite.
// The game fills an act's elite order with 15 fights drawn in shuffled rounds of its elites (3 for Underdocks). Here each round of 3
// gets Android 19 at a seeded spot (never right after another Android 19), and the order is cut back to 15, so every 4 elites hold
// one of him.
// Rules: only in runs with Vegeta; in singleplayer "This mod's elites" (ticked by default) turns him off when unticked, and "This
// mod's elites in runs without Vegeta" allows him with any character; multiplayer always uses the default.

using System;
using System.Collections.Generic;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Acts;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using VegetaMod.VegetaCode.Cards;
using VegetaMod.VegetaCode.Config;
using VegetaMod.VegetaCode.Encounters;

namespace VegetaMod.VegetaCode.Patches;

[HarmonyPatch(typeof(RunManager), "GenerateRooms")]
public static class Android19ElitePoolPatch
{
	private const int Order = 15;

	private static void Postfix(RunManager __instance)
	{
		try
		{
			RunState run = VegetaRunAndUiHooks.CurrentRun(__instance);
			if (run == null || !Allowed(__instance, run.Players))
			{
				return;
			}
			EncounterModel a19 = ModelDb.Encounter<Android19Elite>();
			foreach (ActModel act in run.Acts)
			{
				if (!(act is Underdocks))
				{
					continue;
				}
				RoomSet rooms = VegetaGameInternals.Get<RoomSet>(VegetaGameInternals.ActRooms, act);
				if (rooms == null || rooms.eliteEncounters.Count == 0 || Has(rooms.eliteEncounters, a19))
				{
					continue;
				}
				Insert(rooms.eliteEncounters, a19, new Random(unchecked((int)run.Rng.Seed) ^ 0x1919));
				Godot.GD.Print("[Vegeta] " + "Android 19 added to the Underdocks elite order: " + Describe(rooms.eliteEncounters, a19));
			}
		}
		catch (Exception ex)
		{
			VegetaMod.VegetaCode.Characters.VegetaLog.Caught(ex, "Android19ElitePoolPatch");
		}
	}

	private static bool Allowed(RunManager manager, IEnumerable<Player> players)
	{
		bool vegeta = false;
		foreach (Player p in players)
		{
			if (p.Character is VegetaMod.VegetaCode.Characters.Vegeta) { vegeta = true; }
		}
		if (!manager.IsSingleplayerOrFakeMultiplayer)
		{
			return vegeta;
		}
		if (!VegetaModConfig.ModElites)
		{
			return false;
		}
		return vegeta || VegetaModConfig.ModElitesForAllCharacters;
	}

	private static bool Has(List<EncounterModel> list, EncounterModel e)
	{
		foreach (EncounterModel x in list)
		{
			if (x.Id == e.Id) { return true; }
		}
		return false;
	}

	// rounds of 3 -> rounds of 4 with Android 19 at a seeded spot in each, cut back to 15
	private static void Insert(List<EncounterModel> order, EncounterModel a19, Random rng)
	{
		List<EncounterModel> result = new List<EncounterModel>();
		for (int start = 0; start < order.Count && result.Count < Order; start += 3)
		{
			List<EncounterModel> round = order.GetRange(start, Math.Min(3, order.Count - start));
			bool lastWasHim = result.Count > 0 && result[result.Count - 1].Id == a19.Id;
			int spot = rng.Next(lastWasHim ? 1 : 0, round.Count + 1);
			round.Insert(spot, a19);
			result.AddRange(round);
		}
		if (result.Count > Order) { result.RemoveRange(Order, result.Count - Order); }
		order.Clear();
		order.AddRange(result);
	}

	private static string Describe(List<EncounterModel> order, EncounterModel a19)
	{
		List<string> spots = new List<string>();
		for (int i = 0; i < order.Count; i++)
		{
			if (order[i].Id == a19.Id) { spots.Add((i + 1).ToString()); }
		}
		return "elite fights " + string.Join(", ", spots) + " of " + order.Count;
	}
}
