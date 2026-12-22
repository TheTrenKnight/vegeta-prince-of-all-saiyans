// VegetaMajinPower: the power "Majin".

using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using VegetaMod.VegetaCode.Cards;
using VegetaMod.VegetaCode.Forms;

namespace VegetaMod.VegetaCode.Powers;

public sealed class VegetaMajinPower : VegetaPower
{
	public int _castCount = 1;

	public int _strengthBonus = 2;

	public int _dexterityBonus;

	public override PowerInstanceType InstanceType => PowerInstanceType.Instanced;

	public override PowerType Type => PowerType.Buff;

	public override PowerStackType StackType => PowerStackType.Counter;

	public override int DisplayAmount => _castCount;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[] { new DynamicVar("Strength", 1m), new DynamicVar("Dexterity", 1m) };

	public int CastCount => _castCount;

	public int StrengthBonus => _strengthBonus;

	public int DexterityBonus => _dexterityBonus;

	public override Task BeforeApplied(Creature target, decimal amount, Creature applier, CardModel cardSource)
	{
		return VegetaFormCode.MajinApplied(this, target, amount, applier, cardSource);
	}

	public override Task AfterApplied(Creature applier, CardModel cardSource)
	{
		return VegetaRingsCode.MajinApplied(this, applier, cardSource);
	}

	public override Task AfterRemoved(Creature oldOwner)
	{
		return VegetaFormCode.MajinRemoved(this, oldOwner);
	}

	public override Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
	{
		return VegetaFormCode.MajinTurnEnd(this, choiceContext, side, participants);
	}
}
