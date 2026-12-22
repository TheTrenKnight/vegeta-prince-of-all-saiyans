// VegetaInsightUltraEgoPower: the power "Ultra Ego Insight".
// Text: Each stack: losing HP gives 25% more Ego. Ends once Ultra Ego is added to your hand.

using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using VegetaMod.VegetaCode.Cards;
using VegetaMod.VegetaCode.Patches;

namespace VegetaMod.VegetaCode.Powers;

public sealed class VegetaInsightUltraEgoPower : VegetaPower
{

	public override PowerInstanceType InstanceType => PowerInstanceType.None;

	public override PowerType Type => PowerType.Buff;

	public override PowerStackType StackType => PowerStackType.Counter;

	public int TotalBonus => 25 * Math.Max(1, base.Amount);

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[] { new DynamicVar("Bonus", 25m) };

	public override Task AfterApplied(Creature applier, CardModel cardSource)
	{
		RefreshBonusDisplay();
		return base.AfterApplied(applier, cardSource);
	}

	public override Task AfterPowerAmountChanged(PlayerChoiceContext choiceContext, PowerModel power, decimal amount, Creature applier, CardModel cardSource)
	{
		return VegetaSmallCode.InsightChanged(this, choiceContext, power, amount, applier, cardSource);
	}

	private void RefreshBonusDisplay()
	{
		VegetaSmallCode.InsightShow(this);
	}

	public override Task AfterRemoved(Creature oldOwner)
	{
		return Task.CompletedTask;
	}
}
