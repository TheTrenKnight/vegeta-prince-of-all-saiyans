// VegetaEventEligibility: Who may get Vegeta's events: a run with Vegeta in the party, unless the "disable extra events" setting is
// on in single player.

using MegaCrit.Sts2.Core.Runs;
using VegetaMod.VegetaCode.Cards;
using VegetaMod.VegetaCode.Patches;

namespace VegetaMod.VegetaCode.Events;

public static class VegetaEventEligibility
{
	internal static bool AllowsExtraEvent(IRunState runState)
	{
		return VegetaSmallCode.ExtraEventAllowed(runState);
	}

	public static bool HasVegeta(IRunState runState)
	{
		return VegetaEvents.HasVegeta(runState);
	}
}
