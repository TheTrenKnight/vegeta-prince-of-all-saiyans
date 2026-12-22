// VegetaEgoCardFaceHook: game hook, postfix on NCard subscribe / unsubscribe: redraws a card face when its Ego state changes.

using System;
using System.Runtime.CompilerServices;
using HarmonyLib;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Cards;
using VegetaMod.VegetaCode.Cards;

namespace VegetaMod.VegetaCode.Patches;

public static class VegetaEgoCardFaceHook
{
	[HarmonyPatch(typeof(NCard), "SubscribeToModel")]
	public static class Subscribe
	{
		public static void Postfix(NCard __instance, CardModel? model)
		{
			if (model != null && __instance.IsInsideTree())
			{
				Action handler = GetHandler(__instance);
				model.KeywordsChanged -= handler;
				model.KeywordsChanged += handler;
			}
		}
	}

	[HarmonyPatch(typeof(NCard), "UnsubscribeFromModel")]
	public static class Unsubscribe
	{
		public static void Postfix(NCard __instance, CardModel? model)
		{
			if (model != null)
			{
				model.KeywordsChanged -= GetHandler(__instance);
			}
		}
	}

	public static readonly ConditionalWeakTable<NCard, Action> Handlers = new ConditionalWeakTable<NCard, Action>();

	private static Action GetHandler(NCard card)
	{
		return VegetaSmallCode.FaceHandler(card);
	}
}
