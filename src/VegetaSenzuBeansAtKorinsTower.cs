// VegetaSenzuBeansAtKorinsTower: The Senzu Beans at Korin's Tower event: its picture, who may get it, and its options
// (VegetaEvents.KorinOptions).

using System.Collections.Generic;
using BaseLib.Abstracts;
using BaseLib.Utils.Attributes;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.Runs;
using VegetaMod.VegetaCode.Cards;

namespace VegetaMod.VegetaCode.Events;

[CustomID("VEGETA_SENZU_BEANS_AT_KORINS_TOWER")]
public sealed class VegetaSenzuBeansAtKorinsTower : VegetaEventModel
{
	public override string CustomInitialPortraitPath => "res://images/events/vegeta_senzu_beans_at_korins_tower.png";

	public override bool IsAllowed(IRunState runState)
	{
		return VegetaEventEligibility.AllowsExtraEvent(runState);
	}

	protected override IReadOnlyList<EventOption> GenerateInitialOptions()
	{
		return VegetaEvents.KorinOptions(this);
	}
}
