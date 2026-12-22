// VegetaBabidisInfluence: the card "Babidi's Influence" (Token Status; 1 Energy; target: Self).
// Text: Does nothing.
// Upgrade: energy cost -1.

using System.Collections.Generic;
using VegetaMod.VegetaCode.Compatibility;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;

namespace VegetaMod.VegetaCode.Cards.Token;

public class VegetaBabidisInfluence : VegetaCard, IVegetaResultPile
{
	public override IEnumerable<CardKeyword> CanonicalKeywords => new CardKeyword[] { CardKeyword.Exhaust };

	public override bool CanBeGeneratedInCombat => false;

	public override bool CanBeGeneratedByModifiers => false;

	public VegetaBabidisInfluence()
		: base(1, CardType.Status, CardRarity.Token, TargetType.Self)
	{
	}

	protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		return Task.CompletedTask;
	}

	public PileType VegetaResultPile => PileType.Exhaust;   // the pile after a play

	protected override void OnUpgrade()
	{
		base.EnergyCost.UpgradeBy(-1);
	}
}
