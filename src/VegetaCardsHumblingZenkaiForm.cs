using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using VegetaMod.VegetaCode.Cards.Uncommon;
using VegetaMod.VegetaCode.Helpers;
using VegetaMod.VegetaCode.Powers;
using VegetaMod.VegetaCode.Cards.Rare;

namespace VegetaMod.VegetaCode.Cards
{
	public static class VegetaCardsHumblingZenkaiForm
	{
		public static async Task Humbling(CardModel card, PlayerChoiceContext ctx, CardPlay play)
		{
			Creature me = card.Owner.Creature;
			await PlayerCmd.GainStars(card.DynamicVars["Stars"].BaseValue, card.Owner);
			await VegetaPowerCmd.Apply<VegetaHumblingExperiencePower>(ctx, me, card.DynamicVars["Supremacy"].BaseValue, me, card, false);
		}

		public static async Task HyperTurn(PowerModel power, PlayerChoiceContext ctx, Player player)
		{
			if (power.Owner != null && player == power.Owner.Player && power.Amount > 0)
			{
				((VegetaPower)(object)power).FlashNow();
				await PlayerCmd.GainEnergy((decimal)power.Amount, player);
				await CardPileCmd.Draw(ctx, (decimal)power.Amount, player, false);
			}
		}

		public static async Task Zenkai(CardModel card, PlayerChoiceContext ctx, CardPlay play)
		{
			Creature me = card.Owner.Creature;
			await VegetaPowerCmd.Apply<VegetaZenkaiBoostPower>(ctx, me, 1m, me, card, false);
			VegetaZenkaiBoostPower p = me.GetPower<VegetaZenkaiBoostPower>();
			if (p != null)
			{
				await p.Check();
			}
		}

		public static IEnumerable<DynamicVar> FormVars(CardModel card)
		{
			return (IEnumerable<DynamicVar>)(object)new DynamicVar[1]
			{
				new DynamicVar("Stars", 2m)
			};
		}

		public static Task Form(CardModel card, PlayerChoiceContext ctx, CardPlay play)
		{
			Creature creature = card.Owner.Creature;
			return VegetaPowerCmd.Apply<VegetaPureRagePower>(ctx, creature, card.DynamicVars["Stars"].BaseValue, creature, card, false);
		}
	}
}
