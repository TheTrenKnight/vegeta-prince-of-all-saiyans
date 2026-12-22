using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using VegetaMod.VegetaCode.Cards.Ancient;
using VegetaMod.VegetaCode.Cards.Token;

namespace VegetaMod.VegetaCode.Cards
{
	public static class VegetaCardsPeakHakai
	{
		public static async Task PeakPlay(VegetaUltraEgoDestroyer card, PlayerChoiceContext ctx, CardPlay cardPlay)
		{
			await card.OnPlayBeforeHakai(ctx, cardPlay);
			await VegetaHakai.TryRetrieveToHand(((CardModel)card).Owner, (AbstractModel)(object)card);
		}

	}
}
