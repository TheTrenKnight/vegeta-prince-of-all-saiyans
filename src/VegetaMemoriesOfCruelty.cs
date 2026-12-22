// VegetaMemoriesOfCruelty: The Memories of Cruelty event: its picture, who may get it (VegetaEventEligibility), and its options
// (VegetaEvents.TaleOptions).

using System.Collections.Generic;
using BaseLib.Abstracts;
using BaseLib.Utils.Attributes;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.Runs;
using VegetaMod.VegetaCode.Cards;

namespace VegetaMod.VegetaCode.Events;

[CustomID("VEGETA_MEMORIES_OF_CRUELTY")]
public sealed class VegetaMemoriesOfCruelty : VegetaEventModel
{
	public override string CustomInitialPortraitPath => "res://images/events/vegeta_memories_of_cruelty.png";

	public override bool IsAllowed(IRunState runState)
	{
		return VegetaEventEligibility.AllowsExtraEvent(runState);
	}

	protected override IReadOnlyList<EventOption> GenerateInitialOptions()
	{
		return VegetaEvents.TaleOptions(this);
	}
}
