// VegetaVoiceLanguage: which voices are heard, English or Japanese.
// The Japanese files are res://Vegeta/Audio/voice_jp/<the English file's name>; a line without one stays English. Only what this
// player hears.

using System;
using System.Collections.Generic;
using Godot;
using MegaCrit.Sts2.Core.Localization;
using VegetaMod.VegetaCode.Config;

namespace VegetaMod.VegetaCode.Helpers;

public enum VegetaVoiceTongue { Auto, English, Japanese }

public static class VegetaVoiceLanguage
{
	internal const string Folder = "res://Vegeta/Audio/voice_jp/";

	private static readonly Dictionary<string, string> s_japanese = new Dictionary<string, string>();

	public static bool Japanese => VegetaModConfig.VoiceLanguage == VegetaVoiceTongue.Japanese || (VegetaModConfig.VoiceLanguage == VegetaVoiceTongue.Auto && !GameInEnglish);

	private static bool GameInEnglish => LocManager.Instance == null || string.IsNullOrEmpty(LocManager.Instance.Language) || LocManager.Instance.Language == "eng";

	public static float FlashExtra => Japanese ? 0.65f : 0.2f;

	/// <summary>Dodoria's plea is longer in Japanese: his bubble stays, and Vegeta answers, this much later (seconds).</summary>
	public static float PleaExtra => Japanese ? 0.7f : 0f;

	/// <summary>Vegito's Japanese Potara line is 4.36 s long: his entrance line waits for its end (seconds).</summary>
	public static float PotaraExtra => 0.3f;

	/// <summary>The file to play for this one: the same, or its Japanese twin.</summary>
	public static string FileFor(string path)
	{
		if (!Japanese || !VegetaSoundVolume.IsVoice(path)) { return path; }
		string twin;
		if (!s_japanese.TryGetValue(path, out twin))
		{
			twin = Folder + path.Substring(path.LastIndexOf('/') + 1);
			if (!ResourceLoader.Exists(twin, "")) { twin = path; }
			s_japanese[path] = twin;
		}
		return twin;
	}

	internal static VegetaVoiceTongue Turn()
	{
		return Japanese ? VegetaVoiceTongue.English : VegetaVoiceTongue.Japanese;
	}
}
