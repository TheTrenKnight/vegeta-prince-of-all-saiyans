using System;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using VegetaMod.VegetaCode.Helpers;
using VegetaMod.VegetaCode.Powers;
using VegetaMod.VegetaCode.Cards;

namespace VegetaMod.VegetaCode.Ego
{
	public static class VegetaEgoMultiplier
	{
		public static async Task Play(CardModel card, PlayerChoiceContext choiceContext, CardPlay cardPlay)
		{
			Creature creature = card.Owner.Creature;
			int multiplier = card.DynamicVars["EgoMultiplier"].IntValue;
			VegetaBeerusWisdomPower power = creature.GetPower<VegetaBeerusWisdomPower>();
			int total = Math.Max(multiplier, (power != null) ? ((PowerModel)power).Amount : 0);
			int ritualProgress = ((power != null) ? power.PrideProgressAtTurnStart : 0) + 1;
			if (power != null)
			{
				await PowerCmd.Remove<VegetaBeerusWisdomPower>(creature);
			}
			VegetaBeerusWisdomPower fresh = (VegetaBeerusWisdomPower)(object)((PowerModel)ModelDb.Power<VegetaBeerusWisdomPower>()).ToMutable(0);
			fresh.Configure(ritualProgress);
			await VegetaPowerCmd.Apply(choiceContext, (PowerModel)(object)fresh, creature, total, creature, card);
		}

		public static decimal EgoMultiplier(Creature creature)
		{
			decimal result = VegetaEgoPower.HpLossMultiplier(creature);
			VegetaBeerusWisdomPower vegetaBeerusWisdomPower = ((creature == null) ? null : creature.GetPower<VegetaBeerusWisdomPower>());
			if (vegetaBeerusWisdomPower != null && !vegetaBeerusWisdomPower.EgoOver && ((PowerModel)vegetaBeerusWisdomPower).Amount > 1)
			{
				result *= (decimal)((PowerModel)vegetaBeerusWisdomPower).Amount;
			}
			return result;
		}
	}
}
