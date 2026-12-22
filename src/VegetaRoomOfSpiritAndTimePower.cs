// VegetaRoomOfSpiritAndTimePower: the power "Room of Spirit and Time".
// Text: Next turn, gain extra Energy and draw extra cards.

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
using VegetaMod.VegetaCode.Patches;

namespace VegetaMod.VegetaCode.Powers;

public sealed class VegetaRoomOfSpiritAndTimePower : VegetaPower
{
	public decimal _energyPerStack = 3m;

	public decimal _starsPerStack = 3m;

	public decimal _drawPerStack = 1m;

	public override PowerInstanceType InstanceType => PowerInstanceType.None;

	public override PowerType Type => PowerType.Buff;

	public override PowerStackType StackType => PowerStackType.Counter;

	public override int DisplayAmount => StackCount;

	private int StackCount => Math.Max(1, base.Amount);

	private decimal Energy => VegetaSmallCode.HyperEnergy(this);

	private decimal Stars => VegetaSmallCode.HyperStars(this);

	private decimal Draw => VegetaSmallCode.HyperDraw(this);

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[] { new DynamicVar("Energy", 3m), new DynamicVar("Stars", 3m), new DynamicVar("Draw", 1m) };

	public void Configure(decimal energy, decimal stars, decimal draw)
	{
		AssertMutable();
		_energyPerStack = energy;
		_starsPerStack = stars;
		_drawPerStack = draw;
		UpdateDynamicVars();
	}

	public override Task AfterApplied(Creature applier, CardModel cardSource)
	{
		return VegetaSmallCode.HyperApplied(this, applier, cardSource);
	}

	public override Task AfterEnergyReset(Player player)
	{
		return VegetaPowerCode.ChamberEnergy(this, player);
	}

	public override Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
	{
		return VegetaPowerCode.ChamberDraw(this, choiceContext, player);
	}

	private void UpdateDynamicVars()
	{
		VegetaSmallCode.HyperVars(this);
	}
}
