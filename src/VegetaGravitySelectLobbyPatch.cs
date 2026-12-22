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

[HarmonyPatch(typeof(StartRunLobby), "SetLocalCharacter")]
public static class VegetaGravitySelectLobbyPatch
{
	private static void Postfix(StartRunLobby __instance)
	{
		VegetaGravitySelect.LobbyChanged(__instance);
	}
}
