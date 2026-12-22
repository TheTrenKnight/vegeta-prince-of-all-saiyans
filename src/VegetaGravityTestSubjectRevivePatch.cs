// VegetaGravityTestSubjectRevivePatch: game hook, prefix on CreatureCmd.Heal: the Test Subject's revive heal is raised by the run's
// gravity bonus, to match its raised Max HP.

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

[HarmonyPatch(typeof(CreatureCmd), "Heal")]
public static class VegetaGravityTestSubjectRevivePatch
{
	private static void Prefix(Creature creature, ref decimal amount)
	{
		try
		{
			if (creature == null || !(creature.Monster is TestSubject)) { return; }
			decimal factor = VegetaGravityEnemyHp.Factor(creature.CombatState);
			if (factor != 1m) { amount = Math.Floor(amount * factor); }
		}
		catch (Exception ex)
		{
			VegetaLog.Caught(ex, "VegetaGravityTestSubjectRevivePatch");
		}
	}
}
