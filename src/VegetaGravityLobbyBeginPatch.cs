// VegetaGravityLobbyBeginPatch: game hook, prefix on StartRunLobby.BeginRunForAllPlayers: the gravity level goes out one last time,
// ahead of the game's begin message on the same ordered channel.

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

// right before the host tells everyone to begin: the level goes out one last time, ahead of the begin message
[HarmonyPatch(typeof(StartRunLobby), "BeginRunForAllPlayers")]
public static class VegetaGravityLobbyBeginPatch
{
	private static void Prefix(StartRunLobby __instance)
	{
		VegetaGravityCoop.Broadcast(__instance);
	}
}
