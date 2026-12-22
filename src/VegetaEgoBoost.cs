// VegetaEgoBoost: the card "Ego Boost" (Rare Skill; 3 Energy, 2 Ki; target: Self).
// Text: Gain 4 Ego for each other card in your Hand.
// Upgrade: energy cost -1.
// Played by VegetaCardPlays.EgoBoost.

using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using VegetaMod.VegetaCode.Ego;

namespace VegetaMod.VegetaCode.Cards.Rare;

public class VegetaEgoBoost : VegetaCard
{
	public override IEnumerable<CardKeyword> CanonicalKeywords => VegetaEgoCards.UnleashedKeywords(this);

	public override int CanonicalStarCost => 2;

	protected override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[] { HoverTipFactory.FromKeyword(VegetaEgoKeyword.Ego) };

	public VegetaEgoBoost()
		: base(3, CardType.Skill, CardRarity.Rare, TargetType.Self)
	{
	}

	protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		return VegetaCardPlays.EgoBoost(this, choiceContext, cardPlay);
	}

	protected override void OnUpgrade()
	{
		EnergyCost.UpgradeBy(-1);
	}
}
