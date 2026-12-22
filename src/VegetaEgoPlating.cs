using System;
using System.Collections.Generic;
using System.Reflection;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using VegetaMod.VegetaCode.Cards.Rare;
using VegetaMod.VegetaCode.Ego;
using VegetaMod.VegetaCode.Helpers;
using VegetaMod.VegetaCode.Powers;
using VegetaMod.VegetaCode.Cards;
using VegetaMod.VegetaCode.Patches;

namespace VegetaMod.VegetaCode.Ego
{
	public static class VegetaEgoPlating
	{

		private static MethodInfo s_amountChanged;

		private static void Flash(PowerModel power)
		{
			VegetaPowerCode.FlashPower(power);
		}

		private static int Stacks(PowerModel power)
		{
			if (power.Amount >= 0)
			{
				return power.Amount;
			}
			return 0;
		}

		private static decimal PlatingPerEgoCard(VegetaPowerOfEgoPower power)
		{
			return VegetaEgoStacking.PlatingPerEgoCard(power);
		}

		public static async Task Play(CardModel card, PlayerChoiceContext ctx, CardPlay play)
		{
			Creature me = card.Owner.Creature;
			await VegetaPowerCmd.Apply<VegetaPowerOfEgoPower>(ctx, me, 1m, me, card, false);
			decimal extra = card.DynamicVars["Plating"].BaseValue - 2m;
			if (!(extra <= 0m) && me.HasPower<VegetaPowerOfEgoPower>())
			{
				await VegetaPowerCmd.Apply<VegetaPowerOfEgoBonusPlatingPower>(ctx, me, extra, me, card, false);
			}
		}

		public static void Show(VegetaPowerOfEgoPower power)
		{
			((PowerModel)power).DynamicVars["StrengthGain"].BaseValue = Stacks((PowerModel)(object)power);
			((PowerModel)power).DynamicVars["PlatingGain"].BaseValue = PlatingPerEgoCard(power);
			if (s_amountChanged == null)
			{
				s_amountChanged = VegetaGameInternals.PowerDisplayAmountChanged;
			}
			if (s_amountChanged != null)
			{
				s_amountChanged.Invoke(power, null);
			}
		}

		public static async Task EgoCardPlayed(PowerModel power, PlayerChoiceContext ctx, CardPlay play)
		{
			CardModel card = play.Card;
			if (card != null && !(card is VegetaPowerOfEgo) && card.Owner == power.Owner.Player && VegetaEgoHelper.HasEgo(card))
			{
				VegetaPowerOfEgoPower ego = (VegetaPowerOfEgoPower)(object)power;
				Flash(power);
				decimal strength = Stacks(power);
				decimal plating = PlatingPerEgoCard(ego);
				if (strength > 0m)
				{
					await VegetaPowerCmd.Apply<VegetaSurgingStrengthPower>(ctx, power.Owner, strength, power.Owner, (CardModel)null, false);
				}
				if (plating > 0m)
				{
					await VegetaPowerCmd.Apply<PlatingPower>(ctx, power.Owner, plating, power.Owner, (CardModel)null, false);
				}
			}
		}
	}
}
