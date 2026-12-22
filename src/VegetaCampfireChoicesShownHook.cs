// VegetaCampfireChoicesShownHook: game hook, prefix on NRestSiteRoom.ShowChoices: shows Vegeta's rest-site picture again with the
// choices.

using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using VegetaMod.VegetaCode.Cards;

namespace VegetaMod.VegetaCode.Patches;

[HarmonyPatch(typeof(NRestSiteRoom), "ShowChoices")]
public static class VegetaCampfireChoicesShownHook
{
	public static void Prefix(NRestSiteRoom __instance)
	{
		VegetaPatchCode.RestChoicesShown(__instance);
	}
}
