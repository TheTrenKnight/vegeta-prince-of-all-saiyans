// VegetaUltraEgo: the card "Ultra Ego" (Ancient Skill; 0 Energy; target: Self).
// Text: Enter Ultra Ego. Add HAKAI! to your Hand.
// Played by VegetaFormPlays.UltraEgo.

using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;

namespace VegetaMod.VegetaCode.Cards.Ancient;

public class VegetaUltraEgo : VegetaCard
{
	public override bool CanBeGeneratedByModifiers => false;

	public override bool CanBeGeneratedInCombat => false;

	public override IEnumerable<CardKeyword> CanonicalKeywords => new CardKeyword[2]
	{
		CardKeyword.Retain,
		CardKeyword.Exhaust
	};

	public VegetaUltraEgo()
		: base(0, CardType.Skill, CardRarity.Ancient, TargetType.Self)
	{
	}

	protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		return VegetaFormPlays.UltraEgo(this, choiceContext, cardPlay);
	}
}
