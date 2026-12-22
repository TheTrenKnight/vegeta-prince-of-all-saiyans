// VegetaExperienceFear: the card "Does a machine like yourself ever experience fear?" (Basic Skill; 0 Energy, 1 Ki; target:
// AnyEnemy).
// Text: Apply 2 Weak{IfUpgraded:show: and {VulnerablePower:diff()} Vulnerable|}.
// Upgrade: Vulnerable +1.
// Played by VegetaCardsFearPowerBallGreatApe.FearPlay.

using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using System;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using BaseLib.Utils;
using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using VegetaMod.VegetaCode.Characters;
using VegetaMod.VegetaCode.Compatibility;
using VegetaMod.VegetaCode.Ego;
using VegetaMod.VegetaCode.Helpers;
using VegetaMod.VegetaCode.Powers;
using VegetaMod.VegetaCode.Presentation;
using VegetaMod.VegetaCode.Patches;

namespace VegetaMod.VegetaCode.Cards.Basic;

public class VegetaExperienceFear : VegetaCard
{
	public override int CanonicalStarCost => 1;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[] { new PowerVar<WeakPower>(2m), new PowerVar<VulnerablePower>(0m) };

	// The Vulnerable tip shows only on the upgraded card: before the upgrade the card applies no Vulnerable and its text does not
	// mention it, but the tip was listed all the same.
	protected override IEnumerable<IHoverTip> ExtraHoverTips => IsUpgraded
		? new IHoverTip[] { HoverTipFactory.FromPower<VulnerablePower>(), HoverTipFactory.FromPower<WeakPower>() }
		: new IHoverTip[] { HoverTipFactory.FromPower<WeakPower>() };

	public VegetaExperienceFear()
		: base(0, CardType.Skill, CardRarity.Basic, TargetType.AnyEnemy)
	{
	}

	protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		return VegetaCardsFearPowerBallGreatApe.FearPlay(this, choiceContext, cardPlay);
	}

	protected override void OnUpgrade()
	{
		DynamicVars.Vulnerable.UpgradeValueBy(1m);
	}
}
