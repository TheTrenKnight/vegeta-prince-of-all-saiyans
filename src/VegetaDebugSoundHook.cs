// VegetaDebugSoundHook: game hook, prefix on NDebugAudioManager.Play: in Vegeta's fights the missing blunt_attack.mp3 plays
// heavy_attack.mp3 instead (both base-game sounds).

using HarmonyLib;
using MegaCrit.Sts2.Core.Audio.Debug;
using VegetaMod.VegetaCode.Cards;

namespace VegetaMod.VegetaCode.Patches;

[HarmonyPatch(typeof(NDebugAudioManager), "Play")]
public static class VegetaDebugSoundHook
{
	public static bool _hasLoggedFallback;

	public static void Prefix(ref string streamName)
	{
		VegetaSmallCode.SfxFallback(ref streamName);
	}
}
