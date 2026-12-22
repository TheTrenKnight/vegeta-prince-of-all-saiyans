using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using VegetaMod.VegetaCode.Cards;
using VegetaMod.VegetaCode.Patches;

namespace VegetaMod.VegetaCode.Helpers;

public static class VegetaCardSelectHelper
{
	public static Task<IEnumerable<CardModel>> FromHandSelectAsync(PlayerChoiceContext choiceContext, Player player, int cardsToPick, AbstractModel source)
	{
		return VegetaBasics.PickInHand(choiceContext, player, cardsToPick, source);
	}

	public static Task<IEnumerable<CardModel>> FromHandSelectRangeAsync(PlayerChoiceContext choiceContext, Player player, int minPick, int maxPick, AbstractModel source)
	{
		return VegetaBasics.PickInHandRange(choiceContext, player, minPick, maxPick, source);
	}

}
