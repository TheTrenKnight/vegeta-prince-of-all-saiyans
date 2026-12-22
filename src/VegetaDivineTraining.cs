// VegetaDivineTraining: the card "Divine Training" (Uncommon Skill; 1 Energy, 2 Ki; target: Self).
// Text: Draw 2 cards. Discard 1 of the 2 drawn cards. Gain 1 Saiyan Pride for each Skill card drawn this way.
// Upgrade: energy cost -1, Draw +1.
// Played by VegetaCardsWoundedPrideArmorUppercut.DivineTrainingPlay.

using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using VegetaMod.VegetaCode.Powers;

namespace VegetaMod.VegetaCode.Cards.Uncommon;

public class VegetaDivineTraining : VegetaCard
{
	public override int CanonicalStarCost => 2;

	public override IEnumerable<CardKeyword> CanonicalKeywords => new CardKeyword[] { CardKeyword.Exhaust };

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[] { new DynamicVar("Draw", 2m) };

	protected override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[] { HoverTipFactory.FromPower<VegetaSaiyanPridePower>() };

	public VegetaDivineTraining()
		: base(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
	{
	}

	protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		return VegetaCardsWoundedPrideArmorUppercut.DivineTrainingPlay(this, choiceContext, cardPlay);
	}

	protected override void OnUpgrade()
	{
		EnergyCost.UpgradeBy(-1);
		DynamicVars["Draw"].UpgradeValueBy(1m);
	}
}
