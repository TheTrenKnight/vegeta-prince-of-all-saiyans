// DodoriaRewardPatch: game hook, on RewardsSet.WithRewardsFromRoom (what a won room gives): when Dodoria got away, the elite's relic
// is left out.

using System;
using System.Collections.Generic;
using HarmonyLib;
using MegaCrit.Sts2.Core.Rewards;
using MegaCrit.Sts2.Core.Rooms;
using VegetaMod.VegetaCode.Encounters;

namespace VegetaMod.VegetaCode.Patches;

[HarmonyPatch(typeof(RewardsSet), "WithRewardsFromRoom")]
public static class DodoriaRewardPatch
{
	private static void Postfix(RewardsSet __instance, AbstractRoom room)
	{
		try
		{
			CombatRoom fight = room as CombatRoom;
			DodoriaElite his = fight == null ? null : fight.Encounter as DodoriaElite;
			if (his == null || !his.Escaped) { return; }
			List<Reward> extra = null;
			if (__instance.Player != null) { fight.ExtraRewards.TryGetValue(__instance.Player, out extra); }
			__instance.Rewards.RemoveAll(r => r is RelicReward && (extra == null || !extra.Contains(r)));
		}
		catch (Exception ex)
		{
			VegetaMod.VegetaCode.Characters.VegetaLog.Caught(ex, "DodoriaRewardPatch");
		}
	}
}
