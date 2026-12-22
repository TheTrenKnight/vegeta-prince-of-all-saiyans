using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using VegetaMod.VegetaCode.Forms;

namespace VegetaMod.VegetaCode.Cards
{
	public static class VegetaFormPlays
	{
		private const string KiIcon = "vegeta_ki_aura_power.png";

		public static Task UltraEgo(CardModel card, PlayerChoiceContext ctx, CardPlay play)
		{
			return VegetaFormMeters.UltraEgo(card, ctx, play);
		}

		public static Task Awakening(CardModel card, PlayerChoiceContext ctx, CardPlay play)
		{
			return VegetaAwakeningCard.Awakening(card, ctx, play);
		}

	}
}
