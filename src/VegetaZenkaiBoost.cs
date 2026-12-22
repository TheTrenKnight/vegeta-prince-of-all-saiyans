// VegetaZenkaiBoost: the card "Zenkai Boost" (Rare Power; 0 Energy, 5 Ki; target: Self).
// Text: The first time you are at or below half HP this combat, gain {Strength} Strength and +1 max Energy for the rest of combat.
// Upgrade: Ki cost -1.
// Played by VegetaCardMoves.ZenkaiBoost.

using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using VegetaMod.VegetaCode.Cards.Uncommon;
using VegetaMod.VegetaCode.Helpers;
using VegetaMod.VegetaCode.Powers;

namespace VegetaMod.VegetaCode.Cards.Rare;

public class VegetaZenkaiBoost : VegetaCard
{
	public override int CanonicalStarCost => 5;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[] { new DynamicVar("Strength", VegetaZenkaiBoostPower.StrengthGain) };

	protected override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[] { HoverTipFactory.FromPower<VegetaZenkaiBoostPower>() };

	public VegetaZenkaiBoost()
		: base(0, CardType.Power, CardRarity.Rare, TargetType.Self)
	{
	}

	protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		return VegetaCardMoves.ZenkaiBoost(this, choiceContext, cardPlay);
	}

	protected override void OnUpgrade()
	{
		UpgradeStarCostBy(-1);
	}
}
