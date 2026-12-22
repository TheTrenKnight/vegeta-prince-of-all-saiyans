// VegetaBattleArmor: the card "Saiyan Battle Armor" (Uncommon Power; 2 Energy; target: Self).
// Text: At the start of each of your turns, gain 5 Block and 1 Ki.
// Upgrade: VegetaBattleArmorPower +2, gains Innate.
// Played by VegetaCardsWoundedPrideArmorUppercut.BattleArmorPlay.

using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using VegetaMod.VegetaCode.Powers;

namespace VegetaMod.VegetaCode.Cards.Uncommon;

public class VegetaBattleArmor : VegetaCard
{
	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[] { new PowerVar<VegetaBattleArmorPower>(5m) };

	protected override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[] { HoverTipFactory.FromPower<VegetaBattleArmorPower>() };

	public VegetaBattleArmor()
		: base(2, CardType.Power, CardRarity.Uncommon, TargetType.Self)
	{
	}

	protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		return VegetaCardsWoundedPrideArmorUppercut.BattleArmorPlay(this, choiceContext, cardPlay);
	}

	protected override void OnUpgrade()
	{
		DynamicVars["VegetaBattleArmorPower"].UpgradeValueBy(2m);
		AddKeyword(CardKeyword.Innate);
	}
}
