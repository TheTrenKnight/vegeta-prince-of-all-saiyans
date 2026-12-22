using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using VegetaMod.VegetaCode.Powers;

namespace VegetaMod.VegetaCode.Cards
{
	public static class VegetaFinalExplosionCards
	{
		public static async Task FinalExplosionExhausted(CardModel card, PlayerChoiceContext ctx, CardModel exhausted, bool causedByEthereal)
		{
			if (exhausted == card && card.Owner != null)
			{
				await PlayerCmd.GainStars(card.DynamicVars["ExhaustKi"].BaseValue, card.Owner);
				await VegetaSaiyanSupremacyPower.TryGrantSupremacyAsync(ctx, card.Owner, card.DynamicVars["Supremacy"].IntValue, card);
			}
		}
	}
}
