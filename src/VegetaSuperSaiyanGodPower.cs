// VegetaSuperSaiyanGodPower: the power "Super Saiyan God".
// Text: Divine form: +8 Strength, +4 Dexterity, +1 max Energy. Losing HP gives 25% more Ego. Pay 3 Ki each turn or the form ends.
// Mastery (4+ Saiyan Pride): pay 2 Ki. Adds God Ki and God Final Flash if you have none.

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
using System.Diagnostics;
using System.Runtime.InteropServices;
using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models.Exceptions;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using VegetaMod.VegetaCode.Cards.Token;
using VegetaMod.VegetaCode.Characters;
using VegetaMod.VegetaCode.Helpers;
using VegetaMod.VegetaCode.Patches;

namespace VegetaMod.VegetaCode.Powers;

public sealed class VegetaSuperSaiyanGodPower : VegetaPower
{
	public override PowerInstanceType InstanceType => PowerInstanceType.Instanced;

	public override PowerType Type => PowerType.Buff;

	public override PowerStackType StackType => PowerStackType.Counter;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[] { new DynamicVar("Strength", 8m), new DynamicVar("Dexterity", 4m), new DynamicVar("Upkeep", 3m) };

	public override Task BeforeApplied(Creature target, decimal amount, Creature applier, CardModel cardSource)
	{
		return VegetaFormCode.GodApplied(this, target, amount, applier, cardSource);
	}

	public override Task AfterApplied(Creature applier, CardModel cardSource)
	{
		return VegetaFormRules.GodAfterApplied(this, applier, cardSource);
	}

	public override Task AfterRemoved(Creature oldOwner)
	{
		return VegetaFormCode.GodRemoved(this, oldOwner);
	}

	public override bool TryModifyEnergyCostInCombat(CardModel card, decimal originalCost, out decimal modifiedCost)
	{
		return VegetaFormCode.GodDiscount(this, card, originalCost, out modifiedCost);
	}

	public override bool TryModifyStarCost(CardModel card, decimal originalCost, out decimal modifiedCost)
	{
		modifiedCost = originalCost;
		return false;
	}

	public override decimal ModifyMaxEnergy(Player player, decimal amount)
	{
		return VegetaGodEnergy.GodMaxEnergy(this, player, amount);
	}

	public override Task AfterSideTurnStartLate(CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
	{
		return VegetaFormUpkeep.God(this, side, participants, combatState);
	}
}
