// VegetaPowerOfEgoPower: the power "Power of Ego".
// Text: Whenever you play an Ego card, gain temporary Strength and Plating.

using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using VegetaMod.VegetaCode.Cards;
using VegetaMod.VegetaCode.Ego;
using VegetaMod.VegetaCode.Patches;
using System.Reflection;
using MegaCrit.Sts2.Core.Models.Powers;
using VegetaMod.VegetaCode.Cards.Rare;
using VegetaMod.VegetaCode.Helpers;

namespace VegetaMod.VegetaCode.Powers;

public sealed class VegetaPowerOfEgoPower : VegetaPower
{

	public override PowerInstanceType InstanceType => PowerInstanceType.None;

	public override PowerType Type => PowerType.Buff;

	public override PowerStackType StackType => PowerStackType.Counter;

	public override int DisplayAmount => StackCount;

	private int StackCount => Math.Max(1, base.Amount);

	private decimal StrengthGain => VegetaSmallCode.BlutzStrength(this);

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[] { new DynamicVar("StrengthGain", 1m), new DynamicVar("PlatingGain", 2m) };

	protected override string SmartDescriptionLocKey => "VEGETAMOD-VEGETA_POWER_OF_EGO_POWER.smartDescription";

	public override Task AfterApplied(Creature applier, CardModel cardSource)
	{
		RefreshDisplay();
		return base.AfterApplied(applier, cardSource);
	}

	public override Task AfterPowerAmountChanged(PlayerChoiceContext choiceContext, PowerModel power, decimal amount, Creature applier, CardModel cardSource)
	{
		return VegetaSmallCode.BlutzChanged(this, choiceContext, power, amount, applier, cardSource);
	}

	private void RefreshDisplay()
	{
		VegetaSmallCode.BlutzShow(this);
	}

	public override Task AfterRemoved(Creature oldOwner)
	{
		return VegetaPowerCode.BlutzPowerGone(this, oldOwner);
	}

	public override Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		return VegetaPowerCode.BlutzPowerCard(this, choiceContext, cardPlay);
	}
}
