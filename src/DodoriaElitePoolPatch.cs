// DodoriaElitePoolPatch: game hook, on RunManager.GenerateRooms (new runs only; a loaded run keeps its saved elite order): puts the Dodoria elite into the Overgrowth
// (Act 1a) elite order, as if he were a fourth Overgrowth elite. The same way and the same rules as Dodoria in the Overgrowth (DodoriaElitePoolPatch): each round of
// 3 gets him at a seeded spot, never right after another Dodoria, and the order is cut back to 15.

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
public static class DodoriaElitePoolPatch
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
			EncounterModel him = ModelDb.Encounter<DodoriaElite>();
			foreach (ActModel act in run.Acts)
			{
				if (!(act is Overgrowth))
				{
					continue;
				}
				RoomSet rooms = VegetaGameInternals.Get<RoomSet>(VegetaGameInternals.ActRooms, act);
				if (rooms == null || rooms.eliteEncounters.Count == 0 || Has(rooms.eliteEncounters, him))
				{
					continue;
				}
				Insert(rooms.eliteEncounters, him, new Random(unchecked((int)run.Rng.Seed) ^ 0xD0D0));
				Godot.GD.Print("[Vegeta] " + "Dodoria added to the Overgrowth elite order: " + Describe(rooms.eliteEncounters, him));
			}
		}
		catch (Exception ex)
		{
			VegetaMod.VegetaCode.Characters.VegetaLog.Caught(ex, "DodoriaElitePoolPatch");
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

	// rounds of 3 -> rounds of 4 with Dodoria at a seeded spot in each, cut back to 15
	private static void Insert(List<EncounterModel> order, EncounterModel him, Random rng)
	{
		List<EncounterModel> result = new List<EncounterModel>();
		for (int start = 0; start < order.Count && result.Count < Order; start += 3)
		{
			List<EncounterModel> round = order.GetRange(start, Math.Min(3, order.Count - start));
			bool lastWasHim = result.Count > 0 && result[result.Count - 1].Id == him.Id;
			int spot = rng.Next(lastWasHim ? 1 : 0, round.Count + 1);
			round.Insert(spot, him);
			result.AddRange(round);
		}
		if (result.Count > Order) { result.RemoveRange(Order, result.Count - Order); }
		order.Clear();
		order.AddRange(result);
	}

	private static string Describe(List<EncounterModel> order, EncounterModel him)
	{
		List<string> spots = new List<string>();
		for (int i = 0; i < order.Count; i++)
		{
			if (order[i].Id == him.Id) { spots.Add((i + 1).ToString()); }
		}
		return "elite fights " + string.Join(", ", spots) + " of " + order.Count;
	}
}
