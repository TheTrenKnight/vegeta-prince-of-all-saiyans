// VegetaNaturalConfidence: the card "Natural Confidence" (Uncommon Power; 2 Energy; target: Self).
// Text: At the start of your turn, gain 5 Ego and draw 1 card.
// Upgrade: energy cost -1.
// Played by VegetaCardMoves.NaturalConfidence.

using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using VegetaMod.VegetaCode.Powers;

namespace VegetaMod.VegetaCode.Cards.Uncommon;

public class VegetaNaturalConfidence : VegetaCard
{
	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[] { new PowerVar<VegetaNaturalConfidencePower>(1m) };

	protected override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[] { HoverTipFactory.FromPower<VegetaNaturalConfidencePower>() };

	public VegetaNaturalConfidence()
		: base(2, CardType.Power, CardRarity.Uncommon, TargetType.Self)
	{
	}

	protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		return VegetaCardMoves.NaturalConfidence(this, choiceContext, cardPlay);
	}

	protected override void OnUpgrade()
	{
		EnergyCost.UpgradeBy(-1);
	}
}
