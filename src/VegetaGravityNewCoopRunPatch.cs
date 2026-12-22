// VegetaGravityNewCoopRunPatch: game hook, postfix on RunManager.SetUpNewMultiplayer: every Vegeta's Scouter gets the lobby's
// gravity level, and the select screen's hum stops.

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

[HarmonyPatch(typeof(RunManager), "SetUpNewMultiplayer")]
public static class VegetaGravityNewCoopRunPatch
{
	private static void Postfix(RunState state, StartRunLobby lobby)
	{
		VegetaGravitySelect.Silence();   // the select screen's hum ends with the screen
		try { VegetaGravityCoop.RunStarted(state, lobby); }
		catch (Exception ex) { VegetaLog.Caught(ex, "VegetaGravityNewCoopRunPatch"); }
	}
}
