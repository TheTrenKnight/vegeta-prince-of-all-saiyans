// VegetaGreatApeForm: the card "Great Ape Form" (Token Skill; 1 Energy; target: Self).
// Text: Enter Great Ape for the rest of combat: gain 2 Strength while in it, and 2 Block now and at the start of each turn. A single
// hit that deals 15 or more unblocked damage ends it. Mutually exclusive with other forms.
// Played by VegetaGreatApeFormPlay.GreatApeFormPlay.

using System.Collections.Generic;
using VegetaMod.VegetaCode.Compatibility;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;

namespace VegetaMod.VegetaCode.Cards.Token;

public class VegetaGreatApeForm : VegetaCard, IVegetaResultPile
{
	public override IEnumerable<CardKeyword> CanonicalKeywords => new CardKeyword[] { CardKeyword.Exhaust };

	public override bool CanBeGeneratedInCombat => false;

	public override bool CanBeGeneratedByModifiers => false;

	public VegetaGreatApeForm()
		: base(1, CardType.Skill, CardRarity.Token, TargetType.Self)
	{
	}

	protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		return VegetaGreatApeFormPlay.GreatApeFormPlay(this, choiceContext, cardPlay);
	}

	public PileType VegetaResultPile => PileType.Exhaust;   // the pile after a play
}
