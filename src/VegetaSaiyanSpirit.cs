// VegetaSaiyanSpirit: the card "Saiyan Spirit" (Common Skill; 1 Energy, 1 Ki; target: Self).
// Text: Gain 6 Block and 2 Dexterity until the start of your next turn.
// Upgrade: Block +4.
// Played by VegetaCardPlaysGeneral.SaiyanSpiritPlay.

using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using VegetaMod.VegetaCode.Powers;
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
using VegetaMod.VegetaCode.Presentation;
using VegetaMod.VegetaCode.Patches;

namespace VegetaMod.VegetaCode.Cards.Common;

public class VegetaSaiyanSpirit : VegetaCard
{
	public override int CanonicalStarCost => 1;

	protected override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[] { HoverTipFactory.FromPower<VegetaTemporaryDexterityPower>() };

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[] { new BlockVar(6m, ValueProp.Move), new DynamicVar("Dexterity", 2m) };

	public VegetaSaiyanSpirit()
		: base(1, CardType.Skill, CardRarity.Common, TargetType.Self)
	{
	}

	protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		return VegetaCardPlaysGeneral.SaiyanSpiritPlay(this, choiceContext, cardPlay);
	}

	protected override void OnUpgrade()
	{
		DynamicVars.Block.UpgradeValueBy(4m);
	}
}
