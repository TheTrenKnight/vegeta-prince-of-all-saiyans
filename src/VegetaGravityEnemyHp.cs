// VegetaGravityEnemyHp: the gravity room's enemy Max HP bonus for a fight, as a factor, and what counts as a monster.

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

public static class VegetaGravityEnemyHp
{
	/// <summary>The run's Max HP bonus for this fight's monsters, as a factor (1 = none).</summary>
	public static decimal Factor(ICombatState combat)
	{
		if (combat == null) { return 1m; }
		int rank = VegetaGravity.RankIn(combat.RunState);
		if (rank <= 0) { return 1m; }
		return 1m + VegetaGravity.EnemyHpPercentIn(rank, combat.Encounter) / 100m;
	}

	public static bool IsMonster(Creature creature)
	{
		return creature != null && creature.Side == CombatSide.Enemy && creature.Monster != null;
	}

	// <summary>A Decimillipede segment: when it joins the fight it reads its own Max HP, makes it even and different from the other
	// segments', and sets it again with CreatureCmd.SetMaxAndCurrentHp.
	public static bool IsDecimillipedeSegment(Creature creature)
	{
		return creature != null && creature.Monster != null && creature.Monster.GetType().Name.StartsWith("DecimillipedeSegment", StringComparison.Ordinal);
	}
}
