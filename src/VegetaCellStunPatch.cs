// VegetaCellStunPatch: game hook, prefix on Creature.StunInternal: what Cell does after a stun.
// The game gives a stunned enemy its last rolled move back.

using System;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Creatures;
using VegetaMod.VegetaCode.Characters;
using VegetaMod.VegetaCode.Monsters.Cell;

namespace VegetaMod.VegetaCode.Patches;

[HarmonyPatch(typeof(Creature), "StunInternal")]
public static class VegetaCellStunPatch
{
	private static void Prefix(Creature __instance, ref string nextMoveId)
	{
		try
		{
			if (string.IsNullOrEmpty(nextMoveId) && __instance.Monster is CellBoss) { nextMoveId = VegetaCellBossBrain.DecisionState; }
		}
		catch (Exception ex)
		{
			VegetaLog.Caught(ex, "VegetaCellStunPatch");
		}
	}
}
