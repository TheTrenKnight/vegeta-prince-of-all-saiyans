// VegetaSpiritTraining: the card "Spirit Training" (Rare Skill; 1 Energy; target: Self).
// Text: Draw 2 cards, then choose 1 card in your Hand. They gain Retain.
// Played by VegetaCardMoves.SpiritTraining.

using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace VegetaMod.VegetaCode.Cards.Rare;

public class VegetaSpiritTraining : VegetaCard
{
	public override IEnumerable<CardKeyword> CanonicalKeywords => new CardKeyword[] { CardKeyword.Exhaust };

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[] { new DynamicVar("Draw", 2m), new DynamicVar("RetainPicks", 1m) };

	public VegetaSpiritTraining()
		: base(1, CardType.Skill, CardRarity.Rare, TargetType.Self)
	{
	}

	protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		return VegetaCardMoves.SpiritTraining(this, choiceContext, cardPlay);
	}

	protected override void OnUpgrade()
	{
		DynamicVars["Draw"].UpgradeValueBy(1m);
		DynamicVars["RetainPicks"].UpgradeValueBy(1m);
	}
}
