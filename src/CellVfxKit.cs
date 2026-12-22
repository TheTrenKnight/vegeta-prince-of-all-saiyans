// CellVfxKit: Cell's small effects (lightning bolts, transformation flash, summon swirl, dark aura, beam charge), handed to
// VegetaCellSparks.

using System.Collections.Generic;
using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using VegetaMod.VegetaCode.Cards;

namespace VegetaMod.VegetaCode.Monsters.Cell;

public static class CellVfxKit
{

	public static void PlayBolts(Creature source, IEnumerable<Creature> targets, Color color, int hits, float size, float arcHeight)
	{
		VegetaCellSparks.PlayBolts(source, targets, color, hits, size, arcHeight);
	}

	public static void PlayTransformFlash(Creature creature, Color color)
	{
		VegetaCellSparks.PlayTransformFlash(creature, color);
	}

	public static void PlaySummonSwirl(Creature creature, Color color)
	{
		VegetaCellSparks.PlaySummonSwirl(creature, color);
	}

	public static void EnsureDarkAura(Creature creature, bool on, Color color)
	{
		VegetaCellSparks.EnsureDarkAura(creature, on, color);
	}

}
