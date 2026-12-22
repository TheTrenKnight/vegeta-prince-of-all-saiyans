using MegaCrit.Sts2.Core.Models;
using VegetaMod.VegetaCode.Cards;

namespace VegetaMod.VegetaCode.Forms
{
	public static class VegetaSs4Limit
	{

		public static bool Ss4Discount(PowerModel power, CardModel card, decimal cost, out decimal newCost)
		{
			return VegetaSs4Floor.Ss4Discount(power, card, cost, out newCost);
		}
	}
}
