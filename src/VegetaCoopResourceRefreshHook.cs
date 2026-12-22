// VegetaCoopResourceRefreshHook: game hook, postfix on NMultiplayerPlayerState.RefreshCombatValues: keeps Vegeta's co-op portrait
// and Ki icon current.

using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Multiplayer;
using VegetaMod.VegetaCode.Cards;

namespace VegetaMod.VegetaCode.Patches;

[HarmonyPatch(typeof(NMultiplayerPlayerState), "RefreshCombatValues")]
public static class VegetaCoopResourceRefreshHook
{
	[HarmonyPostfix]
	public static void Postfix(NMultiplayerPlayerState __instance)
	{
		VegetaSmallCode.PlayerStateIcon(__instance);
	}
}
