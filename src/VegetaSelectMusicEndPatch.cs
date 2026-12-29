using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Audio;

namespace VegetaMod.VegetaCode.Patches;

[HarmonyPatch(typeof(NAudioManager), "StopMusic")]
public static class VegetaSelectMusicEndPatch
{
	private static void Postfix()
	{
		VegetaSelectMusic.RunStarts();
	}
}
