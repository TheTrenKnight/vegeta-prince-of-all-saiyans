using System.Collections.Generic;
using System.Threading.Tasks;
using BaseLib.Utils;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using VegetaMod.VegetaCode.Cards.Common;
using VegetaMod.VegetaCode.Compatibility;
using VegetaMod.VegetaCode.Presentation;
using VegetaMod.VegetaCode.Patches;

namespace VegetaMod.VegetaCode.Cards
{
	public static class VegetaCardsThrowTrainingGuard
	{
		public static IEnumerable<CardKeyword> NoKeywords(VegetaDragonThrow card)
		{
			return (IEnumerable<CardKeyword>)(object)new CardKeyword[0];
		}

		public static bool HitByMyAttackThisTurn(CardModel card, Creature target)
		{
			return VegetaRunAndUiHooks.HitByMyAttackThisTurn(card, target);
		}

		public static async Task DragonThrow(CardModel card, PlayerChoiceContext ctx, CardPlay play)
		{
			Creature target = play.Target;
			if (target != null)
			{
				bool again = HitByMyAttackThisTurn(card, target);
				if (again)
				{
					VegetaDiveKickPose.HoldThrow(card);
				}
				await Throw(card, ctx, play, target, 0.145f);
				if (again && target.IsAlive)
				{
					VegetaDiveKickPose.SecondThrow(card, play);
					await Throw(card, ctx, play, target, -1f);
				}
				else if (again)
				{
					VegetaDiveKickPose.ReleaseThrow(card);
				}
			}
		}

		private static Task<AttackCommand> Throw(CardModel card, PlayerChoiceContext ctx, CardPlay play, Creature target, float wait)
		{
			AttackCommand attack = DamageCmd.Attack(((DynamicVar)card.DynamicVars.Damage).BaseValue).FromVegetaCard(card, play).Targeting(target)
				.WithHitFx((string)null, (string)null, "blunt_attack.mp3");
			if (wait > 0f)
			{
				attack = attack.WithWaitBeforeHit(wait, wait);
			}
			return attack.Execute(ctx);
		}

		public static async Task Training(CardModel card, PlayerChoiceContext ctx, CardPlay play)
		{
			await PlayerCmd.GainStars(card.DynamicVars["Stars"].BaseValue, card.Owner);
			await CardPileCmd.Draw(ctx, card.DynamicVars["Draw"].BaseValue, card.Owner, false);
		}

		public static Task Guard(CardModel card, PlayerChoiceContext ctx, CardPlay play)
		{
			return CommonActions.CardBlock(card, play);
		}

		public static Task HeadMovement(CardModel card, PlayerChoiceContext ctx, CardPlay play)
		{
			Creature creature = card.Owner.Creature;
			return VegetaRunAndUiHooks.DexCtx(ctx, creature, card.DynamicVars["Dexterity"].BaseValue, creature, card, false);
		}
	}
}
