// VegetaEndTransformation: the card "End Transformation" (Token Skill; 0 Energy; target: Self).
// Text: Step down one Super Saiyan stage (3 to 2 to 1). At stage 1, or in any other transformation, end the transformation instead.
// Return this card to your Hand.
// Played by VegetaTransformRules.EndTransformationPlay.

using System.Collections.Generic;
using VegetaMod.VegetaCode.Compatibility;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using VegetaMod.VegetaCode.Forms;

namespace VegetaMod.VegetaCode.Cards.Token;

public class VegetaEndTransformation : VegetaCard, IVegetaResultPile
{
	public override IEnumerable<CardKeyword> CanonicalKeywords => new CardKeyword[] { CardKeyword.Retain };

	public override bool CanBeGeneratedInCombat => false;

	public override bool CanBeGeneratedByModifiers => false;

	protected override bool IsPlayable => VegetaCardRules.EndTransformReady(this, base.IsPlayable);

	public VegetaEndTransformation()
		: base(0, CardType.Skill, CardRarity.Token, TargetType.Self)
	{
	}

	protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		return VegetaTransformRules.EndTransformationPlay(this, choiceContext, cardPlay);
	}

	public PileType VegetaResultPile => PileType.Hand;   // the pile after a play
}
