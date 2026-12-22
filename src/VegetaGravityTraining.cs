// VegetaGravityTraining: the card "500x Gravity Training" (Common Skill; 1 Energy; target: Self).
// Text: Gain 1 Saiyan Supremacy. Gain 3 Ki. While in Super Saiyan or Super Vegeta, gain 1 temporary Strength until the end of your
// turn.
// Upgrade: Stars +1, StrengthTemp +1.
// Played by VegetaCardPlays.GravityTraining.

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

namespace VegetaMod.VegetaCode.Cards.Common;

public class VegetaGravityTraining : VegetaCard
{
	protected override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[] { HoverTipFactory.FromPower<VegetaSaiyanSupremacyPower>() };

	protected override bool ShouldGlowGoldInternal => VegetaCardRules.TrainingGoldGlow(this);

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[] { new DynamicVar("Supremacy", 1m), new DynamicVar("Stars", 3m), new DynamicVar("StrengthTemp", 1m) };

	public VegetaGravityTraining()
		: base(1, CardType.Skill, CardRarity.Common, TargetType.Self)
	{
	}

	protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		return VegetaCardPlays.GravityTraining(this, choiceContext, cardPlay);
	}

	protected override void OnUpgrade()
	{
		DynamicVars["Stars"].UpgradeValueBy(1m);
		DynamicVars["StrengthTemp"].UpgradeValueBy(1m);
	}
}
