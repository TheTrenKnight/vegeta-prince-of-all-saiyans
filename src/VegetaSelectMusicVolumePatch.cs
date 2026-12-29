// VegetaSelectMusicVolumePatch: game hook, prefix on NAudioManager.SetBgmVol: while Vegeta's select theme (VegetaSelectMusic) or a
// boss track (VegetaBossMusic) plays, a music volume set by the settings screen or another mod is scaled like the theme's own, so
// the menu music does not come back under it.

using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Audio;

namespace VegetaMod.VegetaCode.Patches;

[HarmonyPatch(typeof(NAudioManager), "SetBgmVol")]
public static class VegetaSelectMusicVolumePatch
{
	private static void Prefix(ref float volume)
	{
		volume *= VegetaMusicShare.GamePart;
	}
}
