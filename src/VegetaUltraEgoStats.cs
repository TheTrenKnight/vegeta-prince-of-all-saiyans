using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using VegetaMod.VegetaCode.Powers;
using VegetaMod.VegetaCode.Cards;

namespace VegetaMod.VegetaCode.Forms
{
	public static class VegetaUltraEgoStats
	{
		public const int UltraEgoStrength = 10;

		public const int UltraEgoPlating = 5;

		public const int DestroyerStrength = 15;

		public const int DestroyerPlating = 10;

		public static Task Sync(PowerModel form, Creature creature, CardModel cardSource)
		{
			return VegetaUltraEgoPercent.Sync(form, creature, cardSource);
		}

		public static Task OnRemoved(PowerModel form, Creature oldOwner)
		{
			return VegetaUltraEgoPercent.OnRemoved(form, oldOwner);
		}
	}
}
