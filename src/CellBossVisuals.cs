// CellBossVisuals: Cell's look on screen by phase: model swap, breathing, cast motion, summon effect, transformation flash and
// beams. The work is in VegetaCellStage.

using System.Collections.Generic;
using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using VegetaMod.VegetaCode.Cards;

namespace VegetaMod.VegetaCode.Monsters.Cell;

public static class CellBossVisuals
{

	public static void SetPhase(Creature creature, int phase, bool animate = true)
	{
		VegetaCellStage.ShowPhase(creature, phase, animate);
	}

	public static void EnsureBreathing(Creature creature, float amplitude = 3f)
	{
		VegetaCellStage.Breathe(creature, amplitude);
	}

	public static void PlayCastMotion(Creature creature, Color color)
	{
		VegetaCellStage.Charge(creature, color);
	}

	public static void PlaySummonEffect(Creature creature)
	{
		VegetaCellStage.Arrive(creature);
	}

	public static void PlayTransformationFlash(Creature creature, int phase)
	{
		VegetaCellStage.Transform(creature, phase);
	}

	public static void PlayHeavyWindup(Creature creature, bool strongest = false)
	{
		VegetaCellStage.Windup(creature, strongest);
	}

	public static void PlayHitStop(bool strongest = false)
	{
		VegetaCellStage.HitStop(strongest);
	}

	public static void SyncBigBangTarget(CellBoss boss)
	{
		VegetaCellStage.MarkBigBangTarget(boss);
	}

	public static void ClearBigBangTarget()
	{
		VegetaCellStage.UnmarkAll();
	}
}
