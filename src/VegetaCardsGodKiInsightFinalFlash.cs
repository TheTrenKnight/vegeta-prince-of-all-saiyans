using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using VegetaMod.VegetaCode.Helpers;
using VegetaMod.VegetaCode.Powers;

namespace VegetaMod.VegetaCode.Cards
{
	public static class VegetaCardsGodKiInsightFinalFlash
	{
		public static void InsightEgoUpgrade(CardModel card)
		{
			card.DynamicVars["Ego"].UpgradeValueBy(5m);
		}

		public static async Task InsightPlay(CardModel card, PlayerChoiceContext ctx, CardPlay cardPlay)
		{
			Creature creature = card.Owner.Creature;
			await VegetaPowerCmd.Apply<VegetaInsightUltraEgoPower>(ctx, creature, 1m, creature, card, false);
			await VegetaEgoPower.FromCard(ctx, card.Owner, card.DynamicVars["Ego"].BaseValue, card);
		}
	}
}
