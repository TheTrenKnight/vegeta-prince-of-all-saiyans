// VegetaInsightUltraEgo: the card "Ultra Ego Insight" (Rare Power; 3 Energy, 3 Ki; target: Self).
// Text: Gain 10 Ego. This combat, gain 25% more Ego when you lose HP.
// Upgrade: energy cost -1, Ki cost -1, see VegetaCardsGodKiInsightFinalFlash.InsightEgoUpgrade.
// Played by VegetaCardsGodKiInsightFinalFlash.InsightPlay.

using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using VegetaMod.VegetaCode.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models;
using VegetaMod.VegetaCode.Helpers;
using VegetaMod.VegetaCode.Powers;

namespace VegetaMod.VegetaCode.Cards.Rare;

public class VegetaInsightUltraEgo : VegetaCard
{
	public override int CanonicalStarCost => 3;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[] { new DynamicVar("Ego", 10m) };

	public VegetaInsightUltraEgo()
		: base(3, CardType.Power, CardRarity.Rare, TargetType.Self)
	{
	}

	protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		return VegetaCardsGodKiInsightFinalFlash.InsightPlay(this, choiceContext, cardPlay);
	}

	protected override void OnUpgrade()
	{
		EnergyCost.UpgradeBy(-1);
		UpgradeStarCostBy(-1);
		VegetaCardsGodKiInsightFinalFlash.InsightEgoUpgrade(this);
	}
}
