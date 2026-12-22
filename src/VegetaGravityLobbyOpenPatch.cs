// VegetaGravityLobbyOpenPatch: game hook, postfix on the co-op lobby's own set-up: listens for the host's gravity level.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Multiplayer.Game.Lobby;
using MegaCrit.Sts2.Core.Multiplayer.Serialization;
using MegaCrit.Sts2.Core.Multiplayer.Transport;
using MegaCrit.Sts2.Core.Runs;
using VegetaMod.VegetaCode.Characters;
using VegetaMod.VegetaCode.Config;
using VegetaMod.VegetaCode.Gravity;
using VegetaMod.VegetaCode.Relics;

namespace VegetaMod.VegetaCode.Patches;

// the lobby's own set-up (the constructor that registers the game's message handlers; the other one calls it)
[HarmonyPatch]
public static class VegetaGravityLobbyOpenPatch
{
	private static MethodBase TargetMethod()
	{
		return AccessTools.GetDeclaredConstructors(typeof(StartRunLobby)).OrderBy(c => c.GetParameters().Length).First();
	}

	private static void Postfix(StartRunLobby __instance)
	{
		try { VegetaGravityCoop.LobbyOpened(__instance); }
		catch (Exception ex) { VegetaLog.Caught(ex, "VegetaGravityLobbyOpenPatch"); }
	}
}
