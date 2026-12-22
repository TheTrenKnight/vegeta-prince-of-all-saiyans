// VegetaTopBarPortraitHook: game hook on NTopBarPortrait.Initialize: shows Vegeta's own portrait in the top bar (VegetaHookWorks).

using System.Collections.Generic;
using System.Reflection;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Players;
using VegetaMod.VegetaCode.Cards;

namespace VegetaMod.VegetaCode.Patches;

[HarmonyPatch]
public static class VegetaTopBarPortraitHook
{
	private const string CustomIconPath = "res://Vegeta/Images/Charui/character_icon_char_name.png";

	private const string FallbackTopPanelIconPath = "res://images/ui/top_panel/character_icon_vegetamod-vegeta.png";

	private static MethodBase TargetMethod()
	{
		return VegetaPatchCode.TopBarTarget();
	}

	private static void Prefix(Node __instance, out HashSet<ulong> __state)
	{
		VegetaPatchCode.TopBarBefore(__instance, out __state);
	}

	private static void Postfix(Node __instance, Player player, HashSet<ulong> __state)
	{
		VegetaPatchCode.TopBarAfter(__instance, player, __state);
	}
}
