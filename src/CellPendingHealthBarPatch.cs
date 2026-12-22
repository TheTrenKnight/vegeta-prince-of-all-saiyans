// CellPendingHealthBarPatch: game hook, postfix on NHealthBar.RefreshValues: recolours Cell's health bar while his Full Power
// transformation is pending (VegetaPatchCode.CellHpBar).

using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Combat;
using VegetaMod.VegetaCode.Cards;

namespace VegetaMod.VegetaCode.Patches;

[HarmonyPatch(typeof(NHealthBar), "RefreshValues")]
public static class CellPendingHealthBarPatch
{
	[HarmonyPostfix]
	public static void Postfix(NHealthBar __instance)
	{
		VegetaPatchCode.CellHpBar(__instance);
	}
}
