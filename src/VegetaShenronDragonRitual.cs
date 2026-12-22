// VegetaShenronDragonRitual: The Shenron Dragon Ritual event: its picture (with a fall-back), who may get it, and its options
// (VegetaRadarCapsuleAndEvents.RitualOptions).

using System.Collections.Generic;
using System.Threading.Tasks;
using BaseLib.Abstracts;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.Runs;
using VegetaMod.VegetaCode.Cards;
using VegetaMod.VegetaCode.Presentation;
using VegetaMod.VegetaCode.Relics;
using VegetaMod.VegetaCode.Patches;

namespace VegetaMod.VegetaCode.Events;

public sealed class VegetaShenronDragonRitual : VegetaEventModel
{
	private const string PortraitPath = "res://images/events/vegeta_shenron_dragon_ritual.png";

	public override string CustomInitialPortraitPath => VegetaSmallCode.ShenronPortrait(this);

	public override bool IsAllowed(IRunState runState)
	{
		return runState != null && runState.CurrentActIndex >= 1 && VegetaEventEligibility.AllowsExtraEvent(runState);
	}

	protected override IReadOnlyList<EventOption> GenerateInitialOptions()
	{
		return VegetaRadarCapsuleAndEvents.RitualOptions(this);
	}

	internal Task AmbitionsOfImmortality()
	{
		return VegetaPoseEventAndVfxFixes.RitualImmortality(this);
	}

	internal Task Greed()
	{
		return VegetaRadarCapsuleAndEvents.RitualGreed(this);
	}

	internal Task Leave()
	{
		return VegetaSmallCode.ShenronLeave(this);
	}
}
