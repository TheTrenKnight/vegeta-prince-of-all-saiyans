using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using VegetaMod.VegetaCode.Cards.Common;
using VegetaMod.VegetaCode.Helpers;
using VegetaMod.VegetaCode.Powers;
using VegetaMod.VegetaCode.Forms;

namespace VegetaMod.VegetaCode.Cards
{
	public static class VegetaTraining
	{
		public static bool InForm(Creature c)
		{
			if (c != null && !c.IsDead)
			{
				if (!c.HasPower<VegetaSuperSaiyanPower>())
				{
					return VegetaTransformRules.IsSuperVegeta(c);
				}
				return true;
			}
			return false;
		}

		public static async Task Gravity(CardModel card, PlayerChoiceContext ctx, CardPlay play)
		{
			Creature me = ((card.Owner != null) ? card.Owner.Creature : null);
			if (me != null)
			{
				await PlayerCmd.GainStars(card.DynamicVars["Stars"].BaseValue, card.Owner);
				if (InForm(me))
				{
					await VegetaPowerCmd.Apply<VegetaSurgingStrengthPower>(ctx, me, card.DynamicVars["StrengthTemp"].BaseValue, me, card, false);
				}
				await VegetaSaiyanSupremacyPower.TryGrantSupremacyAsync(ctx, card.Owner, 1, card);
			}
		}

		public static bool TrainingGlow(CardModel card)
		{
			if (!(card is VegetaGravityTraining))
			{
				return false;
			}
			try
			{
				return InForm((card.Owner != null) ? card.Owner.Creature : null);
			}
			catch (Exception __caught1) { VegetaMod.VegetaCode.Characters.VegetaLog.Caught(__caught1, "VegetaTraining");
				return false;
			}
		}

		public static Task Prince(CardModel card, PlayerChoiceContext ctx, CardPlay play)
		{
			return VegetaCardsSparringPrinceWish.Prince(card, ctx, play);
		}
	}
}
