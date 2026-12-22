// VegetaBlutzWaveEnergyPower: the power "Blutz Wave Energy".
// Text: Each Blutz Wave Energy card adds 1. At 5 it's spent and Artificial Mutation returns to your hand (or is added). Doesn't
// build in Super Saiyan 4 or while Artificial Mutation is waiting.

using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using VegetaMod.VegetaCode.Cards;
using VegetaMod.VegetaCode.Patches;

namespace VegetaMod.VegetaCode.Powers;

public sealed class VegetaBlutzWaveEnergyPower : VegetaPower
{

	public override PowerInstanceType InstanceType => PowerInstanceType.None;

	public override PowerType Type => PowerType.Buff;

	public override PowerStackType StackType => PowerStackType.Counter;

	public override string CustomPackedIconPath => VegetaSmallCode.BlutzWavePacked(this);

	public override string CustomBigIconPath => VegetaSmallCode.BlutzWaveBig(this);

	public int Progress => Math.Clamp(base.Amount, 0, VegetaMod.VegetaCode.Forms.VegetaFormMeters.BlutzNeeded);

	public override int DisplayAmount => Progress;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[] { new DynamicVar("Progress", 0m) };

	public override Task AfterApplied(Creature applier, CardModel cardSource)
	{
		return VegetaSmallCode.BlutzWaveApplied(this, applier, cardSource);
	}

	public override Task AfterRemoved(Creature oldOwner)
	{
		return Task.CompletedTask;
	}
}
