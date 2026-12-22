// VegetaBestowKi: the card "Bestow Ki" (Uncommon Skill; 1 Energy; target: AnyAlly).
// Text: Give a teammate 1 Energy. If that teammate is Vegeta, they gain 1 Saiyan Supremacy.
// Upgrade: SupremacyGain +1.
// Played by VegetaCardMoves.BestowKi.

using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using VegetaMod.VegetaCode.Powers;

namespace VegetaMod.VegetaCode.Cards.Uncommon;

public class VegetaBestowKi : VegetaCard
{
	public override CardMultiplayerConstraint MultiplayerConstraint => CardMultiplayerConstraint.MultiplayerOnly;

	protected override bool IsPlayable => VegetaCardRules.TeamUpReady(this, base.IsPlayable);

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[] { new DynamicVar("SupremacyGain", 1m) };

	protected override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[] { HoverTipFactory.FromPower<VegetaSaiyanSupremacyPower>() };

	public VegetaBestowKi()
		: base(1, CardType.Skill, CardRarity.Uncommon, TargetType.AnyAlly)
	{
	}

	protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		return VegetaCardMoves.BestowKi(this, choiceContext, cardPlay);
	}

	protected override void OnUpgrade()
	{
		DynamicVars["SupremacyGain"].UpgradeValueBy(1m);
	}
}
