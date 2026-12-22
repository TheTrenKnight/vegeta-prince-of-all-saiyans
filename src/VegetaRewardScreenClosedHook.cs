// VegetaRewardScreenClosedHook: game hook, on the reward screen opening and closing: hides the room's Vegeta pictures under it and
// puts them back after.

using MegaCrit.Sts2.Core.Nodes.Screens;
using VegetaMod.VegetaCode.Cards;

namespace VegetaMod.VegetaCode.Patches;

public static class VegetaRewardScreenClosedHook
{
	public static void Postfix(NRewardsScreen __instance)
	{
		VegetaSmallCode.RewardsOpened(__instance);
	}

	public static void AfterClosed(NRewardsScreen __instance)
	{
		VegetaSmallCode.RewardsClosed(__instance);
	}
}
