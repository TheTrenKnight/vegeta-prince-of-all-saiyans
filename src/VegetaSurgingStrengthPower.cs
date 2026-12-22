// VegetaSurgingStrengthPower: the power "Surging Strength".
// Text: Strength that fades at the end of this turn.

using System.Collections.Generic;
using MegaCrit.Sts2.Core.Entities.Cards;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using VegetaMod.VegetaCode.Cards;
using VegetaMod.VegetaCode.Patches;

namespace VegetaMod.VegetaCode.Powers;

public sealed class VegetaSurgingStrengthPower : VegetaPower
{
	public override string CustomPackedIconPath => ImageHelper.GetImagePath("atlases/power_atlas.sprites/strength_power.tres");

	public override string CustomBigIconPath => ImageHelper.GetImagePath("powers/strength_power.png");

	public override PowerType Type => PowerType.Buff;

	public override PowerStackType StackType => PowerStackType.Counter;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[] { new DynamicVar("Strength", 0m) };

	public override decimal ModifyDamageAdditive(Creature target, decimal amount, ValueProp props, Creature dealer, CardModel cardSource, CardPlay cardPlay)
	{
		return VegetaSmallCode.TempStrengthDamage(this, target, amount, props, dealer, cardSource);
	}

	public override Task AfterApplied(Creature applier, CardModel cardSource)
	{
		return VegetaSmallCode.ShowStrengthAmount(this, applier, cardSource);
	}

	public override Task BeforeApplied(Creature target, decimal amount, Creature applier, CardModel cardSource)
	{
		return VegetaSmallCode.StrengthBefore(this, target, amount, applier, cardSource);
	}

	public override Task AfterPowerAmountChanged(PlayerChoiceContext choiceContext, PowerModel power, decimal amount, Creature applier, CardModel cardSource)
	{
		return VegetaSmallCode.StrengthAmountChanged(this, choiceContext, power, amount, applier, cardSource);
	}

	public override Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
	{
		return VegetaPowerCode.FadesAtMyTurnEnd(this, choiceContext, side, participants);
	}
}
