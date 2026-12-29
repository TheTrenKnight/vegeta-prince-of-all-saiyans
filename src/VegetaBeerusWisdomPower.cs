// VegetaBeerusWisdomPower: the power "Beerus's Wisdom".
// Text: Until your next turn, losing HP gives extra Ego. Next turn, gain Saiyan Pride and draw.

using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using VegetaMod.VegetaCode.Cards;
using VegetaMod.VegetaCode.Presentation;
using VegetaMod.VegetaCode.Ego;
using VegetaMod.VegetaCode.Patches;

namespace VegetaMod.VegetaCode.Powers;

public sealed class VegetaBeerusWisdomPower : VegetaPower
{
	public override PowerInstanceType InstanceType => PowerInstanceType.None;

	public override PowerType Type => PowerType.Buff;

	public override PowerStackType StackType => PowerStackType.Counter;

	public override int DisplayAmount => base.Amount;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[] { new DynamicVar("EgoMultiplier", 2m), new DynamicVar("PrideGain", 1m) };

	public int PrideProgressAtTurnStart => VegetaSmallCode.BeerusProgress(this);

	public void Configure(int ritualProgressAtTurnStart)
	{
		VegetaSmallCode.BeerusSet(this, ritualProgressAtTurnStart);
	}

	public override Task AfterApplied(Creature applier, CardModel cardSource)
	{
		return VegetaSmallCode.BeerusApplied(this, applier, cardSource);
	}

	internal bool EgoOver { get; private set; }

	public override Task AfterEnergyReset(Player player)
	{
		if (base.Owner != null && player == base.Owner.Player) { EgoOver = true; }
		return Task.CompletedTask;
	}

	public override Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
	{
		return VegetaPrideAndMutation.BeerusTurnStart(this, choiceContext, player);
	}
}
