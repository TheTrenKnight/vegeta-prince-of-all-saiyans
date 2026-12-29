using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using BaseLib.Utils;
using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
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
using VegetaMod.VegetaCode.Forms;

namespace VegetaMod.VegetaCode.Cards
{
	public static class VegetaCardPlays
	{
		private static Creature Me(CardModel card)
		{
			return card.Owner.Creature;
		}

		private static decimal Num(CardModel card, string name)
		{
			return card.DynamicVars[name].BaseValue;
		}

		private static Task Vulnerable(CardModel card, PlayerChoiceContext ctx, Creature target)
		{
			return VegetaPowerCmd.Apply<VulnerablePower>(ctx, target, ((DynamicVar)card.DynamicVars.Vulnerable).BaseValue, Me(card), card, false);
		}

		private static Task Weak(CardModel card, PlayerChoiceContext ctx, Creature target)
		{
			return VegetaPowerCmd.Apply<WeakPower>(ctx, target, ((DynamicVar)card.DynamicVars.Weak).BaseValue, Me(card), card, false);
		}

		private static Task Stars(CardModel card)
		{
			return PlayerCmd.GainStars(Num(card, "Stars"), card.Owner);
		}

		public static Task GravityTraining(CardModel card, PlayerChoiceContext ctx, CardPlay play)
		{
			return VegetaTraining.Gravity(card, ctx, play);
		}

		public static async Task TimeChamber(CardModel card, PlayerChoiceContext ctx, CardPlay play)
		{
			VegetaRoomOfSpiritAndTimePower nextTurn = (VegetaRoomOfSpiritAndTimePower)(object)((PowerModel)ModelDb.Power<VegetaRoomOfSpiritAndTimePower>()).ToMutable(0);
			nextTurn.Configure(2m, 0m, Num(card, "Draw"));
			Creature me = Me(card);
			await VegetaTransformRules.ChamberApply(ctx, (PowerModel)(object)nextTurn, me, 1m, me, card, false);
			await VegetaSaiyanSupremacyPower.TryGrantSupremacyAsync(ctx, card.Owner, 2, card);
		}

		public static Task IntenseSparring(CardModel card, PlayerChoiceContext ctx, CardPlay play)
		{
			return VegetaCardsSparringPrinceWish.Sparring(card, ctx, play);
		}

		public static Task MajinForm(CardModel card, PlayerChoiceContext ctx, CardPlay play)
		{
			return VegetaFormRules.MajinForm(card, ctx, play);
		}

		public static Task LegendarySuperSaiyan(CardModel card, PlayerChoiceContext ctx, CardPlay play)
		{
			return VegetaFormRules.LegendarySuperSaiyan(card, ctx, play);
		}

		public static Task IAmTheHype(CardModel card, PlayerChoiceContext ctx, CardPlay play)
		{
			return VegetaEgoCards.Mutation(card, ctx, play);
		}

		public static Task EgoBoost(CardModel card, PlayerChoiceContext ctx, CardPlay play)
		{
			return VegetaEgoCards.Unleashed(card, ctx, play);
		}

		public static Task FamilyOuting(CardModel card, PlayerChoiceContext ctx, CardPlay play)
		{
			return VegetaCardsOutingExtenderKiBlast.Outing(card, ctx, play);
		}

		public static async Task PrincesRampage(CardModel card, PlayerChoiceContext ctx, CardPlay play)
		{
			Creature me = Me(card);
			await VegetaPowerCmd.Apply<VegetaBerserkRampagePower>(ctx, me, 1m, me, card, false);
		}

		public static async Task ComradeInBattle(CardModel card, PlayerChoiceContext ctx, CardPlay play)
		{
			Creature me = Me(card);
			await VegetaPowerCmd.Apply<VegetaComradeInBattlePower>(ctx, me, 1m, me, card, false);
		}

		public static async Task SaiyanPride(CardModel card, PlayerChoiceContext ctx, CardPlay play)
		{
			await CommonActions.CardBlock(card, play);
			await CreatureCmd.Heal(Me(card), Num(card, "Heal"), true);
			await VegetaSaiyanPrideHandler.AddProgressAndResolve(ctx, card.Owner, card, 1);
		}

		public static Task Trespass(CardModel card, PlayerChoiceContext ctx, CardPlay play)
		{
			return VegetaCardsRageTrespass.Trespass(card, ctx, play);
		}

		public static async Task ViciousStrike(CardModel card, PlayerChoiceContext ctx, CardPlay play)
		{
			await CommonActions.CardAttack(card, play, 1, (string)null, (string)null, (string)null).Execute(ctx);
			await Vulnerable(card, ctx, play.Target);
			await Stars(card);
			if (card.Owner.PlayerCombatState.Hand.Cards.Count == 0)
			{
				return;
			}
			foreach (CardModel gone in await VegetaCardSelectHelper.FromHandSelectRangeAsync(ctx, card.Owner, 0, 1, (AbstractModel)(object)card))
			{
				await VegetaBetaCompat.Exhaust(ctx, gone, false, false);
			}
		}

		public static async Task DisruptingStrike(CardModel card, PlayerChoiceContext ctx, CardPlay play)
		{
			await CommonActions.CardAttack(card, play, 1, (string)null, (string)null, (string)null).Execute(ctx);
			await Vulnerable(card, ctx, play.Target);
			await Weak(card, ctx, play.Target);
		}

		public static async Task FatherSonGalickGun(CardModel card, PlayerChoiceContext ctx, CardPlay play)
		{
			if (card.CombatState == null)
			{
				return;
			}
			await VegetaChargeAndGalickPoses.FromCard(DamageCmd.Attack(((DynamicVar)card.DynamicVars.Damage).BaseValue), card, play).TargetingAllOpponents(card.CombatState).WithHitVfxNode(VegetaFxKi.PalmFrom(Me(card), 1.25f))
				.Execute(ctx);
			foreach (Creature foe in VegetaFxKit.LivingEnemies(card.CombatState))
			{
				await Vulnerable(card, ctx, foe);
				await Weak(card, ctx, foe);
			}
		}

		public static async Task GalickGun(CardModel card, PlayerChoiceContext ctx, CardPlay play)
		{
			await VegetaChargeAndGalickPoses.FromCard(DamageCmd.Attack(((DynamicVar)card.DynamicVars.Damage).BaseValue), card, play).TargetingAllOpponents(card.CombatState).WithHitVfxNode(VegetaFxKi.PalmFrom(Me(card), 1.15f))
				.Execute(ctx);
		}

		public static async Task Hakai(CardModel card, PlayerChoiceContext ctx, CardPlay play)
		{
			Creature target = play.Target;
			await VegetaHakaiVfx.FromCard(DamageCmd.Attack(((DynamicVar)card.DynamicVars.Damage).BaseValue), card, play).Targeting(target).Execute(ctx);
			await Vulnerable(card, ctx, target);
			await VegetaPowerCmd.Apply<DarkShacklesPower>(ctx, target, Num(card, "StrengthLoss"), Me(card), card, false);
		}

		public static Task KiBlast(CardModel card, PlayerChoiceContext ctx, CardPlay play)
		{
			return VegetaCardsOutingExtenderKiBlast.KiBlast(card, ctx, play);
		}

		public static async Task FinalShine(CardModel card, PlayerChoiceContext ctx, CardPlay play, bool again)
		{
			await ShineWave(card, play).WithWaitBeforeHit(1.35f, 1.35f).Execute(ctx);
			if (again)
			{
				await ShineWave(card, play).Execute(ctx);
			}
		}

		private static AttackCommand ShineWave(CardModel card, CardPlay play)
		{
			return DamageCmd.Attack(((DynamicVar)card.DynamicVars.Damage).BaseValue).FromVegetaCard(card, play).TargetingAllOpponents(card.CombatState)
				.WithHitVfxNode(VegetaFxKi.PalmFrom(Me(card), 1.35f));
		}

		public static async Task FinalExplosion(CardModel card, PlayerChoiceContext ctx, CardPlay play)
		{
			await DamageCmd.Attack(((DynamicVar)card.DynamicVars.Damage).BaseValue).FromVegetaCard(card, play).TargetingAllOpponents(card.CombatState)
				.Execute(ctx);
			Creature me = Me(card);
			await VegetaBetaCompat.DamageFromCard(ctx, me, 15m, (ValueProp)6, me, card, play);
		}

		public static async Task FullPowerFinalExplosion(CardModel card, PlayerChoiceContext ctx, CardPlay play)
		{
			int hits = card.ResolveEnergyXValue();
			int perHit = card.ResolveStarXValue();
			if (!VegetaFxKit.IsVegeta(Me(card))) { VegetaFullPowerHitHold.NoCaster(); }
			if (hits > 0 && perHit > 0)
			{
				await DamageCmd.Attack((decimal)perHit).WithHitCount(hits).FromVegetaCard(card, play)
					.TargetingAllOpponents(card.CombatState)
					.WithHitFx((string)null, (string)null, (string)null)
					.WithHitVfxNode((Func<Creature, Node2D>)VegetaFullPowerHitHold.FullPowerHitHeld)
					.Execute(ctx);
			}
		}

		public static Task PowerfulOverhandStrike(CardModel card, PlayerChoiceContext ctx, CardPlay play)
		{
			return VegetaCardsSadisticOverhandApe.Overhand(card, ctx, play);
		}

		public static Task EnergyRings(CardModel card, PlayerChoiceContext ctx, CardPlay play)
		{
			return VegetaRingsCode.Play(card, ctx, play);
		}

		public static IEnumerable<CardKeyword> FamilyOutingKeywords(CardModel card)
		{
			CardKeyword[] intrinsicKeywords = (CardKeyword[])(object)(card.IsUpgraded ? new CardKeyword[1] { (CardKeyword)5 } : new CardKeyword[0]);
			return VegetaEgoDisplay.MergeEgo(card, intrinsicKeywords);
		}
	}
}
