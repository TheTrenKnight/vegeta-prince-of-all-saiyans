// VegetaCounterBlast: the card "Counter Blast" (Rare Skill; 2 Energy, 1 Ki; target: AnyEnemy).
// Text: Stun an enemy.
// Upgrade: energy cost -1.
// Played by VegetaCardMoves.CounterBlast.

using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;

namespace VegetaMod.VegetaCode.Cards.Rare;

public class VegetaCounterBlast : VegetaCard
{
	public override int CanonicalStarCost => 1;

	public override IEnumerable<CardKeyword> CanonicalKeywords => new CardKeyword[] { CardKeyword.Exhaust };

	protected override IEnumerable<DynamicVar> CanonicalVars => Array.Empty<DynamicVar>();

	protected override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[] { StunIntent.GetStaticHoverTip() };

	public VegetaCounterBlast()
		: base(2, CardType.Skill, CardRarity.Rare, TargetType.AnyEnemy)
	{
	}

	protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		return VegetaCardMoves.CounterBlast(this, choiceContext, cardPlay);
	}

	protected override void OnUpgrade()
	{
		EnergyCost.UpgradeBy(-1);
	}
}
