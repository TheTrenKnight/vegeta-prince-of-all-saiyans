// VegetaHyperbolicTimeChamber: the card "Hyperbolic Time Chamber" (Rare Skill; 0 Energy; target: Self).
// Text: Gain 2 Saiyan Supremacy. Next turn: gain 2 extra Energy. At turn start: draw 1 additional card.
// Upgrade: Draw +1.
// Played by VegetaCardPlays.TimeChamber.

using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using System;
using System.Collections.ObjectModel;
using BaseLib.Utils;
using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using VegetaMod.VegetaCode.Characters;
using VegetaMod.VegetaCode.Compatibility;
using VegetaMod.VegetaCode.Ego;
using VegetaMod.VegetaCode.Helpers;
using VegetaMod.VegetaCode.Powers;
using VegetaMod.VegetaCode.Presentation;
using VegetaMod.VegetaCode.Forms;

namespace VegetaMod.VegetaCode.Cards.Rare;

public class VegetaHyperbolicTimeChamber : VegetaCard
{
	protected override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[] { HoverTipFactory.FromPower<VegetaSaiyanSupremacyPower>() };

	protected override bool ShouldGlowGoldInternal => VegetaCardRules.TrainingGoldGlow(this);

	public override IEnumerable<CardKeyword> CanonicalKeywords => VegetaEgoDisplay.MergeEgo(this, new CardKeyword[] { CardKeyword.Exhaust });

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[] { new DynamicVar("Draw", 1m), new DynamicVar("Supremacy", 2m) };

	public VegetaHyperbolicTimeChamber()
		: base(0, CardType.Skill, CardRarity.Rare, TargetType.Self)
	{
	}

	protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		return VegetaCardPlays.TimeChamber(this, choiceContext, cardPlay);
	}

	protected override void OnUpgrade()
	{
		DynamicVars["Draw"].UpgradeValueBy(1m);
	}
}
