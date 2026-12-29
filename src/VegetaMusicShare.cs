// VegetaMusicShare: how much of the game's own music is let through while the mod plays a track of its own.

using System;
using System.Collections.Generic;
using Godot;
using MegaCrit.Sts2.Core.Nodes.Audio;
using MegaCrit.Sts2.Core.Saves;

namespace VegetaMod.VegetaCode.Patches;

internal static class VegetaMusicShare
{
	private static readonly Dictionary<string, float> s_parts = new Dictionary<string, float>();
	private static bool s_writing;
	private static float s_sentPart = 1f, s_sentSlider = -1f;

	/// <summary>How much of the game's own music is let through right now, for a volume set by anyone else (VegetaSelectMusicVolumePatch).</summary>
	internal static float GamePart => s_writing ? 1f : Least();

	/// <summary>The game's Music slider, 0-1.</summary>
	internal static float Slider()
	{
		return Math.Clamp(SaveManager.Instance?.SettingsSave?.VolumeBgm ?? 0.5f, 0f, 1f);
	}

	/// <summary>The volume of a track of ours that is <paramref name="mix"/> (0-1) faded in: the curve of the game's own sliders, squared.</summary>
	internal static float TrackDb(float mix)
	{
		float slider = Slider();
		return Mathf.LinearToDb(Math.Max(0.0001f, slider * slider * MathF.Sin(mix * Mathf.Pi / 2f)));
	}

	/// <summary>The game's part while a track of ours is <paramref name="mix"/> faded in. SetBgmVol squares what it is given, so the root goes in.</summary>
	internal static float PartFor(float mix)
	{
		return mix >= 1f ? 0f : MathF.Sqrt(MathF.Max(0f, MathF.Cos(mix * Mathf.Pi / 2f)));
	}

	/// <summary><paramref name="who"/> lets this much of the game's music through; 1 = done with it.</summary>
	internal static void Set(string who, float part)
	{
		if (part >= 1f) { s_parts.Remove(who); } else { s_parts[who] = part; }
		float least = Least(), slider = Slider();
		if (least == s_sentPart && (slider == s_sentSlider || least >= 1f)) { return; }
		s_sentPart = least;
		s_sentSlider = slider;
		NAudioManager game = NAudioManager.Instance;
		if (game == null || !GodotObject.IsInstanceValid(game)) { return; }
		s_writing = true;
		try { game.SetBgmVol(slider * least); }
		finally { s_writing = false; }
	}

	private static float Least()
	{
		float least = 1f;
		foreach (float part in s_parts.Values) { least = Math.Min(least, part); }
		return least;
	}
}
