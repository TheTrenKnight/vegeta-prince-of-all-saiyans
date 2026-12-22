// VegetaGravityLobbyJoinPatch: game hook, postfix on the host's handling of a join request: the newcomer gets the gravity level.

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

// a player joined (host side): send the level again so the newcomer has it
[HarmonyPatch(typeof(StartRunLobby), "HandleClientLobbyJoinRequestMessage")]
public static class VegetaGravityLobbyJoinPatch
{
	private static void Postfix(StartRunLobby __instance)
	{
		VegetaGravityCoop.Broadcast(__instance);
	}
}
