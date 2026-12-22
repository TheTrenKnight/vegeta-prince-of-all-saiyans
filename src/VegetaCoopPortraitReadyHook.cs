// VegetaCoopPortraitReadyHook: game hook, postfix on NMultiplayerPlayerState._Ready: shows Vegeta's portrait and Ki in the co-op
// player list.

using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Multiplayer;
using VegetaMod.VegetaCode.Cards;

namespace VegetaMod.VegetaCode.Patches;

[HarmonyPatch(typeof(NMultiplayerPlayerState), "_Ready")]
public static class VegetaCoopPortraitReadyHook
{
	private const string CustomIconPath = "res://Vegeta/Images/Charui/character_icon_char_name.png";

	private const string FallbackTopPanelIconPath = "res://images/ui/top_panel/character_icon_vegetamod-vegeta.png";

	private const string EnergyIconPath = "res://images/packed/sprite_fonts/vegeta_energy_icon.png";

	[HarmonyPostfix]
	public static void Postfix(NMultiplayerPlayerState __instance)
	{
		VegetaPatchCode.PlayerStateReady(__instance);
	}

	public static void ApplyPresentation(NMultiplayerPlayerState playerState)
	{
		VegetaPatchCode.PlayerState(playerState);
	}
}
