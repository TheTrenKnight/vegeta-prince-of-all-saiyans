using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using BaseLib.Utils;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using VegetaMod.VegetaCode.Compatibility;
using VegetaMod.VegetaCode.Ego;
using VegetaMod.VegetaCode.Helpers;
using VegetaMod.VegetaCode.Powers;
using VegetaMod.VegetaCode.Patches;

namespace VegetaMod.VegetaCode.Cards
{
	public static class VegetaCardsWoundedPrideArmorUppercut
	{
		private static readonly ConditionalWeakTable<PowerModel, int[]> ArmorCopies;

		private static readonly LocString DiscardDrawnPrompt;

		private static void Flash(PowerModel power)
		{
			VegetaPowerCode.FlashPower(power);
		}

		public static Task FightTogetherStarsSpent(PowerModel power, int amount, Player spender)
		{
			return VegetaCoop.SideBySideKiSpent(power, amount, spender);
		}

		public static async Task WoundedPridePlay(CardModel card, PlayerChoiceContext ctx, CardPlay cardPlay)
		{
			Creature me = card.Owner.Creature;
			await VegetaPowerCmd.Apply<WeakPower>(ctx, me, ((DynamicVar)card.DynamicVars.Weak).BaseValue, me, card, false);
			await VegetaPowerCmd.Apply<VulnerablePower>(ctx, me, ((DynamicVar)card.DynamicVars.Vulnerable).BaseValue, me, card, false);
			await VegetaPowerCmd.Apply<VegetaVindictiveResurgencePower>(ctx, me, card.DynamicVars["VegetaVindictiveResurgencePower"].BaseValue, me, card, false);
			await PlayerCmd.GainStars(card.DynamicVars["KiGain"].BaseValue, card.Owner);
			PlayerCmd.EndTurn(card.Owner, false, (Func<Task>)null);
		}

		public static async Task BattleArmorPlay(CardModel card, PlayerChoiceContext ctx, CardPlay cardPlay)
		{
			Creature me = card.Owner.Creature;
			await VegetaPowerCmd.Apply<VegetaBattleArmorPower>(ctx, me, card.DynamicVars["VegetaBattleArmorPower"].BaseValue, me, card, false);
			VegetaBattleArmorPower power = me.GetPower<VegetaBattleArmorPower>();
			if (power == null)
			{
				return;
			}
			ConditionalWeakTable<PowerModel, int[]> armorCopies = ArmorCopies;
			armorCopies.GetValue((PowerModel)(object)power, (PowerModel k) => new int[1])[0]++;
		}

		public static async Task BattleArmorTurnStart(PowerModel power, PlayerChoiceContext ctx, Player player)
		{
			if (player != power.Owner.Player)
			{
				return;
			}
			Flash(power);
			await CreatureCmd.GainBlock(power.Owner, (decimal)power.Amount, (ValueProp)4, (CardPlay)null, false);
			ConditionalWeakTable<PowerModel, int[]> armorCopies = ArmorCopies;
			int copies = Math.Max(1, armorCopies.GetValue(power, (PowerModel k) => new int[1])[0]);
			await PlayerCmd.GainStars((decimal)copies, player);
		}

		public static async Task DivineTrainingPlay(CardModel card, PlayerChoiceContext ctx, CardPlay cardPlay)
		{
			Player owner = card.Owner;
			IEnumerable<CardModel> got = await CardPileCmd.Draw(ctx, (decimal)card.DynamicVars["Draw"].IntValue, owner, false);
			List<CardModel> drawn = (got ?? Enumerable.Empty<CardModel>()).Where((CardModel c) => c != null && owner.PlayerCombatState.Hand.Cards.Contains(c)).ToList();
			List<CardModel> source = drawn;
			int skills = source.Count((CardModel c) => (int)c.Type == 2);
			if (drawn.Count > 0)
			{
				CardModel pick = null;
				if (drawn.Count == 1)
				{
					pick = drawn[0];
				}
				else
				{
					IEnumerable<CardModel> chosen = await CardSelectCmd.FromHandForDiscard(ctx, owner, new CardSelectorPrefs(DiscardDrawnPrompt, 1), (Func<CardModel, bool>)((CardModel c) => drawn.Contains(c)), (AbstractModel)(object)card);
					if (chosen != null)
					{
						pick = chosen.FirstOrDefault();
					}
				}
				if (pick != null)
				{
					await CardCmd.Discard(ctx, pick);
				}
			}
			if (skills > 0)
			{
				await VegetaSaiyanPrideHandler.AddProgressAndResolve(ctx, owner, card, skills);
			}
		}

		public static async Task HighSpeedImpactPlay(CardModel card, PlayerChoiceContext ctx, CardPlay cardPlay)
		{
			await DamageCmd.Attack(((DynamicVar)card.DynamicVars.Damage).BaseValue).FromVegetaCard(card, cardPlay).TargetingAllOpponents(card.CombatState)
				.WithHitFx("vfx/vfx_heavy_blunt", (string)null, "blunt_attack.mp3")
				.WithHitVfxSpawnedAtBase()
				.Execute(ctx);
			await VegetaPowerCmd.Apply<VulnerablePower>(ctx, (IEnumerable<Creature>)card.CombatState.HittableEnemies, ((DynamicVar)card.DynamicVars.Vulnerable).BaseValue, card.Owner.Creature, card, false);
		}

		public static async Task UppercutPlay(CardModel card, PlayerChoiceContext ctx, CardPlay cardPlay)
		{
			await CommonActions.CardAttack(card, cardPlay, 1, (string)null, (string)null, (string)null).Execute(ctx);
			if (cardPlay.Target != null && !cardPlay.Target.IsDead)
			{
				await VegetaPowerCmd.Apply<WeakPower>(ctx, cardPlay.Target, ((DynamicVar)card.DynamicVars.Weak).BaseValue, card.Owner.Creature, card, false);
			}
			await VegetaBlutzWaveEnergyHandler.AddMeterProgress(ctx, card.Owner, card, 1);
		}

		static VegetaCardsWoundedPrideArmorUppercut()
		{
			ArmorCopies = new ConditionalWeakTable<PowerModel, int[]>();
			DiscardDrawnPrompt = new LocString("combat_messages", "VEGETAMOD_DIVINE_TRAINING_DISCARD");
		}
	}
}
