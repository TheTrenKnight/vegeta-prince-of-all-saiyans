using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using BaseLib.Utils;
using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using VegetaMod.VegetaCode.Characters;
using VegetaMod.VegetaCode.Compatibility;
using VegetaMod.VegetaCode.Ego;
using VegetaMod.VegetaCode.Helpers;
using VegetaMod.VegetaCode.Powers;
using VegetaMod.VegetaCode.Presentation;
using VegetaMod.VegetaCode.Patches;

namespace VegetaMod.VegetaCode.Cards
{
	public static class VegetaCardPlaysGeneral
	{
		private sealed class KiBox
		{
			public int Ki;
		}

		private static readonly ConditionalWeakTable<PowerModel, KiBox> MajinKi = new ConditionalWeakTable<PowerModel, KiBox>();

		public static async Task MajinEnergyPlay(CardModel card, PlayerChoiceContext ctx, CardPlay cardPlay)
		{
			Creature owner = card.Owner.Creature;
			await VegetaPowerCmd.Apply<VegetaMajinEnergyPower>(ctx, owner, card.DynamicVars["VegetaMajinEnergyPower"].BaseValue, owner, card, false);
			if (card.IsUpgraded)
			{
				VegetaMajinEnergyPower power = owner.GetPower<VegetaMajinEnergyPower>();
				if (power != null)
				{
					MajinKi.GetOrCreateValue((PowerModel)(object)power).Ki++;
				}
			}
		}

		public static async Task MajinEnergyTurnStart(PowerModel power, PlayerChoiceContext ctx, Player player)
		{
			if (player == power.Owner.Player)
			{
				int amount = power.Amount;
				KiBox box;
				int ki = (MajinKi.TryGetValue(power, out box) ? box.Ki : 0);
				if (amount > 0 || ki > 0)
				{
					Flash(power);
				}
				if (amount > 0)
				{
					await CardPileCmd.Draw(ctx, (decimal)amount, player, false);
				}
				if (ki > 0)
				{
					await PlayerCmd.GainStars((decimal)ki, player);
				}
			}
		}

		private static void Flash(PowerModel power)
		{
			VegetaPowerCode.FlashPower(power);
		}

		public static async Task DirtyFireworksPlay(CardModel card, PlayerChoiceContext ctx, CardPlay cardPlay)
		{
			Creature target = cardPlay.Target;
			if (target == null)
			{
				return;
			}
			IReadOnlyList<PowerModel> powers = target.Powers;
			bool fatalCounts = powers.All((PowerModel p) => p.ShouldOwnerDeathTriggerFatal());
			IEnumerable<List<DamageResult>> results = (await DamageCmd.Attack(((DynamicVar)card.DynamicVars.Damage).BaseValue).FromVegetaCard(card, cardPlay).Targeting(target)
				.WithHitVfxNode((Func<Creature, Node2D>)VegetaDirtyFireworksVfx.DirtyFireworksHit)
				.Execute(ctx)).Results;
			IEnumerable<DamageResult> source = results.SelectMany((List<DamageResult> r) => r);
			bool killed = source.Any((DamageResult r) => r.WasTargetKilled);
			if (fatalCounts && killed && card.CombatState != null)
			{
				Creature next = card.Owner.RunState.Rng.CombatTargets.NextItem<Creature>((IEnumerable<Creature>)card.CombatState.HittableEnemies);
				if (next != null)
				{
					await DamageCmd.Attack(((DynamicVar)card.DynamicVars.Damage).BaseValue).FromVegetaCard(card, cardPlay).Targeting(next)
						.WithHitVfxNode((Func<Creature, Node2D>)VegetaDirtyFireworksVfx.DirtyFireworksHit)
						.Execute(ctx);
				}
			}
		}

		public static async Task HighClassWarriorPlay(CardModel card, PlayerChoiceContext ctx, CardPlay cardPlay)
		{
			await VegetaPowerCmd.Apply<VegetaSurgingStrengthPower>(ctx, card.Owner.Creature, card.DynamicVars["Strength"].BaseValue, card.Owner.Creature, card, false);
		}

		public static async Task SaiyanWrathPlay(CardModel card, PlayerChoiceContext ctx, CardPlay cardPlay)
		{
			await VegetaRunAndUiHooks.StrCtx(ctx, card.Owner.Creature, card.DynamicVars["StrengthPower"].BaseValue, card.Owner.Creature, card, false);
		}

		public static async Task PotentialPlay(CardModel card, PlayerChoiceContext ctx, CardPlay cardPlay)
		{
			await VegetaSaiyanSupremacyPower.TryGrantSupremacyAsync(ctx, card.Owner, card.DynamicVars["Supremacy"].IntValue, card);
			if (card.Owner.PlayerCombatState.Hand.Cards.Count <= 0)
			{
				return;
			}
			IEnumerator<CardModel> enumerator = (await VegetaCardSelectHelper.FromHandSelectRangeAsync(ctx, card.Owner, 0, 1, (AbstractModel)(object)card)).GetEnumerator();
			using (IEnumerator<CardModel> enumerator2 = enumerator)
			{
				while (enumerator2.MoveNext())
				{
					CardModel item = enumerator2.Current;
					await VegetaBetaCompat.Exhaust(ctx, item, false, false);
				}
			}
		}

		public static async Task DiveKickPlay(CardModel card, PlayerChoiceContext ctx, CardPlay cardPlay)
		{
			await CommonActions.CardAttack(card, cardPlay, 1, (string)null, (string)null, (string)null).Execute(ctx);
			await CommonActions.CardBlock(card, cardPlay);
			await VegetaBlutzWaveEnergyHandler.AddMeterProgress(ctx, card.Owner, card, 1);
		}

		public static async Task SaiyanSpiritPlay(CardModel card, PlayerChoiceContext ctx, CardPlay cardPlay)
		{
			await CommonActions.CardBlock(card, cardPlay);
			await VegetaPowerCmd.Apply<VegetaTemporaryDexterityPower>(ctx, card.Owner.Creature, card.DynamicVars["Dexterity"].BaseValue, card.Owner.Creature, card, false);
		}

		public static async Task BidingRagePlay(CardModel card, PlayerChoiceContext ctx, CardPlay cardPlay)
		{
			await CommonActions.CardBlock(card, cardPlay);
			await VegetaBlutzWaveEnergyHandler.AddMeterProgress(ctx, card.Owner, card, 1);
		}

		public static Task BestBuddiesPlay(CardModel card, PlayerChoiceContext ctx, CardPlay cardPlay)
		{
			return VegetaCoop.BestBuddies(card, ctx, cardPlay);
		}

		public static async Task AllOutAttackPlay(CardModel card, PlayerChoiceContext ctx, CardPlay cardPlay)
		{
			await DamageCmd.Attack(((DynamicVar)card.DynamicVars.Damage).BaseValue).FromVegetaCard(card, cardPlay).Targeting(cardPlay.Target)
				.WithHitVfxNode((Func<Creature, Node2D>)VegetaCombatPresentation.CreateAllOutAttackHitVfx)
				.Execute(ctx);
			await VegetaPowerCmd.Apply<VulnerablePower>(ctx, card.Owner.Creature, ((DynamicVar)card.DynamicVars.Vulnerable).BaseValue, card.Owner.Creature, card, false);
		}

		public static async Task ReluctantPeacePlay(CardModel card, PlayerChoiceContext ctx, CardPlay cardPlay)
		{
			int ki = card.ResolveEnergyXValue() + card.DynamicVars["BonusKi"].IntValue;
			if (ki > 0)
			{
				await PlayerCmd.GainStars((decimal)ki, card.Owner);
			}
		}

	}
}
