// VegetaPileCounts: keeps the numbers on the draw, discard and exhaust pile icons right.
// The game's pile icon (NCombatCardPile) counts by itself: up one for CardAddFinished, down one for CardRemoveFinished, never past
// the real number. A card that moves between piles sets those off in its flight, and so does a new card that spills over from a full
// hand.

using System;
using System.Collections.Generic;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;

namespace VegetaMod.VegetaCode.Characters;

public static class VegetaPileCounts
{
	/// <summary>After new cards were put straight on the draw or discard pile: shows them and counts them, the game's own way. Only the
	/// player who owns the cards sees it (the game checks that). Not for cards that went to the hand.</summary>
	public static void Show(IReadOnlyList<CardPileAddResult> added)
	{
		if (added == null || added.Count == 0) { return; }
		try { CardCmd.PreviewCardPileAdd(added); }
		catch (Exception ex) { VegetaLog.Caught(ex, "VegetaPileCounts"); }
	}

	public static void Show(CardPileAddResult added)
	{
		Show(new CardPileAddResult[] { added });
	}

	/// <summary>After cards were put on a pile with nothing to show (a fusion's own deck, and Vegeta's piles when it ends): counts the
	/// icon up by that many. The icon never goes past the real number.</summary>
	public static void CountUp(CardPile pile, int cards)
	{
		if (pile == null) { return; }
		try { for (int i = 0; i < cards; i++) { pile.InvokeCardAddFinished(); } }
		catch (Exception ex) { VegetaLog.Caught(ex, "VegetaPileCounts"); }
	}
}
