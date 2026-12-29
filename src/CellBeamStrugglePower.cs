// CellBeamStrugglePower: the power "Beam Struggle".
// Text: Cell is charging a Solar Kamehameha. Next turn it hits every player for 66 (blockable) and adds 2 Ki Exhaustion to each
// discard pile.
// Play 4 Attacks per player this turn to push it back into him: 40 damage and he's stunned.

using System;
using System.Collections.Generic;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using VegetaMod.VegetaCode.Cards;
using VegetaMod.VegetaCode.Monsters.Cell;
using VegetaMod.VegetaCode.Patches;

namespace VegetaMod.VegetaCode.Powers;

public sealed class CellBeamStrugglePower : VegetaPower
{

	public override PowerType Type => PowerType.Buff;

	public override PowerStackType StackType => PowerStackType.Counter;

	public override int DisplayAmount => VegetaCellBossBrain.SolarDisplay(this);

	public int Turns => Math.Max(0, base.Amount / 10000);

	public int Damage => Math.Max(0, base.Amount % 10000 - 1);

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[] { new DynamicVar("Turns", 3m), new DynamicVar("Damage", 0m), new DynamicVar("Hit", 70m), new DynamicVar("Threshold", 180m) };

	protected override string SmartDescriptionLocKey
	{
		get
		{
			if (IsMutable && Owner != null) { DynamicVars["Hit"].BaseValue = VegetaCellBossBrain.ShownSolarDamage(Owner); }
			return base.SmartDescriptionLocKey;
		}
	}

	public void SetProgress(int turns, int damage, int threshold)
	{
		VegetaPowerCode.SolarKamehamehaProgress(this, turns, damage, threshold);
	}
}
