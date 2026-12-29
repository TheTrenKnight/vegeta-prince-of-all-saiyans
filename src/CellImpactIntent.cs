using System;
using System.Collections.Generic;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;

namespace VegetaMod.VegetaCode.Monsters.Cell;

public sealed class CellImpactIntent : SingleAttackIntent
{
	private readonly Func<int> _shown;

	public CellImpactIntent(Func<decimal> damage, Func<int> shown)
		: base(damage)
	{
		_shown = shown;
	}

	public override int GetTotalDamage(IEnumerable<Creature> targets, Creature owner)
	{
		DamageCalc();   // it also keeps the icon's number in step
		return _shown();
	}

	protected override LocString GetIntentDescription(IEnumerable<Creature> targets, Creature owner)
	{
		LocString text = base.GetIntentDescription(targets, owner);
		text.Add("Damage", (decimal)_shown());
		return text;
	}
}
