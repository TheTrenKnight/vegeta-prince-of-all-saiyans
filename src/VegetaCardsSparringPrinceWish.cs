using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using VegetaMod.VegetaCode.Cards.Rare;
using VegetaMod.VegetaCode.Cards.Uncommon;
using VegetaMod.VegetaCode.Compatibility;
using VegetaMod.VegetaCode.Helpers;
using VegetaMod.VegetaCode.Powers;
using VegetaMod.VegetaCode.Presentation;

namespace VegetaMod.VegetaCode.Cards
{
	public static class VegetaCardsSparringPrinceWish
	{
		public static async Task Sparring(CardModel card, PlayerChoiceContext ctx, CardPlay play)
		{
			await VegetaSaiyanSupremacyPower.TryGrantSupremacyAsync(ctx, card.Owner, 1, card);
			await CardPileCmd.Draw(ctx, card.DynamicVars["Draw"].BaseValue, card.Owner, false);
			await PlayerCmd.GainStars(card.DynamicVars["Stars"].BaseValue, card.Owner);
		}

		public static bool NoGlow(CardModel card)
		{
			return false;
		}

		public static Task Prince(CardModel card, PlayerChoiceContext ctx, CardPlay play)
		{
			return VegetaTurnEndFix.Prince(card, ctx, play);
		}

		public static IEnumerable<DynamicVar> WishVars(CardModel card)
		{
			return VegetaCardsTamagamiRestorationInterrogation.WishVars(card);
		}

		public static async Task Wish(CardModel card, PlayerChoiceContext ctx, CardPlay play)
		{
			Creature me = card.Owner.Creature;
			await VegetaPowerCmd.Apply<VegetaSurgingStrengthPower>(ctx, me, card.DynamicVars["StrengthTemp"].BaseValue, me, card, false);
			await VegetaBetaCompat.DamageFromCard(ctx, me, card.DynamicVars["HpLoss"].BaseValue, (ValueProp)6, me, card, play);
		}
	}
}
