// VegetaBossMusic: the mod's own tracks in its three boss and elite fights.
// The switch is "Boss music" in the Vegeta Mod box of the top bar (VegetaSoundButton, VegetaModConfig.BossMusic) and is heard at
// once.
// Loudness: levelled to the game's own boss (-18.5 LUFS) and elite music (about -21.4), so 0 dB through the Music and the Master
// slider.

using System;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Audio;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using VegetaMod.VegetaCode.Characters;
using VegetaMod.VegetaCode.Config;
using VegetaMod.VegetaCode.Encounters;

namespace VegetaMod.VegetaCode.Patches;

[HarmonyPatch(typeof(NCombatRoom), "_Ready")]
public static class VegetaBossMusicPatch
{
	[HarmonyPostfix]
	public static void Postfix(NCombatRoom __instance, ICombatRoomVisuals ____visuals)
	{
		try { VegetaBossMusic.Attach(__instance, ____visuals?.Encounter); }
		catch (Exception ex) { VegetaLog.Caught(ex, "VegetaBossMusic.Attach"); }
	}
}

public static class VegetaBossMusic
{
	private const string Me = "boss";
	private const float FadeIn = 0.8f, FadeOut = 1.4f;      // seconds

	private static NCombatRoom s_room;        // the fight the track belongs to
	private static bool s_begun;              // that fight has been seen running, so not running means over
	private static string s_track;
	private static AudioStreamPlayer s_player;
	private static SceneTree s_tree;          // set while Tick is running
	private static float s_mix;               // 0 = the game's music, 1 = the track
	private static ulong s_last;

	private static string TrackOf(EncounterModel encounter)
	{
		return encounter is CellBossEncounter ? "music/cell_boss_theme.ogg" : encounter is Android19Elite ? "music/android19_theme.ogg" : encounter is DodoriaElite ? "music/dodoria_theme.ogg" : null;
	}

	/// <summary>A fight's room is up: one of the three gets its track. A room whose fight is over already (a save on the reward screen) does not.</summary>
	internal static void Attach(NCombatRoom room, EncounterModel encounter)
	{
		string track = TrackOf(encounter);
		if (track == null || room.Mode != CombatRoomMode.ActiveCombat || NAudioManager.Instance == null) { return; }
		SceneTree tree = room.GetTree();
		if (tree == null || tree.Root == null) { return; }
		s_room = room;
		s_begun = false;
		if (track != s_track || !GodotObject.IsInstanceValid(s_player))
		{
			if (VegetaBasics.LoadSound(track) is not AudioStreamOggVorbis music)
			{
				GD.Print("[Vegeta] Boss music: the track did NOT load (" + track + ").");
				s_room = null;
				return;
			}
			music.Loop = true;
			music.LoopOffset = 0.0;
			if (!GodotObject.IsInstanceValid(s_player))
			{
				s_player = new AudioStreamPlayer { Name = "VegetaBossMusic", Bus = "Master", VolumeDb = -80f, ProcessMode = Node.ProcessModeEnum.Always };
				tree.Root.AddChild(s_player);
			}
			s_player.Stop();
			s_player.Stream = music;
			s_track = track;
		}
		if (s_tree != null) { return; }
		s_mix = 0f;
		s_last = Time.GetTicksMsec();
		s_tree = tree;
		tree.ProcessFrame += Tick;
	}

	private static bool Fighting()
	{
		if (!GodotObject.IsInstanceValid(s_room) || !s_room.IsInsideTree() || s_room.IsQueuedForDeletion()) { return false; }
		if (RunManager.Instance != null && RunManager.Instance.IsAbandoned) { return false; }      // given up (also by the host): the game leaves the fight "in progress" behind the death screen
		bool now = CombatManager.Instance != null && CombatManager.Instance.IsInProgress;
		s_begun |= now;
		return now || !s_begun;
	}

	private static void Tick()
	{
		try
		{
			ulong now = Time.GetTicksMsec();
			float step = Math.Min(0.1f, (now - s_last) / 1000f);
			s_last = now;
			if (!GodotObject.IsInstanceValid(s_player)) { End(); return; }
			bool fight = Fighting(), on = fight && VegetaModConfig.BossMusic;
			s_mix = on ? Math.Min(1f, s_mix + step / FadeIn) : Math.Max(0f, s_mix - step / FadeOut);
			if (on && !s_player.Playing)
			{
				s_player.VolumeDb = -80f;
				s_player.Play();
				GD.Print("[Vegeta] Boss music: starts, " + s_track + ", " + s_player.Stream.GetLength().ToString("0.00") + " s, music slider " + VegetaMusicShare.Slider().ToString("0.00") + ".");
			}
			if (s_mix <= 0f)
			{
				if (!fight) { End(); return; }
				if (s_player.Playing) { s_player.Stop(); GD.Print("[Vegeta] Boss music: switched off."); }      // still fighting: the switch can bring it back
				VegetaMusicShare.Set(Me, 1f);
				return;
			}
			s_player.VolumeDb = VegetaMusicShare.TrackDb(s_mix);
			VegetaMusicShare.Set(Me, VegetaMusicShare.PartFor(s_mix));
		}
		catch (Exception ex)
		{
			End();
			VegetaLog.Caught(ex, "VegetaBossMusic.Tick");
		}
	}

	private static void End()
	{
		SceneTree tree = s_tree;
		if (tree == null) { return; }
		s_tree = null;
		s_room = null;
		s_mix = 0f;
		if (GodotObject.IsInstanceValid(tree)) { tree.ProcessFrame -= Tick; }
		if (GodotObject.IsInstanceValid(s_player)) { s_player.Stop(); }
		try { VegetaMusicShare.Set(Me, 1f); }
		catch (Exception ex) { VegetaLog.Caught(ex, "VegetaBossMusic.End"); }
		GD.Print("[Vegeta] Boss music: ends, the game's music is back.");
	}
}
