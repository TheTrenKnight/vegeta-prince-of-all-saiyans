using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using VegetaMod.VegetaCode.Cards;

namespace VegetaMod.VegetaCode.Forms
{
	public static class VegetaBlutzWaveProgress
	{
		public static Task WaveProgress(PlayerChoiceContext ctx, Player player, CardModel source, int add)
		{
			return VegetaFormMeters.WaveProgress(ctx, player, source, add);
		}
	}
}
