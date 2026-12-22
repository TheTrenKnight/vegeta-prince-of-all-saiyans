// VegetaBeerusWisdom: the card "Beerus's Wisdom" (Uncommon Skill; 1 Energy; target: Self).
// Text: Until your next turn, whenever you lose HP: gain 2x as much Ego. Next turn start: gain 1 Saiyan Pride and draw 1 card.
// Upgrade: EgoMultiplier +1.
// Played by VegetaEgoMultiplier.Play.

using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using VegetaMod.VegetaCode.Ego;
using VegetaMod.VegetaCode.Powers;

namespace VegetaMod.VegetaCode.Cards.Uncommon;

public class VegetaBeerusWisdom : VegetaCard
{
	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[] { new DynamicVar("EgoMultiplier", 2m) };

	protected override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[] { HoverTipFactory.FromPower<VegetaBeerusWisdomPower>(), HoverTipFactory.FromPower<VegetaSaiyanPridePower>() };

	public VegetaBeerusWisdom()
		: base(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
	{
	}

	protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		return VegetaEgoMultiplier.Play(this, choiceContext, cardPlay);
	}

	protected override void OnUpgrade()
	{
		DynamicVars["EgoMultiplier"].UpgradeValueBy(1m);
	}
}
