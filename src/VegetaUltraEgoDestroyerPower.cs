// VegetaUltraEgoDestroyerPower: the power "Ultra Ego Destroyer".
// Text: +15 Strength and 10 Plating, plus 1 of each for every 5% of Max HP you're missing (updates as your HP changes). When an
// enemy attack damages you, gain 3 Ki and hit the attacker back for the HP you lost.

using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using VegetaMod.VegetaCode.Cards;
using VegetaMod.VegetaCode.Forms;
using VegetaMod.VegetaCode.Patches;
using System;
using System.Collections.Concurrent;
using System.Linq;
using System.Reflection;
using BaseLib.Extensions;
using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Helpers;
using VegetaMod.VegetaCode.Presentation;
using VegetaMod.VegetaCode.Ego;
using VegetaMod.VegetaCode.Monsters.Cell;

namespace VegetaMod.VegetaCode.Powers;

public sealed class VegetaUltraEgoDestroyerPower : VegetaPower
{
	public override PowerInstanceType InstanceType => PowerInstanceType.Instanced;

	public override PowerType Type => PowerType.Buff;

	public override PowerStackType StackType => PowerStackType.Counter;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[] { new DynamicVar("Strength", 15m), new DynamicVar("Plating", 10m), new DynamicVar("Ki", 3m) };

	public override Task BeforeApplied(Creature target, decimal amount, Creature applier, CardModel cardSource)
	{
		return VegetaUltraEgoScaling.DestroyerBeforeApplied(this, target, cardSource);
	}

	public override Task AfterApplied(Creature applier, CardModel cardSource)
	{
		return VegetaSmallCode.RefreshLook(this, applier, cardSource);
	}

	public override Task AfterRemoved(Creature oldOwner)
	{
		return VegetaUltraEgoScaling.OnRemoved(this, oldOwner);
	}

	public override bool TryModifyEnergyCostInCombat(CardModel card, decimal originalCost, out decimal modifiedCost)
	{
		modifiedCost = originalCost;
		return false;
	}

	public override bool TryModifyStarCost(CardModel card, decimal originalCost, out decimal modifiedCost)
	{
		modifiedCost = originalCost;
		return false;
	}

	public override Task AfterCurrentHpChanged(Creature creature, decimal delta)
	{
		return VegetaUltraEgoScaling.OnHpChanged(this, creature);
	}

	public override Task AfterSideTurnStart(CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
	{
		return VegetaUltraEgoScaling.OnSideTurnStart(this, participants);
	}

	public override Task AfterDamageReceived(PlayerChoiceContext choiceContext, Creature target, DamageResult result, ValueProp props, Creature dealer, CardModel cardSource)
	{
		return VegetaUltraEgoDamageKi.OnDamageReceived(this, choiceContext, target, result, props, dealer, 3, retaliate: true);
	}
}
