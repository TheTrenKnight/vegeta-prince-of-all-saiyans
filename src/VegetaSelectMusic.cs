// Loudness: the file is levelled to -20 LUFS and plays at 0 dB through the game's Music slider (read here) and its Master slider
// (the bus).
// The game's music is turned down meanwhile (VegetaMusicShare). Anyone else setting that volume (the settings, the Gohan mod's
// music) gets it scaled the same way (VegetaSelectMusicVolumePatch), so two never play at once.

using System;
using Godot;
using MegaCrit.Sts2.Core.Nodes.Audio;
using VegetaMod.VegetaCode.Characters;
using VegetaMod.VegetaCode.Config;

namespace VegetaMod.VegetaCode.Patches;

public static class VegetaSelectMusic
{
	private const string Theme = "music/vegeta_select_theme.ogg";

	// seconds: the theme's fade in and out; how long the menu music stays down after a run starts (the game lets it fade out then)
	private const float FadeIn = 0.8f, FadeOut = 0.6f, RunStartHold = 2f;

	private static bool s_wanted;
	private static Control s_ui;              // the select screen's layer: gone or out of sight = no theme
	private static AudioStreamPlayer s_player;
	private static SceneTree s_tree;          // set while Tick is running
	private static float s_mix, s_hold;       // 0 = the game's music, 1 = the theme
	private static ulong s_last;

	// <summary>Vegeta is on show on this select screen (or not).
	internal static void Show(Control ui, bool on)
	{
		try
		{
			s_ui = ui;
			s_wanted = on && !VegetaModConfig.SelectMusicOff;
			if (s_wanted) { s_hold = 0f; Begin(ui); }
		}
		catch (Exception ex)
		{
			VegetaLog.Caught(ex, "VegetaSelectMusic.Show");
		}
	}

	/// <summary>A run is being set up: the theme fades out, and the menu music, which the game is ending, is not heard again.</summary>
	internal static void RunStarts()
	{
		if (s_tree != null) { s_hold = RunStartHold; }
		s_wanted = false;
	}

	private static void Begin(Control ui)
	{
		if (s_tree != null) { return; }
		SceneTree tree = ui.IsInsideTree() ? ui.GetTree() : null;
		if (tree == null || tree.Root == null || NAudioManager.Instance == null) { return; }
		if (!GodotObject.IsInstanceValid(s_player))
		{
			if (VegetaBasics.LoadSound(Theme) is not AudioStreamOggVorbis theme)
			{
				GD.Print("[Vegeta] Select music: the theme did NOT load (" + Theme + ").");
				return;
			}
			theme.Loop = true;
			theme.LoopOffset = 0.0;
			s_player = new AudioStreamPlayer { Name = "VegetaSelectMusic", Bus = "Master", Stream = theme, VolumeDb = -80f, ProcessMode = Node.ProcessModeEnum.Always };
			tree.Root.AddChild(s_player);
		}
		s_mix = 0f;
		s_last = Time.GetTicksMsec();
		s_tree = tree;
		tree.ProcessFrame += Tick;
		s_player.Play();
		GD.Print("[Vegeta] Select music: starts, " + s_player.Stream.GetLength().ToString("0.00") + " s, music slider " + VegetaMusicShare.Slider().ToString("0.00") + ".");
	}

	private static void Tick()
	{
		try
		{
			ulong now = Time.GetTicksMsec();
			float step = Math.Min(0.1f, (now - s_last) / 1000f);
			s_last = now;
			if (!GodotObject.IsInstanceValid(s_player)) { End(); return; }
			if (s_wanted && (!GodotObject.IsInstanceValid(s_ui) || !s_ui.IsVisibleInTree())) { s_wanted = false; }
			s_mix = s_wanted ? Math.Min(1f, s_mix + step / FadeIn) : Math.Max(0f, s_mix - step / FadeOut);
			// the theme's fade out first; after a run start the game's music waits until the menu music has ended
			if (!s_wanted && s_hold > 0f) { s_hold -= step; }
			else if (s_mix <= 0f && !s_wanted) { End(); return; }
			s_player.VolumeDb = VegetaMusicShare.TrackDb(s_mix);
			VegetaMusicShare.Set("select", s_hold > 0f ? 0f : VegetaMusicShare.PartFor(s_mix));
		}
		catch (Exception ex)
		{
			End();
			VegetaLog.Caught(ex, "VegetaSelectMusic.Tick");
		}
	}

	private static void End()
	{
		SceneTree tree = s_tree;
		if (tree == null) { return; }
		if (GodotObject.IsInstanceValid(tree)) { tree.ProcessFrame -= Tick; }
		s_hold = 0f;
		s_mix = 0f;
		if (GodotObject.IsInstanceValid(s_player)) { s_player.Stop(); }
		try { VegetaMusicShare.Set("select", 1f); }
		catch (Exception ex) { VegetaLog.Caught(ex, "VegetaSelectMusic.End"); }
		s_tree = null;
		GD.Print("[Vegeta] Select music: ends, the game's music is back.");
	}
}
