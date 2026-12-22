// VegetaEgoHelper: Ego helpers: does a card have Ego; upgrade every Ego card in combat (used by Super Saiyan 4).

using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using VegetaMod.VegetaCode.Cards;
using VegetaMod.VegetaCode.Forms;
using VegetaMod.VegetaCode.Patches;

namespace VegetaMod.VegetaCode.Ego;

public static class VegetaEgoHelper
{
	public static bool HasEgo(CardModel card)
	{
		return VegetaSmallCode.HasEgo(card);
	}

	public static void UpgradeAllEgoCardsInCombat(Player player)
	{
		VegetaSs4Blutz.UpgradeAll(player);
	}
}
