using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using VegetaMod.VegetaCode.Characters;
using VegetaMod.VegetaCode.Helpers;
using VegetaMod.VegetaCode.Powers;

namespace VegetaMod.VegetaCode.Cards
{
	public static class VegetaCardsFearPowerBallGreatApe
	{
		public static async Task FearPlay(CardModel card, PlayerChoiceContext ctx, CardPlay cardPlay)
		{
			if (cardPlay.Target != null)
			{
				await VegetaPowerCmd.Apply<WeakPower>(ctx, cardPlay.Target, ((DynamicVar)card.DynamicVars.Weak).BaseValue, card.Owner.Creature, card, false);
				if (((DynamicVar)card.DynamicVars.Vulnerable).BaseValue > 0m)
				{
					await VegetaPowerCmd.Apply<VulnerablePower>(ctx, cardPlay.Target, ((DynamicVar)card.DynamicVars.Vulnerable).BaseValue, card.Owner.Creature, card, false);
				}
			}
		}

		public static async Task GreatApePlay(CardModel card, PlayerChoiceContext ctx, CardPlay cardPlay)
		{
			Creature creature = card.Owner.Creature;
			await VegetaUltraEgoTriggerHelper.RemoveAllTransformPowers(creature);
			await PowerCmd.Remove<VegetaGreatApePower>(creature);
			await VegetaPowerCmd.Apply<VegetaGreatApePower>(ctx, creature, 1m, creature, card, false);
			VegetaFormVisuals.Refresh(creature);
		}
	}
}
