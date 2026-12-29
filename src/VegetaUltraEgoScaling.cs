// VegetaUltraEgoScaling: Ultra Ego / Destroyer stats follow your missing HP: kept in step when applied, when HP changes, at turn
// start and when removed (VegetaUltraEgoStats).

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models;
using VegetaMod.VegetaCode.Cards;
using VegetaMod.VegetaCode.Forms;

namespace VegetaMod.VegetaCode.Powers;

public static class VegetaUltraEgoScaling
{
	public static Task Sync(PowerModel form, Creature creature, CardModel cardSource)
	{
		return VegetaUltraEgoStats.Sync(form, creature, cardSource);
	}

	public static async Task UltraEgoBeforeApplied(PowerModel form, Creature target, CardModel cardSource)
	{
		await VegetaUltraEgoTriggerHelper.RemoveSaiyanTransformsForUltraEgo(target);
		await Sync(form, target, cardSource);
	}

	public static Task DestroyerBeforeApplied(PowerModel form, Creature target, CardModel cardSource)
	{
		return Sync(form, target, cardSource);
	}

	public static Task OnHpChanged(PowerModel form, Creature creature)
	{
		if (creature == null || form.Owner == null || creature != form.Owner)
		{
			return Task.FromResult(0);
		}
		if (creature.CurrentHp <= 0)
		{
			return Task.FromResult(0);
		}
		return Sync(form, creature, null);
	}

	public static Task OnSideTurnStart(PowerModel form, IReadOnlyList<Creature> participants)
	{
		Creature owner = form.Owner;
		if (owner == null || participants == null)
		{
			return Task.FromResult(0);
		}
		for (int i = 0; i < participants.Count; i++)
		{
			if (participants[i] == owner)
			{
				return Sync(form, owner, null);
			}
		}
		return Task.FromResult(0);
	}

	public static Task OnRemoved(PowerModel form, Creature oldOwner)
	{
		return VegetaUltraEgoStats.OnRemoved(form, oldOwner);
	}
}
