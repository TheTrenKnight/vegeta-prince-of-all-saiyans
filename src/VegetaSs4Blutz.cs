using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using VegetaMod.VegetaCode.Cards;

namespace VegetaMod.VegetaCode.Forms
{
	public static class VegetaSs4Blutz
	{
		public static bool IsBlutzCard(CardModel card)
		{
			return VegetaFormRules.IsBlutzCard(card);
		}

		public static bool CanUpgrade(CardModel card)
		{
			if (card != null && IsBlutzCard(card) && !card.IsUpgraded)
			{
				return card.IsUpgradable;
			}
			return false;
		}

		public static void UpgradeAll(Player player)
		{
			VegetaSs4Plain.UpgradeAll(player);
		}
	}
}
