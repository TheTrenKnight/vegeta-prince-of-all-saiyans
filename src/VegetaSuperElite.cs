// Text: Gain 2 Strength. Gain 8 Ego.
// Upgrade: Strength +1.
// Played by VegetaCardMoves.SuperElite.

using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using VegetaMod.VegetaCode.Ego;

namespace VegetaMod.VegetaCode.Cards.Uncommon;

public class VegetaSuperElite : VegetaCard
{
	public override int CanonicalStarCost => 2;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[] { new DynamicVar("Strength", 2m) };

	protected override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[] { HoverTipFactory.FromKeyword(VegetaEgoKeyword.Ego) };

	public VegetaSuperElite()
		: base(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
	{
	}

	protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		return VegetaCardMoves.SuperElite(this, choiceContext, cardPlay);
	}

	protected override void OnUpgrade()
	{
		DynamicVars["Strength"].UpgradeValueBy(1m);
	}
}
