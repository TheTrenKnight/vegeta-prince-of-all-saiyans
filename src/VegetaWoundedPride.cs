// VegetaWoundedPride: the card "Wounded Pride" (Uncommon Skill; 0 Energy; target: Self).
// Text: Gain 2 Weak and 2 Vulnerable. End your turn. Increase your Max Energy by 1 this combat. Increase your Ki by 2.
// Upgrade: KiGain +2.
// Played by VegetaCardsWoundedPrideArmorUppercut.WoundedPridePlay.

using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using System;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using BaseLib.Utils;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using VegetaMod.VegetaCode.Compatibility;
using VegetaMod.VegetaCode.Ego;
using VegetaMod.VegetaCode.Helpers;
using VegetaMod.VegetaCode.Powers;
using VegetaMod.VegetaCode.Patches;

namespace VegetaMod.VegetaCode.Cards.Uncommon;

public class VegetaWoundedPride : VegetaCard
{
	public override IEnumerable<CardKeyword> CanonicalKeywords => new CardKeyword[] { CardKeyword.Exhaust };

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[] { new PowerVar<WeakPower>(2m), new PowerVar<VulnerablePower>(2m), new PowerVar<VegetaVindictiveResurgencePower>(1m), new DynamicVar("KiGain", 2m) };

	protected override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[] { HoverTipFactory.FromPower<WeakPower>(), HoverTipFactory.FromPower<VulnerablePower>(), HoverTipFactory.FromPower<VegetaVindictiveResurgencePower>() };

	public VegetaWoundedPride()
		: base(0, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
	{
	}

	protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		return VegetaCardsWoundedPrideArmorUppercut.WoundedPridePlay(this, choiceContext, cardPlay);
	}

	protected override void OnUpgrade()
	{
		DynamicVars["KiGain"].UpgradeValueBy(2m);
	}
}
