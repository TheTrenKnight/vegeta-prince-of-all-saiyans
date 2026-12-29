// CellBigBangAttackPower: the power "Big Bang Attack".

using System;
using System.Collections.Generic;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using VegetaMod.VegetaCode.Cards;
using VegetaMod.VegetaCode.Monsters.Cell;
using VegetaMod.VegetaCode.Patches;

namespace VegetaMod.VegetaCode.Powers;

public sealed class CellBigBangAttackPower : VegetaPower
{

	public override PowerType Type => PowerType.Buff;

	public override PowerStackType StackType => PowerStackType.Counter;

	public override int DisplayAmount => VegetaCellBossBrain.BigBangDisplay(this);

	public int TargetIndex => Math.Max(0, base.Amount / 10000 - 1);

	public int Damage => Math.Max(0, base.Amount % 10000 - 1);

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[] { new DynamicVar("Damage", 0m), new DynamicVar("Threshold", 70m), new DynamicVar("Impact", 30m) };

	public void SetProgress(int targetIndex, int damage, int threshold)
	{
		DynamicVars["Impact"].BaseValue = CellBoss.BigBangDamage;
		VegetaPowerCode.DiscProgress(this, targetIndex, damage, threshold);
	}
}
