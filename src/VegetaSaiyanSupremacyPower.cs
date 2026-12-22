// VegetaSaiyanSupremacyPower: the power "Saiyan Supremacy".
// Text: Lets you transform into Super Saiyan. Stage 1 needs 2 Saiyan Supremacy, stage 2 needs 3 and stage 3 needs 4. Mastery: with 1
// more than your stage needs (3 for stage 1, 4 for stage 2, 5 for stage 3), that stage costs 1 less Ki each turn. Each time you
// reach 2, 3 or 4, The Legendary Super Saiyan returns to your hand, or is added if you have none. At 2, a Super Vegeta card you own
// returns to your hand.

using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using VegetaMod.VegetaCode.Cards;
using VegetaMod.VegetaCode.Forms;
using VegetaMod.VegetaCode.Patches;

namespace VegetaMod.VegetaCode.Powers;

public sealed class VegetaSaiyanSupremacyPower : VegetaPower
{

	public override PowerInstanceType InstanceType => PowerInstanceType.None;

	public override PowerType Type => PowerType.Buff;

	public override PowerStackType StackType => PowerStackType.Counter;

	public int SupremacyCount => Math.Max(0, base.Amount);

	public override int DisplayAmount => SupremacyCount;

	protected override bool IsVisibleInternal => SupremacyCount > 0;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[] { new DynamicVar("Supremacy", 0m) };

	public void Configure(int stacks)
	{
		VegetaSmallCode.SupremacySet(this, stacks);
	}

	public static Task TryGrantSupremacyAsync(PlayerChoiceContext choiceContext, Player player, int amount, CardModel cardSource)
	{
		return VegetaTransformRules.GrantSupremacy(choiceContext, player, amount, cardSource);
	}

	public override Task AfterApplied(Creature applier, CardModel cardSource)
	{
		return VegetaSmallCode.SupremacyApplied(this, applier, cardSource);
	}
}
