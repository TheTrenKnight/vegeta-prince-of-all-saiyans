// VegetaGravityScouterUpgradePatch: game hook, prefix on RelicCmd.Replace: when the Saiyan Scouter is upgraded (Touch of Orobas),
// the new one takes over the run's gravity level and training.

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

[HarmonyPatch(typeof(RelicCmd), "Replace")]
public static class VegetaGravityScouterUpgradePatch
{
	private static void Prefix(RelicModel original, RelicModel replace)
	{
		try
		{
			VegetaGravityRoom.CarryOver(original, replace);
		}
		catch (Exception ex)
		{
			VegetaLog.Caught(ex, "VegetaGravityScouterUpgradePatch");
		}
	}
}
