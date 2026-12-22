// VegetaArtificialMutation: the card "Artificial Mutation" (Ancient Skill; 0 Energy; target: Self).
// Text: Enter Super Saiyan 4: cards in your hand that cost 2 or more Energy cost 1 less. Add Final Shine Attack to your Hand.
// Upgrade your Blutz Wave Energy cards for the rest of this combat.
// Played by VegetaCardMoves.ArtificialMutation.

using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using VegetaMod.VegetaCode.Cards.Token;
using VegetaMod.VegetaCode.Powers;

namespace VegetaMod.VegetaCode.Cards.Ancient;

public class VegetaArtificialMutation : VegetaCard
{
	public override bool CanBeGeneratedInCombat => false;

	public override bool CanBeGeneratedByModifiers => false;

	public override IEnumerable<CardKeyword> CanonicalKeywords => new CardKeyword[] { CardKeyword.Exhaust };

	protected override bool IsPlayable => VegetaCardMoves.NotAlreadySsj4(this, base.IsPlayable);

	protected override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[] { HoverTipFactory.FromPower<VegetaSuperSaiyan4Power>(), HoverTipFactory.FromCard<VegetaFinalShineAttack>(false) };

	public VegetaArtificialMutation()
		: base(0, CardType.Skill, CardRarity.Ancient, TargetType.Self)
	{
	}

	protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		return VegetaCardMoves.ArtificialMutation(this, choiceContext, cardPlay);
	}
}
