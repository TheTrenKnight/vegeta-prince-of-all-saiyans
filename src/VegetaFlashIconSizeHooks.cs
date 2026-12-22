// VegetaFlashIconSizeHooks: game hooks, postfixes on the relic flash, power applied and power flash effects: keeps their icons from
// drawing oversized.

using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Vfx;
using VegetaMod.VegetaCode.Cards;

namespace VegetaMod.VegetaCode.Patches;

[HarmonyPatch]
public static class VegetaFlashIconSizeHooks
{
	[HarmonyPatch(typeof(NRelicFlashVfx), "_Ready")]
	[HarmonyPostfix]
	public static void RelicFlashReadyPostfix(NRelicFlashVfx __instance)
	{
		VegetaSmallCode.RelicFlashReady(__instance);
	}

	[HarmonyPatch(typeof(NPowerAppliedVfx), "_Ready")]
	[HarmonyPostfix]
	public static void PowerAppliedReadyPostfix(NPowerAppliedVfx __instance)
	{
		ClampTextureRectScale(__instance, "Icon", 0.62f);
	}

	[HarmonyPatch(typeof(NPowerFlashVfx), "_Ready")]
	[HarmonyPostfix]
	public static void PowerFlashReadyPostfix(NPowerFlashVfx __instance)
	{
		VegetaSmallCode.PowerFlashReady(__instance);
	}

	private static void ClampTextureRectScale(Node owner, string nodePath, float maxScale)
	{
		VegetaSmallCode.ClampRect(owner, nodePath, maxScale);
	}
}
