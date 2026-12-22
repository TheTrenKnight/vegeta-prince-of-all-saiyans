// VegetaDefensiveHeadMovement: the card "Defensive Head Movement" (Uncommon Power; 1 Energy; target: Self).
// Text: Gain 2 Dexterity.
// Upgrade: Dexterity +1.
// Played by VegetaCardMoves.DefensiveHeadMovement.

using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;

namespace VegetaMod.VegetaCode.Cards.Uncommon;

public class VegetaDefensiveHeadMovement : VegetaCard
{
	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[] { new DynamicVar("Dexterity", 2m) };

	protected override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[] { HoverTipFactory.FromPower<DexterityPower>() };

	public VegetaDefensiveHeadMovement()
		: base(1, CardType.Power, CardRarity.Uncommon, TargetType.Self)
	{
	}

	protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		return VegetaCardMoves.DefensiveHeadMovement(this, choiceContext, cardPlay);
	}

	protected override void OnUpgrade()
	{
		DynamicVars["Dexterity"].UpgradeValueBy(1m);
	}
}
