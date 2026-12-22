// VegetaPrincesRampage: the card "Prince's Rampage" (Uncommon Skill; 1 Energy, 2 Ki; target: Self).
// Text: This turn, your next Attack card is played twice.
// Upgrade: Ki cost -1, gains Retain.
// Played by VegetaCardPlays.PrincesRampage.

using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using VegetaMod.VegetaCode.Powers;

namespace VegetaMod.VegetaCode.Cards.Uncommon;

public class VegetaPrincesRampage : VegetaCard
{
	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[] { new PowerVar<VegetaBerserkRampagePower>(1m) };

	protected override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[] { HoverTipFactory.FromPower<VegetaBerserkRampagePower>() };

	public override int CanonicalStarCost => 2;

	public VegetaPrincesRampage()
		: base(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
	{
	}

	protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		return VegetaCardPlays.PrincesRampage(this, choiceContext, cardPlay);
	}

	protected override void OnUpgrade()
	{
		UpgradeStarCostBy(-1);
		AddKeyword(CardKeyword.Retain);
	}
}
