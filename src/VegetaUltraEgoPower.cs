// VegetaUltraEgoPower: the power "Ultra Ego".
// Text: +10 Strength and 5 Plating, plus 1 of each for every 5% of Max HP you're missing (updates as your HP changes). Gain 2 Ki
// whenever an enemy attack damages you.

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
using VegetaMod.VegetaCode.Characters;
using VegetaMod.VegetaCode.Forms;
using VegetaMod.VegetaCode.Patches;
using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using BaseLib.Abstracts;
using BaseLib.Config;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Assets;
using MegaCrit.Sts2.Core.DevConsole;
using MegaCrit.Sts2.Core.Entities.Ancients;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Models.Characters;
using MegaCrit.Sts2.Core.Models.Events;
using MegaCrit.Sts2.Core.Models.Exceptions;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Nodes.RestSite;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Screens;
using MegaCrit.Sts2.Core.Nodes.Screens.CardSelection;
using MegaCrit.Sts2.Core.Nodes.Screens.Shops;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves;
using VegetaMod.VegetaCode.Config;
using VegetaMod.VegetaCode.Events;

namespace VegetaMod.VegetaCode.Powers;

public sealed class VegetaUltraEgoPower : VegetaPower
{
	public override PowerInstanceType InstanceType => PowerInstanceType.Instanced;

	public override PowerType Type => PowerType.Buff;

	public override PowerStackType StackType => PowerStackType.Counter;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[] { new DynamicVar("Strength", 10m), new DynamicVar("Plating", 5m), new DynamicVar("Ki", 2m) };

	public override Task BeforeApplied(Creature target, decimal amount, Creature applier, CardModel cardSource)
	{
		return VegetaUltraEgoScaling.UltraEgoBeforeApplied(this, target, cardSource);
	}

	public override Task AfterApplied(Creature applier, CardModel cardSource)
	{
		VegetaFormVisuals.Refresh(base.Owner);
		return Task.CompletedTask;
	}

	public override Task AfterRemoved(Creature oldOwner)
	{
		return VegetaUltraEgoScaling.OnRemoved(this, oldOwner);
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
		return VegetaUltraEgoDamageKi.OnDamageReceived(this, choiceContext, target, result, props, dealer, 2, retaliate: false);
	}
}
