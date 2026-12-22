using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;

namespace VegetaMod.VegetaCode.Cards
{
	public static class VegetaCounterBlastPlay
	{
		public static Task CounterBlast(CardModel card, PlayerChoiceContext ctx, CardPlay play)
		{
			return VegetaCounterBlastTarget.CounterBlastOne(card, ctx, play);
		}
	}
}
