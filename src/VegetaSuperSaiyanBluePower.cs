// VegetaSuperSaiyanBluePower: the power "Super Saiyan Blue".
// Text: Replaces Super Saiyan God: +10 Strength, +5 Dexterity, +1 max Energy. Upgrades the cards you have when you transform (not
// ones made later). Losing HP gives 50% more Ego. Pay 4 Ki each turn or drop to God. Mastery (6+ Saiyan Pride): pay 3 Ki. Adds God
// Ki and God Final Flash (upgraded) if you have none.

using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using VegetaMod.VegetaCode.Cards;
using VegetaMod.VegetaCode.Forms;
using System;
using System.Reflection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models.Powers;
using VegetaMod.VegetaCode.Cards.Token;
using VegetaMod.VegetaCode.Characters;
using VegetaMod.VegetaCode.Patches;

namespace VegetaMod.VegetaCode.Powers;

public sealed class VegetaSuperSaiyanBluePower : VegetaPower
{
	public override PowerInstanceType InstanceType => PowerInstanceType.Instanced;

	public override PowerType Type => PowerType.Buff;

	public override PowerStackType StackType => PowerStackType.Counter;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[] { new DynamicVar("Strength", 10m), new DynamicVar("Dexterity", 5m), new DynamicVar("Upkeep", 4m) };

	public override Task BeforeApplied(Creature target, decimal amount, Creature applier, CardModel cardSource)
	{
		return VegetaFormCode.BlueApplied(this, target, amount, applier, cardSource);
	}

	public override Task AfterApplied(Creature applier, CardModel cardSource)
	{
		return VegetaFormRules.BlueAfterApplied(this, applier, cardSource);
	}

	public override Task AfterRemoved(Creature oldOwner)
	{
		return VegetaFormCode.BlueRemoved(this, oldOwner);
	}

	public override decimal ModifyMaxEnergy(Player player, decimal amount)
	{
		return VegetaGodEnergy.GodMaxEnergy(this, player, amount);
	}

	public override Task AfterSideTurnStartLate(CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
	{
		return VegetaFormUpkeep.Blue(this, side, participants, combatState);
	}
}
