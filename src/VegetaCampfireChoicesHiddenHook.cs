// VegetaCampfireChoicesHiddenHook: game hook, prefix on NRestSiteRoom.HideChoices: hides Vegeta's rest-site picture together with
// the choices.

using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using VegetaMod.VegetaCode.Cards;

namespace VegetaMod.VegetaCode.Patches;

[HarmonyPatch(typeof(NRestSiteRoom), "HideChoices")]
public static class VegetaCampfireChoicesHiddenHook
{
	public static void Prefix(NRestSiteRoom __instance)
	{
		VegetaPatchCode.RestChoicesHidden(__instance);
	}
}
