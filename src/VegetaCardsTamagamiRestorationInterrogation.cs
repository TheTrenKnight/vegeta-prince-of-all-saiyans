using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Rewards;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.ValueProps;
using VegetaMod.VegetaCode.Cards.Common;
using VegetaMod.VegetaCode.Cards.Rare;
using VegetaMod.VegetaCode.Cards.Token;
using VegetaMod.VegetaCode.Cards.Uncommon;
using VegetaMod.VegetaCode.Helpers;
using VegetaMod.VegetaCode.Powers;
using VegetaMod.VegetaCode.Presentation;

namespace VegetaMod.VegetaCode.Cards
{
	public static class VegetaCardsTamagamiRestorationInterrogation
	{
		private const CardKeyword Exhaust = (CardKeyword)1;

		private const CardKeyword Ethereal = (CardKeyword)2;

		public const int MaxBalls = 7;

		public static bool EgoCard(CardModel card)
		{
			if (!(card is VegetaSuperElite) && !(card is VegetaIAmTheHype) && !(card is VegetaEgoBlast) && !(card is VegetaEgoCharge) && !(card is VegetaNaturalConfidence) && !(card is VegetaEgoBoost) && !(card is VegetaGodKi))
			{
				return card is VegetaInsightUltraEgo;
			}
			return true;
		}

		public static IEnumerable<CardKeyword> NoKeywords(VegetaFinalShineAttack card)
		{
			return (IEnumerable<CardKeyword>)(object)new CardKeyword[0];
		}

		public static async Task FinalShine(VegetaFinalShineAttack card, PlayerChoiceContext ctx, CardPlay play)
		{
			await VegetaCardPlays.FinalShine((CardModel)(object)card, ctx, play, false);
			await WeakAll((CardModel)(object)card, ctx, 1m);
		}

		private static async Task WeakAll(CardModel card, PlayerChoiceContext ctx, decimal amount)
		{
			Creature me = card.Owner.Creature;
			if (card.CombatState == null)
			{
				return;
			}
			foreach (Creature foe in card.CombatState.HittableEnemies.ToList())
			{
				if (foe != null && foe.IsAlive)
				{
					await VegetaPowerCmd.Apply<WeakPower>(ctx, foe, amount, me, card, false);
				}
			}
		}

		public static async Task ConfidenceTurnStart(VegetaNaturalConfidencePower power, PlayerChoiceContext ctx, Player player)
		{
			if (((PowerModel)power).Owner != null && player == ((PowerModel)power).Owner.Player && ((PowerModel)power).Amount > 0)
			{
				power.FlashNow();
				await VegetaEgoPower.FromCard(ctx, player, 5 * ((PowerModel)power).Amount, null);
				await CardPileCmd.Draw(ctx, (decimal)((PowerModel)power).Amount, player, false);
			}
		}

		public static IEnumerable<DynamicVar> WishVars(CardModel card)
		{
			return (IEnumerable<DynamicVar>)(object)new DynamicVar[2]
			{
				new DynamicVar("StrengthTemp", 10m),
				new DynamicVar("HpLoss", 10m)
			};
		}

		public static IEnumerable<CardKeyword> RestorationKeywords(VegetaDragonBallWishRestoration card)
		{
			return (IEnumerable<CardKeyword>)(object)new CardKeyword[2]
			{
				(CardKeyword)2,
				(CardKeyword)1
			};
		}

		public static Task Restoration(CardModel card, PlayerChoiceContext ctx, CardPlay play)
		{
			return VegetaRestorationRules.Restoration(card, ctx, play);
		}

		public static IEnumerable<DynamicVar> TamagamiVars(CardModel card)
		{
			return (IEnumerable<DynamicVar>)(object)new DynamicVar[1] { (DynamicVar)new DamageVar(10m, (ValueProp)8) };
		}

		private static bool DeathCounts(Creature target)
		{
			foreach (PowerModel power in target.Powers)
			{
				if (!power.ShouldOwnerDeathTriggerFatal())
				{
					return false;
				}
			}
			return true;
		}

		private static bool KilledAny(AttackCommand hit)
		{
			foreach (List<DamageResult> result in hit.Results)
			{
				foreach (DamageResult item in result)
				{
					if (item.WasTargetKilled)
					{
						return true;
					}
				}
			}
			return false;
		}

		private static Task<AttackCommand> Hit(CardModel card, PlayerChoiceContext ctx, CardPlay play, Creature target)
		{
			return VegetaTurnEndFix.PlainHit(card, ctx, play, target);
		}

		public static async Task Tamagami(CardModel card, PlayerChoiceContext ctx, CardPlay play)
		{
			Creature target = play.Target;
			if (target == null)
			{
				return;
			}
			bool fatal = DeathCounts(target);
			int before = Math.Max(0, target.CurrentHp);
			AttackCommand hit = await Hit(card, ctx, play, target);
			if (fatal && KilledAny(hit))
			{
				int lost = before - Math.Max(0, target.CurrentHp);
				Creature me = card.Owner.Creature;
				if (lost / 2 > 0 && me != null && me.IsAlive)
				{
					await CreatureCmd.Heal(me, (decimal)(lost / 2), true);
				}
			}
		}

		public static int Balls(Creature me)
		{
			VegetaBlackStarDragonBallsPower vegetaBlackStarDragonBallsPower = ((me == null) ? null : me.GetPower<VegetaBlackStarDragonBallsPower>());
			if (vegetaBlackStarDragonBallsPower != null)
			{
				return ((PowerModel)vegetaBlackStarDragonBallsPower).Amount;
			}
			return 0;
		}

		public static bool BallsReady(CardModel card, bool baseOk)
		{
			if (baseOk && card.Owner != null)
			{
				return Balls(card.Owner.Creature) < 7;
			}
			return false;
		}

		public static Task DarkBalls(CardModel card, PlayerChoiceContext ctx, CardPlay play)
		{
			return VegetaBlackStarBallsPlay.BlackStarBalls(card, ctx, play);
		}

		public static async Task Interrogation(CardModel card, PlayerChoiceContext ctx, CardPlay play)
		{
			Creature target = play.Target;
			if (target != null)
			{
				await Hit(card, ctx, play, target);
			}
			if (card.Owner.RunState.Rng.Niche.NextInt(100) < (int)card.DynamicVars["Chance"].BaseValue)
			{
				ICombatState fight = card.CombatState;
				object obj;
				if (fight != null && fight.RunState != null)
				{
					AbstractRoom currentRoom = fight.RunState.CurrentRoom;
					obj = ((currentRoom is CombatRoom) ? currentRoom : null);
				}
				else
				{
					obj = null;
				}
				CombatRoom room = (CombatRoom)obj;
				if (room != null)
				{
					room.AddExtraReward(card.Owner, (Reward)new RelicReward(card.Owner));
				}
			}
		}
	}
}
