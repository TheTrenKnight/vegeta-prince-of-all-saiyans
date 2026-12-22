// VegetaCampfireRoomReadyHook: game hook, postfix on NRestSiteRoom._Ready: puts Vegeta's own picture at the rest site
// (VegetaHookWorks.RestRoom).

using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using VegetaMod.VegetaCode.Cards;

namespace VegetaMod.VegetaCode.Patches;

[HarmonyPatch(typeof(NRestSiteRoom), "_Ready")]
public static class VegetaCampfireRoomReadyHook
{

	private const string FallbackModelPath = "res://Vegeta/Images/Charui/vegeta_combat_model.png";

	public static void Postfix(NRestSiteRoom __instance)
	{
		VegetaPatchCode.RestSite(__instance);
	}
}
