// VegetaEgoDisplay: Adds the Ego keyword to a card's shown keywords when the card has Ego (VegetaStartup.ShowBlutz).

using System.Collections.Generic;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models;
using VegetaMod.VegetaCode.Cards;
using VegetaMod.VegetaCode.Patches;

namespace VegetaMod.VegetaCode.Ego;

public static class VegetaEgoDisplay
{
	public static IEnumerable<CardKeyword> MergeEgo(CardModel card, IEnumerable<CardKeyword> intrinsicKeywords)
	{
		return VegetaStartup.ShowBlutz(card, intrinsicKeywords);
	}
}
