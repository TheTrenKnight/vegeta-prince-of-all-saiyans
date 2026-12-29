using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using BaseLib.Utils;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using VegetaMod.VegetaCode.Cards.Common;
using VegetaMod.VegetaCode.Cards.Rare;
using VegetaMod.VegetaCode.Cards.Token;
using VegetaMod.VegetaCode.Cards.Uncommon;
using VegetaMod.VegetaCode.Helpers;
using VegetaMod.VegetaCode.Powers;
using VegetaMod.VegetaCode.Ego;
using VegetaMod.VegetaCode.Patches;

namespace VegetaMod.VegetaCode.Cards
{
	public static class VegetaEgoCards
	{
		private static CardKeyword Ego => VegetaEgoKeyword.Ego;

		private const CardKeyword Exhaust = (CardKeyword)1;

		private static Task GiveEgo(PlayerChoiceContext ctx, CardModel card, decimal amount)
		{
			return VegetaEgoPower.FromCard(ctx, card.Owner, amount, card);
		}

		private static decimal Var(CardModel card, string name)
		{
			return card.DynamicVars[name].BaseValue;
		}

		private static void Flash(PowerModel power)
		{
			VegetaPowerCode.FlashPower(power);
		}

		private static int OtherHandCards(CardModel card)
		{
			int num = 0;
			foreach (CardModel card2 in card.Owner.PlayerCombatState.Hand.Cards)
			{
				if (card2 != card)
				{
					num++;
				}
			}
			return num;
		}

		public static bool IsEgoCard(CardModel card)
		{
			return VegetaEgoTags.IsEgoCard(card);
		}

		private static IEnumerable<CardKeyword> Plus(IEnumerable<CardKeyword> keywords, CardKeyword extra)
		{
			List<CardKeyword> list = ((keywords == null) ? new List<CardKeyword>() : new List<CardKeyword>(keywords));
			if (!list.Contains(extra))
			{
				list.Add(extra);
			}
			return list;
		}

		public static IEnumerable<CardKeyword> WithEgo(CardModel card, IEnumerable<CardKeyword> keywords)
		{
			try
			{
				if (IsEgoCard(card))
				{
					return Plus(keywords, VegetaEgoKeyword.Ego);
				}
				if (!card.IsMutable) { return keywords; }
				if (card.Owner == null || card.Owner.PlayerCombatState == null || card.Keywords == null || !card.Keywords.Contains(VegetaEgoKeyword.Ego))
				{
					return keywords;
				}
				if (keywords.Contains(VegetaEgoKeyword.Ego))
				{
					return keywords;
				}
				return Plus(keywords, VegetaEgoKeyword.Ego);
			}
			catch (Exception __caught1) { VegetaMod.VegetaCode.Characters.VegetaLog.Caught(__caught1, "VegetaEgoCards");
				return keywords;
			}
		}

		public static IEnumerable<CardKeyword> UnleashedKeywords(VegetaEgoBoost card)
		{
			return (IEnumerable<CardKeyword>)(object)new CardKeyword[2]
			{
				(CardKeyword)1,
				VegetaEgoKeyword.Ego
			};
		}

		public static async Task Provoke(CardModel card, PlayerChoiceContext ctx, CardPlay play)
		{
			Creature me = card.Owner.Creature;
			await VegetaRunAndUiHooks.StrCtx(ctx, me, Var(card, "Strength"), me, card, false);
			await GiveEgo(ctx, card, 8m);
		}

		public static async Task Mutation(CardModel card, PlayerChoiceContext ctx, CardPlay play)
		{
			VegetaIAmTheHypePower mutation = (VegetaIAmTheHypePower)(object)((PowerModel)ModelDb.Power<VegetaIAmTheHypePower>()).ToMutable(0);
			mutation.Configure(Var(card, "BonusDamage"));
			Creature me = card.Owner.Creature;
			await VegetaPowerCmd.Apply(ctx, (PowerModel)(object)mutation, me, 1m, me, card);
			await GiveEgo(ctx, card, Var(card, "Ego"));
		}

		public static async Task EgoBlast(CardModel card, PlayerChoiceContext ctx, CardPlay play)
		{
			await CommonActions.CardAttack(card, play, 1, (string)null, (string)null, (string)null).Execute(ctx);
			await GiveEgo(ctx, card, 6m);
		}

		public static async Task Charge(CardModel card, PlayerChoiceContext ctx, CardPlay play)
		{
			await CardPileCmd.Draw(ctx, Var(card, "Draw"), card.Owner, false);
			await GiveEgo(ctx, card, Var(card, "Ego"));
		}

		public static Task Unleashed(CardModel card, PlayerChoiceContext ctx, CardPlay play)
		{
			int num = OtherHandCards(card);
			if (num != 0)
			{
				return GiveEgo(ctx, card, 4 * num);
			}
			return Task.CompletedTask;
		}

		public static Task FinalShine(VegetaFinalShineAttack card, PlayerChoiceContext ctx, CardPlay play)
		{
			return VegetaCardsTamagamiRestorationInterrogation.FinalShine(card, ctx, play);
		}

		public static bool FinalShineNoGlow(VegetaFinalShineAttack card)
		{
			return false;
		}

		public static async Task MutationBefore(PowerModel power, CardPlay play)
		{
			VegetaIAmTheHypePower p = (VegetaIAmTheHypePower)(object)power;
			CardModel card = play.Card;
			if (card == null || card.Owner != power.Owner.Player || (int)card.Type != 1)
			{
				return;
			}
			if (p._nextAttackCard != null && card != p._nextAttackCard)
			{
				if (p._temporaryStrengthApplied)
				{
					await MutationStrength(p, power.Owner, false);
				}
				p._nextAttackCard = null;
			}
			if (p._nextAttackCard == null)
			{
				p._nextAttackCard = card;
				await MutationStrength(p, power.Owner, true);
			}
		}

		private static async Task MutationStrength(VegetaIAmTheHypePower p, Creature who, bool on)
		{
			if (!(p._damageBonus <= 0m))
			{
				await VegetaRunAndUiHooks.Str(who, on ? p._damageBonus : (-p._damageBonus), who, null, true);
				p._temporaryStrengthApplied = on;
			}
		}

		public static Task EchoTurnStart(VegetaNaturalConfidencePower power, PlayerChoiceContext ctx, Player player)
		{
			return VegetaCardsTamagamiRestorationInterrogation.ConfidenceTurnStart(power, ctx, player);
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

		public static Task WaveProgress(PlayerChoiceContext ctx, Player player, CardModel source, int add)
		{
			return VegetaWaveChoice.WaveProgress(ctx, player, source, add);
		}
	}
}
