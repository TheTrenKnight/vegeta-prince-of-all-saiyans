// VegetaGravityMonsterHpPatch: game hook, postfix on CombatState.CreateCreature: every monster made for a fight gets the run's
// gravity Max HP bonus.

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

[HarmonyPatch(typeof(CombatState), "CreateCreature")]
public static class VegetaGravityMonsterHpPatch
{
	private static void Postfix(CombatState __instance, Creature __result)
	{
		try
		{
			if (!VegetaGravityEnemyHp.IsMonster(__result)) { return; }
			// a Decimillipede segment takes the bonus in its own HP set-up instead
			if (VegetaGravityEnemyHp.IsDecimillipedeSegment(__result)) { return; }
			decimal factor = VegetaGravityEnemyHp.Factor(__instance);
			if (factor == 1m) { return; }
			__result.SetMaxHpInternal(Math.Floor(__result.MaxHp * factor));
			__result.SetCurrentHpInternal(__result.MaxHp);
		}
		catch (Exception ex)
		{
			VegetaLog.Caught(ex, "VegetaGravityMonsterHpPatch");
		}
	}
}
