// VegetaComradeInBattlePower: the power "Comrade in Battle".
// Text: This turn, teammates' Attacks give you Ki, and every 3 Ki you spend gives all teammates Block and you Saiyan Pride.

using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using VegetaMod.VegetaCode.Cards;
using VegetaMod.VegetaCode.Patches;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace VegetaMod.VegetaCode.Powers;

public sealed class VegetaComradeInBattlePower : VegetaPower
{

	public override PowerType Type => PowerType.Buff;

	public override PowerStackType StackType => PowerStackType.Counter;

	protected override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[] { HoverTipFactory.Static(StaticHoverTip.Block, new DynamicVar[0]) };

	public override Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		return VegetaPowerCode.TeammateAttack(this, choiceContext, cardPlay);
	}

	public override Task AfterStarsSpent(int amount, Player spender)
	{
		return VegetaCardsWoundedPrideArmorUppercut.FightTogetherStarsSpent(this, amount, spender);
	}

	public override Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
	{
		return VegetaPowerCode.GoneIfITookATurn(this, choiceContext, side, participants);
	}
}
