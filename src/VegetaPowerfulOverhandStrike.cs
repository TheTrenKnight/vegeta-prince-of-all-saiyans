// VegetaPowerfulOverhandStrike: the card "Powerful Overhand Strike" (Uncommon Attack; 0 Energy, 3 Ki; target: AnyEnemy).
// Text: Deal 8 damage. This card starts each combat with Vigorous 4.
// Upgrade: Damage +3.
// Played by VegetaCardPlays.PowerfulOverhandStrike.

using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Enchantments;
using System;
using System.Linq;
using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using VegetaMod.VegetaCode.Characters;
using VegetaMod.VegetaCode.Compatibility;
using VegetaMod.VegetaCode.Helpers;
using VegetaMod.VegetaCode.Powers;

namespace VegetaMod.VegetaCode.Cards.Uncommon;

public class VegetaPowerfulOverhandStrike : VegetaCard
{
	public override int CanonicalStarCost => 3;

	protected override HashSet<CardTag> CanonicalTags => new HashSet<CardTag> { CardTag.Strike };

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[] { new DamageVar(8m, ValueProp.Move) };

	public VegetaPowerfulOverhandStrike()
		: base(0, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
	{
	}

	protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		return VegetaCardPlays.PowerfulOverhandStrike(this, choiceContext, cardPlay);
	}

	protected override void OnUpgrade()
	{
		DynamicVars.Damage.UpgradeValueBy(3m);
	}

	internal const int Vigor = 4;
	internal bool VigorGiven, VigorOwn;

	public override decimal ModifyDamageAdditive(Creature target, decimal amount, ValueProp props, Creature dealer, CardModel cardSource, CardPlay cardPlay)
	{
		return VigorOwn && cardSource == this && props.IsPoweredAttack() ? Vigor : 0m;
	}

	public override Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		if (cardPlay != null && cardPlay.Card == this) { VigorOwn = false; }
		return Task.CompletedTask;
	}

	public override Task BeforeCombatStart()
	{
		return VegetaCardsSadisticOverhandApe.OverhandCombatStart(this);
	}

	public override Task AfterCardEnteredCombat(CardModel entered)
	{
		return VegetaCardsSadisticOverhandApe.OverhandEntered(this, entered);
	}

	protected override IEnumerable<IHoverTip> ExtraHoverTips
	{
		get
		{
			return HoverTipFactory.FromEnchantment<Vigorous>(Vigor);
		}
	}
}
