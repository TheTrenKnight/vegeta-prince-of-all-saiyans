// VegetaGravitySelectPatch: game hook, postfixes on the character select screen (_Ready, SelectCharacter, AfterInitialized,
// OnSubmenuClosed): shows or hides the gravity room on Vegeta's screen.

using System;
using System.Collections.Generic;
using System.Reflection;
using BaseLib.Config;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Multiplayer.Game.Lobby;
using MegaCrit.Sts2.Core.Nodes.GodotExtensions;
using MegaCrit.Sts2.Core.Nodes.Screens.CharacterSelect;
using VegetaMod.VegetaCode.Characters;
using VegetaMod.VegetaCode.Config;
using VegetaMod.VegetaCode.Gravity;

namespace VegetaMod.VegetaCode.Patches;

[HarmonyPatch]
public static class VegetaGravitySelectPatch
{
	private static IEnumerable<MethodBase> TargetMethods()
	{
		yield return AccessTools.Method(typeof(NCharacterSelectScreen), "_Ready");
		yield return AccessTools.Method(typeof(NCharacterSelectScreen), "SelectCharacter");
		yield return AccessTools.Method(typeof(NCharacterSelectScreen), "AfterInitialized");
		yield return AccessTools.Method(typeof(NCharacterSelectScreen), "OnSubmenuClosed");   // the lobby is gone: the controls hide and the hum stops
		foreach (Type page in new[] { typeof(MegaCrit.Sts2.Core.Nodes.Screens.CustomRun.NCustomRunScreen), AccessTools.TypeByName("MegaCrit.Sts2.Core.Nodes.Screens.Blitz.NBlitzScreen") })
		{
			if (page == null) { continue; }
			foreach (string name in new[] { "SelectCharacter", "AfterInitialized", "OnSubmenuClosed" })
			{
				MethodInfo found = AccessTools.Method(page, name);
				if (found != null && found.DeclaringType == page) { yield return found; }
			}
		}
	}

	private static void Postfix(Control __instance)
	{
		VegetaGravitySelect.Attach(__instance);
	}
}
