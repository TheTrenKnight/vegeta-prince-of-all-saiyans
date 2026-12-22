// VegetaKiExhaustion: the card "Ki Exhaustion" (Token Status; 1 Energy; target: Self).
// Text: Your Ki is burned out. This card does nothing.

using System.Collections.Generic;
using VegetaMod.VegetaCode.Compatibility;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;

namespace VegetaMod.VegetaCode.Cards.Token;

public class VegetaKiExhaustion : VegetaCard, IVegetaResultPile
{
	public override IEnumerable<CardKeyword> CanonicalKeywords => new CardKeyword[] { CardKeyword.Exhaust };

	public override bool CanBeGeneratedInCombat => false;

	public override bool CanBeGeneratedByModifiers => false;

	public VegetaKiExhaustion()
		: base(1, CardType.Status, CardRarity.Token, TargetType.Self)
	{
	}

	protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		return Task.CompletedTask;
	}

	public PileType VegetaResultPile => PileType.Exhaust;   // the pile after a play
}
