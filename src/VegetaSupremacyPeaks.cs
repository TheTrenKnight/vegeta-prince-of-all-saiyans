using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using VegetaMod.VegetaCode.Cards;

namespace VegetaMod.VegetaCode.Forms
{
	public static class VegetaSupremacyPeaks
	{
		public static Task GrantSupremacy(PlayerChoiceContext choiceContext, Player player, int amount, CardModel cardSource)
		{
			return VegetaFormMeters.GrantSupremacy(choiceContext, player, amount, cardSource);
		}
	}
}
