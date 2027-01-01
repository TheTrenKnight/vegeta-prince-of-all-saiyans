// VegetaSoundVolume: how loud the mod's voices and its other sounds play.

using System;
using Godot;
using VegetaMod.VegetaCode.Characters;
using VegetaMod.VegetaCode.Config;

namespace VegetaMod.VegetaCode.Helpers;

public enum VegetaSoundKind { Effects, Voices, Aura }

public static class VegetaSoundVolume
{
	private const string VoiceBus = "VegetaModVoices", EffectBus = "VegetaModEffects", AuraSoundBus = "VegetaModAura", GameBus = "SFX";

	// what counts as a voice: the voice folder, and the oldest folder of the mod, "combat", whose clips are all Vegeta's own shouts
	private const string VoiceFolder = "res://Vegeta/Audio/voice/", ShoutFolder = "res://Vegeta/Audio/sfx/combat/";

	// the two clips of the voice folder without a voice: SSJ4 Gogeta's Big Bang Kamehameha shot and Gogeta's vanishing sound
	private const string ShotClip = VoiceFolder + "gogeta_big_bang_x100.wav", VanishClip = VoiceFolder + "gogeta_instant_transmission.wav";

	/// <summary>The bus a sound plays on. A clip without a path (the gravity room's hum, a looped copy) counts as an effect.</summary>
	public static StringName BusFor(AudioStream clip)
	{
		try
		{
			bool voice = IsVoice(clip == null ? null : clip.ResourcePath);
			VegetaSoundKind kind = voice ? VegetaSoundKind.Voices : VegetaSoundKind.Effects;
			if (Ready(kind)) { return Bus(kind); }
		}
		catch (Exception ex)
		{
			VegetaLog.Caught(ex, "VegetaSoundVolume.BusFor");
		}
		return GameBus;
	}

	/// <summary>The bus of the aura's sound.</summary>
	internal static StringName AuraBus() { return Ready(VegetaSoundKind.Aura) ? AuraSoundBus : GameBus; }

	private static string Bus(VegetaSoundKind kind) { return kind == VegetaSoundKind.Voices ? VoiceBus : kind == VegetaSoundKind.Aura ? AuraSoundBus : EffectBus; }

	internal static bool IsVoice(string path)
	{
		if (string.IsNullOrEmpty(path)) { return false; }
		if (path.StartsWith(ShoutFolder, StringComparison.Ordinal) || path.StartsWith(VegetaVoiceLanguage.Folder, StringComparison.Ordinal)) { return true; }
		return path.StartsWith(VoiceFolder, StringComparison.Ordinal) && path != ShotClip && path != VanishClip;
	}

	private static bool Ready(VegetaSoundKind kind)
	{
		string name = Bus(kind);
		if (AudioServer.GetBusIndex(name) >= 0) { return true; }
		if (AudioServer.GetBusIndex(GameBus) < 0) { return false; }
		AudioServer.AddBus(-1);   // at the end: a bus can only feed one that stands before it
		int bus = AudioServer.BusCount - 1;
		AudioServer.SetBusName(bus, name);
		AudioServer.SetBusSend(bus, GameBus);
		SetLevel(kind);
		return AudioServer.GetBusIndex(name) >= 0;
	}

	public static int Volume(VegetaSoundKind kind)
	{
		return Math.Clamp(kind == VegetaSoundKind.Voices ? VegetaModConfig.VoiceVolume : kind == VegetaSoundKind.Aura ? VegetaModConfig.AuraVolume : VegetaModConfig.EffectVolume, 0, 100);
	}

	/// <summary>Heard at all: not muted and not turned down to 0.</summary>
	public static bool Heard(VegetaSoundKind kind)
	{
		return Volume(kind) > 0 && !(kind == VegetaSoundKind.Voices ? VegetaModConfig.VoicesMuted : kind == VegetaSoundKind.Aura ? VegetaModConfig.AuraMuted : VegetaModConfig.EffectsMuted);
	}

	/// <summary>The slider was moved: the new volume also takes the mute off (unless it is 0).</summary>
	public static void SetVolume(VegetaSoundKind kind, int percent)
	{
		percent = Math.Clamp(percent, 0, 100);
		if (kind == VegetaSoundKind.Voices) { VegetaModConfig.VoiceVolume = percent; } else if (kind == VegetaSoundKind.Aura) { VegetaModConfig.AuraVolume = percent; } else { VegetaModConfig.EffectVolume = percent; }
		if (percent > 0) { SetMuted(kind, false); }
		else { Changed(kind); }
	}

	/// <summary>The mute: off again brings back the volume it had. A slider that stands at 0 comes back at half.</summary>
	public static void ToggleMute(VegetaSoundKind kind)
	{
		if (Heard(kind)) { SetMuted(kind, true); return; }
		if (Volume(kind) == 0) { SetVolume(kind, 50); return; }
		SetMuted(kind, false);
	}

	private static void SetMuted(VegetaSoundKind kind, bool muted)
	{
		if (kind == VegetaSoundKind.Voices) { VegetaModConfig.VoicesMuted = muted; } else if (kind == VegetaSoundKind.Aura) { VegetaModConfig.AuraMuted = muted; } else { VegetaModConfig.EffectsMuted = muted; }
		Changed(kind);
	}

	private static void Changed(VegetaSoundKind kind)
	{
		if (Ready(kind)) { SetLevel(kind); }
		BaseLib.Config.ModConfigRegistry.Get<VegetaModConfig>()?.SaveDebounced(500);   // once, half a second after the last change
	}

	// the same curve as the game's own sliders: the volume squared.
	private static void SetLevel(VegetaSoundKind kind)
	{
		int bus = AudioServer.GetBusIndex(Bus(kind));
		if (bus < 0) { return; }
		float part = Volume(kind) / 100f, loud = kind == VegetaSoundKind.Aura ? part * 2f : part * part;
		AudioServer.SetBusVolumeDb(bus, part > 0f ? Mathf.LinearToDb(loud) : -80f);
		AudioServer.SetBusMute(bus, !Heard(kind));
	}
}
