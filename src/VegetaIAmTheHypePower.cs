// Text: Your next Attack deals extra damage.

using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using VegetaMod.VegetaCode.Cards;
using VegetaMod.VegetaCode.Patches;

namespace VegetaMod.VegetaCode.Powers;

public sealed class VegetaIAmTheHypePower : VegetaPower
{
	public decimal _damageBonus = 4m;

	public CardModel _nextAttackCard;

	public bool _temporaryStrengthApplied;

	public override PowerInstanceType InstanceType => PowerInstanceType.Instanced;

	public override PowerType Type => PowerType.Buff;

	public override PowerStackType StackType => PowerStackType.Single;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[] { new DynamicVar("DamageBonus", 4m) };

	protected override string SmartDescriptionLocKey => "VEGETAMOD-VEGETA_I_AM_THE_HYPE_POWER.smartDescription";

	public void Configure(decimal damageBonus)
	{
		VegetaSmallCode.MutationSet(this, damageBonus);
	}

	public override decimal ModifyDamageAdditive(Creature target, decimal amount, ValueProp props, Creature dealer, CardModel cardSource, CardPlay cardPlay)
	{
		if (cardPlay != null || _nextAttackCard != null || _temporaryStrengthApplied || dealer == null || dealer != Owner) { return 0m; }
		if (!ValuePropExtensions.IsPoweredAttack(props) || cardSource == null || cardSource.Type != CardType.Attack) { return 0m; }
		if (cardSource.Owner == null || cardSource.Owner.Creature != dealer || cardSource.Pile == null || cardSource.Pile.Type != PileType.Hand) { return 0m; }
		return _damageBonus;
	}

	public override Task BeforeCardPlayed(CardPlay cardPlay)
	{
		return VegetaPowerCode.MutationBefore(this, cardPlay);
	}

	public override Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		return VegetaPowerCode.MutationAfter(this, choiceContext, cardPlay);
	}

	public override Task AfterRemoved(Creature oldOwner)
	{
		return VegetaPowerCode.MutationRemoved(this, oldOwner);
	}
}
