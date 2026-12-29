// Set when the run starts; the run keeps it from there, also when continued. Co-op runs get the host's level the same way
// (VegetaGravityNewCoopRunPatch / VegetaGravityCoop).
// Each patch is its own class, so one that does not fit a game version only loses itself; every body is guarded.

using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Monsters;
using MegaCrit.Sts2.Core.Runs;
using VegetaMod.VegetaCode.Characters;
using VegetaMod.VegetaCode.Config;
using VegetaMod.VegetaCode.Gravity;
using VegetaMod.VegetaCode.Relics;

namespace VegetaMod.VegetaCode.Patches;

[HarmonyPatch(typeof(RunManager), "SetUpNewSingleplayer")]
public static class VegetaGravityNewRunPatch
{
	private static void Postfix(RunState state)
	{
		VegetaGravitySelect.Silence();   // the select screen's hum ends with the screen
		try
		{
			int rank = VegetaGravity.Clamp((int)VegetaModConfig.GravityRoom);
			if (state == null || rank <= 0 || state.GameMode == GameMode.Daily) { return; }
			foreach (Player player in state.Players)
			{
				if (!(player.Character is VegetaMod.VegetaCode.Characters.Vegeta)) { continue; }
				VegetaSaiyanScouter scouter = VegetaSaiyanScouter.ResolveScouter(player);
				if (scouter == null) { continue; }
				scouter.VegetaGravityRank = rank;
				Godot.GD.Print("[Vegeta] Gravity Room: new run at " + VegetaGravity.Multiplier(rank) + "x gravity (rank " + rank + ").");
			}
		}
		catch (Exception ex)
		{
			VegetaLog.Caught(ex, "VegetaGravityNewRunPatch");
		}
	}
}
