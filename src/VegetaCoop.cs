using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using VegetaMod.VegetaCode.Cards.Uncommon;
using VegetaMod.VegetaCode.Powers;
using VegetaMod.VegetaCode.Forms;

namespace VegetaMod.VegetaCode.Cards
{
	public static class VegetaCoop
	{
		private sealed class Spent
		{
			public int Ki;
		}

		private static readonly ConditionalWeakTable<PowerModel, Spent> s_spent = new ConditionalWeakTable<PowerModel, Spent>();

		public static Task BestBuddies(CardModel card, PlayerChoiceContext ctx, CardPlay play)
		{
			return VegetaFormRules.BestBuddies(card, ctx, play);
		}

		public static Task Speech(CardModel card, PlayerChoiceContext ctx, CardPlay play)
		{
			return VegetaFormRules.Speech(card, ctx, play);
		}

		public static Task Bestow(CardModel card, PlayerChoiceContext ctx, CardPlay play)
		{
			return VegetaFormRules.Bestow(card, ctx, play);
		}

		public static async Task SideBySideKiSpent(PowerModel power, int amount, Player spender)
		{
			Creature me = power.Owner;
			if (amount <= 0 || me == null || !me.IsAlive || spender != me.Player)
			{
				return;
			}
			Spent s = s_spent.GetOrCreateValue(power);
			s.Ki += amount;
			int steps = s.Ki / 3;
			s.Ki -= steps * 3;
			if (steps <= 0)
			{
				return;
			}
			((VegetaPower)(object)power).FlashNow();
			decimal block = steps * 3 * power.Amount;
			foreach (Player p in power.CombatState.Players.Where(delegate(Player val)
			{
				return val != spender && val.Creature.IsAlive && val.Creature.Side == me.Side;
			}).ToList())
			{
				await CreatureCmd.GainBlock(p.Creature, block, (ValueProp)4, (CardPlay)null, true);
			}
			await GainPride(spender, steps * power.Amount);
		}

		private static Task GainPride(Player owner, int amount)
		{
			return VegetaFormMeters.GainPride(owner, amount);
		}
	}
}
