using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using VegetaMod.VegetaCode.Cards.Uncommon;
using VegetaMod.VegetaCode.Ego;
using VegetaMod.VegetaCode.Helpers;
using VegetaMod.VegetaCode.Powers;
using VegetaMod.VegetaCode.Cards.Basic;
using VegetaMod.VegetaCode.Presentation;
using VegetaMod.VegetaCode.Forms;

namespace VegetaMod.VegetaCode.Cards
{
	public static class VegetaWaveChoice
	{

		private const CardKeyword Exhaust = (CardKeyword)1;

		public static int Stacks(Creature me)
		{
			VegetaBlutzWaveEnergyPower power = me.GetPower<VegetaBlutzWaveEnergyPower>();
			if (power != null)
			{
				return power.Progress;
			}
			return 0;
		}

		private static int Supremacy(Creature me)
		{
			VegetaSaiyanSupremacyPower power = me.GetPower<VegetaSaiyanSupremacyPower>();
			if (power != null)
			{
				return ((PowerModel)power).Amount;
			}
			return 0;
		}

		public static async Task RaiseTo(PlayerChoiceContext ctx, Creature me, CardModel source, int before, int after)
		{
			if (after > before)
			{
				await VegetaPowerCmd.Apply<VegetaBlutzWaveEnergyPower>(ctx, me, (decimal)(after - before), me, source, false);
			}
		}

		public static async Task ToHand(Player player, CardModel made)
		{
			bool full = player.PlayerCombatState != null && player.PlayerCombatState.Hand != null && player.PlayerCombatState.Hand.Cards != null && player.PlayerCombatState.Hand.Cards.Count >= CardPile.MaxCardsInHand;
			CardPileAddResult added = await VegetaPrideAndMutation.AddArtificialMutation(made, (PileType)(full ? 1 : 2), player, (CardPilePosition)1);
			if (full) { VegetaMod.VegetaCode.Characters.VegetaPileCounts.Show(added); }
		}

		public static Task WaveProgress(PlayerChoiceContext ctx, Player player, CardModel source, int add)
		{
			return VegetaBlutzWaveProgress.WaveProgress(ctx, player, source, add);
		}

		public static async Task PowerBallPlay(VegetaPowerBall card, PlayerChoiceContext ctx, CardPlay play)
		{
			await VegetaPowerBallPose.PowerBallPlay((CardModel)(object)card, ctx, play);
			await VegetaBlutzWaveEnergyHandler.AddMeterProgress(ctx, ((CardModel)card).Owner, (CardModel)(object)card, 1);
		}

		public static IEnumerable<CardKeyword> PowerBallKeywords(VegetaPowerBall card)
		{
			return (IEnumerable<CardKeyword>)(object)new CardKeyword[1] { (CardKeyword)1 };
		}
	}
}
