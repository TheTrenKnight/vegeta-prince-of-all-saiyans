using MegaCrit.Sts2.Core.Models;
using VegetaMod.VegetaCode.Cards;

namespace VegetaMod.VegetaCode.Ego
{
	public static class VegetaEgoTags
	{
		public static bool IsEgoCard(CardModel card)
		{
			return VegetaCardsTamagamiRestorationInterrogation.EgoCard(card);
		}
	}
}
