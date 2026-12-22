// VegetaMajinEnergy: the card "Majin Energy" (Uncommon Power; 2 Energy; target: Self).
// Text: At the start of each turn, draw 1 card{IfUpgraded:show: and gain 1 Ki|}.
// Upgrade: only the + on its name.
// Played by VegetaCardPlaysGeneral.MajinEnergyPlay.

using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using VegetaMod.VegetaCode.Powers;

namespace VegetaMod.VegetaCode.Cards.Uncommon;

public class VegetaMajinEnergy : VegetaCard
{
	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[] { new PowerVar<VegetaMajinEnergyPower>(1m) };

	protected override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[] { HoverTipFactory.FromPower<VegetaMajinEnergyPower>() };

	public VegetaMajinEnergy()
		: base(2, CardType.Power, CardRarity.Uncommon, TargetType.Self)
	{
	}

	protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		return VegetaCardPlaysGeneral.MajinEnergyPlay(this, choiceContext, cardPlay);
	}

	protected override void OnUpgrade()
	{
		// upgrading changes no numbers (only the card's name gets its +)
	}
}
