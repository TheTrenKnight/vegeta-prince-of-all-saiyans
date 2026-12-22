// VegetaAudio: Vegeta's sound helpers: load a sound from Vegeta/Audio, play a one-shot, play a sound effect or a voice line.

using Godot;
using VegetaMod.VegetaCode.Cards;
using VegetaMod.VegetaCode.Patches;

namespace VegetaMod.VegetaCode.Helpers;

public static class VegetaAudio
{
	private const string Dir = "res://Vegeta/Audio/";

	public static AudioStreamPlayer _voicePlayer;

	public static AudioStream Load(string name)
	{
		return VegetaBasics.LoadSound(name);
	}

	public static AudioStreamPlayer Spawn(AudioStream stream, float volumeDb)
	{
		return VegetaBasics.PlayOnce(stream, volumeDb);
	}

	public static void PlaySfx(string name, float volumeDb = 0f)
	{
		VegetaSmallCode.Sfx(name, volumeDb);
	}

	public static void PlayVoice(string name, float volumeDb = 0f)
	{
		VegetaSmallCode.Voice(name, volumeDb);
	}
}
