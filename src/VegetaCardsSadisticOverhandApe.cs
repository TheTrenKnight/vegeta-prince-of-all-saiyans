using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Enchantments;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using VegetaMod.VegetaCode.Characters;
using VegetaMod.VegetaCode.Compatibility;
using VegetaMod.VegetaCode.Helpers;
using VegetaMod.VegetaCode.Powers;

namespace VegetaMod.VegetaCode.Cards
{
	public static class VegetaCardsSadisticOverhandApe
	{
		public static Task Sadistic(CardModel card, PlayerChoiceContext ctx, CardPlay play)
		{
			Creature creature = card.Owner.Creature;
			return VegetaPowerCmd.Apply<VegetaSadistPower>(ctx, creature, card.DynamicVars["Damage"].BaseValue, creature, card, false);
		}

		public static async Task Overhand(CardModel card, PlayerChoiceContext ctx, CardPlay play)
		{
			await DamageCmd.Attack(((DynamicVar)card.DynamicVars.Damage).BaseValue).FromVegetaCard(card, play).Targeting(play.Target)
				.Execute(ctx);
		}

		public static Task OverhandCombatStart(CardModel card)
		{
			VegetaMod.VegetaCode.Cards.Uncommon.VegetaPowerfulOverhandStrike own = card as VegetaMod.VegetaCode.Cards.Uncommon.VegetaPowerfulOverhandStrike;
			if (own == null || card.CombatState == null || own.VigorGiven)
			{
				return Task.CompletedTask;
			}
			own.VigorGiven = true;
			if (card.Enchantment != null)
			{
				own.VigorOwn = true;
				return Task.CompletedTask;
			}
			EnchantmentModel val = (EnchantmentModel)(object)ModelDb.Enchantment<Vigorous>();
			if (val.CanEnchant(card))
			{
				CardCmd.Enchant<Vigorous>(card, VegetaMod.VegetaCode.Cards.Uncommon.VegetaPowerfulOverhandStrike.Vigor);
			}
			return Task.CompletedTask;
		}

		public static Task OverhandEntered(CardModel card, CardModel entered)
		{
			if (entered != card)
			{
				return Task.CompletedTask;
			}
			return OverhandCombatStart(card);
		}

		public static async Task Ape(CardModel card, PlayerChoiceContext ctx, CardPlay play)
		{
			int hits = (int)card.DynamicVars["Hits"].BaseValue;
			await DamageCmd.Attack(((DynamicVar)card.DynamicVars.Damage).BaseValue).WithHitCount(hits).FromVegetaCard(card, play)
				.TargetingAllOpponents(card.CombatState)
				.WithHitFx((string)null, (string)null, "blunt_attack.mp3")
				.Execute(ctx);
			Creature me = card.Owner.Creature;
			if (me != null && me.IsAlive)
			{
				await VegetaPowerCmd.Apply<NoDrawPower>(ctx, me, 1m, me, card, false);
			}
		}

		public static async Task MeVegetaTurn(PowerModel power, PlayerChoiceContext ctx, Player player)
		{
			if (power.Owner == null || player != power.Owner.Player || power.Amount <= 0 || power.Owner.IsDead)
			{
				return;
			}
			((VegetaPower)(object)power).FlashNow();
			IEnumerable<CardModel> drawn = await CardPileCmd.Draw(ctx, (decimal)power.Amount, player, false);
			if (drawn == null)
			{
				return;
			}
			foreach (CardModel item in drawn.ToList())
			{
				if (item != null && !item.EnergyCost.CostsX)
				{
					item.EnergyCost.AddThisTurnOrUntilPlayed(-1, true);
				}
			}
		}
	}
}
