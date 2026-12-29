// VegetaGravityCoop: the Capsule Corp Gravity Training Room in co-op.
// When the run is set up, every player's game writes that level onto each Vegeta's Scouter (VegetaGravityNewRunPatch does the same
// for singleplayer); from there the run's rules are the saved Scouter values, identical on every machine.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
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

public static class VegetaGravityCoop
{
	// a joined player's copy of the host's level (0 until the host says otherwise)
	private static int s_fromHost;

	private static int s_hostSaved;
	private static ulong s_hostId;

	private static int Saved => VegetaGravity.Clamp((int)VegetaModConfig.GravityRoom);

	private static bool LocalIsVegeta(StartRunLobby lobby)
	{
		return lobby.LocalPlayer.character is VegetaMod.VegetaCode.Characters.Vegeta;
	}

	/// <summary>The gravity rank this lobby's run will start with, as this machine knows it.</summary>
	public static int LobbyRank(StartRunLobby lobby)
	{
		if (lobby == null) { return 0; }
		switch (lobby.NetService.Type)
		{
			case NetGameType.Singleplayer: return Saved;
			case NetGameType.Host: return LocalIsVegeta(lobby) ? Saved : 0;
			default: return VegetaGravity.Clamp(s_fromHost);
		}
	}

	/// <summary>Host only: tells every player the lobby's level. Does nothing for anyone else.</summary>
	public static void Broadcast(StartRunLobby lobby)
	{
		try
		{
			if (lobby == null || lobby.NetService.Type != NetGameType.Host) { return; }
			s_hostSaved = Saved;
			s_hostId = lobby.LocalPlayer.id;
			lobby.NetService.SendMessage(new VegetaGravityLobbyMessage { rank = LobbyRank(lobby), saved = s_hostSaved });
		}
		catch (Exception ex)
		{
			VegetaLog.Caught(ex, "VegetaGravityCoop.Broadcast");
		}
	}

	public static void Received(VegetaGravityLobbyMessage message, ulong senderId)
	{
		try
		{
			s_fromHost = VegetaGravity.Clamp(message.rank);
			s_hostSaved = VegetaGravity.Clamp(message.saved);
			s_hostId = senderId;
			VegetaGravitySelect.Redraw();
		}
		catch (Exception ex)
		{
			VegetaLog.Caught(ex, "VegetaGravityCoop.Received");
		}
	}

	public static void LobbyOpened(StartRunLobby lobby)
	{
		s_fromHost = 0;
		s_hostSaved = 0;
		s_hostId = 0;
		lobby.NetService.RegisterMessageHandler<VegetaGravityLobbyMessage>(Received);
	}

	public static void LobbyClosed(StartRunLobby lobby)
	{
		lobby.NetService.UnregisterMessageHandler<VegetaGravityLobbyMessage>(Received);
	}

	public static int UndecidedHostRank(StartRunLobby lobby)
	{
		if (lobby == null || lobby.NetService.Type != NetGameType.Client || s_hostId == 0) { return 0; }
		foreach (StartRunLobbyPlayer player in lobby.Players)
		{
			if (player.id != s_hostId || player.character == null) { continue; }
			string kind = player.character.GetType().Name;
			return kind == "RandomCharacter" || kind == "RotatingCharacter" ? VegetaGravity.Clamp(s_hostSaved) : 0;
		}
		return 0;
	}

	/// <summary>The level the run starts with, the same on every machine: the host's sent level if the host's character, after
	/// Random was rolled, is Vegeta; else none.</summary>
	public static int RunRank(StartRunLobby lobby)
	{
		if (lobby == null || s_hostId == 0) { return 0; }
		foreach (StartRunLobbyPlayer player in lobby.Players)
		{
			if (player.id == s_hostId) { return player.character is VegetaMod.VegetaCode.Characters.Vegeta ? VegetaGravity.Clamp(s_hostSaved) : 0; }
		}
		return 0;
	}

	/// <summary>Run set-up on every machine: each Vegeta's Scouter gets the run's level (RunRank).</summary>
	public static void RunStarted(RunState state, StartRunLobby lobby)
	{
		int rank = RunRank(lobby);
		if (state == null || rank <= 0 || state.GameMode == GameMode.Daily) { return; }
		foreach (Player player in state.Players)
		{
			if (!(player.Character is VegetaMod.VegetaCode.Characters.Vegeta)) { continue; }
			VegetaSaiyanScouter scouter = VegetaSaiyanScouter.ResolveScouter(player);
			if (scouter != null) { scouter.VegetaGravityRank = rank; }
		}
		Godot.GD.Print("[Vegeta] Gravity Room: co-op run at " + VegetaGravity.Multiplier(rank) + "x gravity (rank " + rank + ", " + lobby.NetService.Type + ").");
	}
}
