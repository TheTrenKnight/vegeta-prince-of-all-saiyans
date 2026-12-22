// VegetaGravityLobbyClosePatch: game hook, prefix on StartRunLobby.CleanUp: stops listening for the host's gravity level.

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

[HarmonyPatch(typeof(StartRunLobby), "CleanUp")]
public static class VegetaGravityLobbyClosePatch
{
	private static void Prefix(StartRunLobby __instance)
	{
		try { VegetaGravityCoop.LobbyClosed(__instance); }
		catch (Exception ex) { VegetaLog.Caught(ex, "VegetaGravityLobbyClosePatch"); }
	}
}
