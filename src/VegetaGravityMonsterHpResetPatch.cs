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

[HarmonyPatch]
public static class VegetaGravityMonsterHpResetPatch
{
	// SetMaxAndCurrentHp calls SetMaxHp itself: the bonus goes on once
	private static bool s_skipNextSetMaxHp;

	private static IEnumerable<MethodBase> TargetMethods()
	{
		yield return AccessTools.Method(typeof(CreatureCmd), "SetMaxAndCurrentHp");
		yield return AccessTools.Method(typeof(CreatureCmd), "SetMaxHp");
	}

	private static void Prefix(MethodBase __originalMethod, Creature creature, ref decimal amount)
	{
		try
		{
			if (__originalMethod.Name == "SetMaxHp" && s_skipNextSetMaxHp)
			{
				s_skipNextSetMaxHp = false;
				return;
			}
			if (!VegetaGravityEnemyHp.IsMonster(creature) || amount >= 100000000m) { return; }   // the game's own "endless HP" values stay as they are
			decimal factor = VegetaGravityEnemyHp.Factor(creature.CombatState);
			if (factor == 1m) { return; }
			amount = Math.Floor(amount * factor);
			if (VegetaGravityEnemyHp.IsDecimillipedeSegment(creature)) { amount = SegmentHp(creature, amount); }
			s_skipNextSetMaxHp = __originalMethod.Name == "SetMaxAndCurrentHp";
		}
		catch (Exception ex)
		{
			VegetaLog.Caught(ex, "VegetaGravityMonsterHpResetPatch");
		}
	}

	// the game's rules for a segment's HP, in the raised numbers: even, and not the same as another segment's
	private static decimal SegmentHp(Creature creature, decimal amount)
	{
		if (amount % 2m == 1m) { amount++; }
		List<decimal> others = new List<decimal>();
		foreach (Creature mate in creature.CombatState.GetTeammatesOf(creature))
		{
			if (mate != creature) { others.Add(mate.MaxHp); }
		}
		while (others.Contains(amount)) { amount += 2m; }
		return amount;
	}
}
