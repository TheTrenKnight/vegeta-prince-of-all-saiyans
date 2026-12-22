using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using VegetaMod.VegetaCode.Presentation;

namespace VegetaMod.VegetaCode.Cards
{
	public static class VegetaGreatApeFormPlay
	{
		public static Task GreatApeFormPlay(CardModel card, PlayerChoiceContext ctx, CardPlay cardPlay)
		{
			return VegetaGreatApeTransform.FormPlay(card, ctx, cardPlay);
		}
	}
}
