// VegetaBetaPileBridge: the beta (v0.113.0) half of the result-pile bridge in VegetaGameVersionBridges.
// A card with IVegetaResultPile goes to its pile at the bottom, as the game's own GetResultLocationForCardPlay places every card.

using System.Runtime.CompilerServices;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models;

namespace VegetaMod.VegetaCode.Compatibility;

public static class VegetaBetaPileBridge
{
	[MethodImpl(MethodImplOptions.NoInlining)]
	public static HarmonyMethod Prefix()
	{
		return new HarmonyMethod(typeof(VegetaBetaPileBridge), nameof(LocationPrefix));
	}

	private static bool LocationPrefix(CardModel __instance, ref CardLocation __result)
	{
		if (__instance is IVegetaResultPile pile)
		{
			__result = new CardLocation(__instance.Owner, pile.VegetaResultPile, CardPilePosition.Bottom);
			return false;
		}
		return true;
	}
}
