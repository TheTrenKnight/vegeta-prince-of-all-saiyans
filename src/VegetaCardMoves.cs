using System;
using VegetaMod.VegetaCode.Compatibility;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BaseLib.Utils;
using Godot;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Exceptions;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Rewards;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using VegetaMod.VegetaCode.Cards.Token;
using VegetaMod.VegetaCode.Characters;
using VegetaMod.VegetaCode.Helpers;
using VegetaMod.VegetaCode.Powers;
using VegetaMod.VegetaCode.Presentation;
using VegetaMod.VegetaCode.Forms;
using VegetaMod.VegetaCode.Ego;

namespace VegetaMod.VegetaCode.Cards
{
	public static class VegetaCardMoves
	{
		private static readonly LocString PickFromTop = new LocString("combat_messages", "VEGETAMOD_DRAW_SELECT");

		private static Creature Self(CardModel card)
		{
			return card.Owner.Creature;
		}

		private static decimal Value(CardModel card, string name)
		{
			return card.DynamicVars[name].BaseValue;
		}

		private static int Count(CardModel card, string name)
		{
			return card.DynamicVars[name].IntValue;
		}

		private static int HandSize(CardModel card)
		{
			return card.Owner.PlayerCombatState.Hand.Cards.Count;
		}

		private static Task Ki(CardModel card, decimal amount)
		{
			return PlayerCmd.GainStars(amount, card.Owner);
		}

		private static Task DrawCards(CardModel card, PlayerChoiceContext ctx, decimal amount)
		{
			return CardPileCmd.Draw(ctx, amount, card.Owner, false);
		}

		private static async Task Strike(CardModel card, PlayerChoiceContext ctx, CardPlay play, int times)
		{
			for (int i = 0; i < times; i++)
			{
				await CommonActions.CardAttack(card, play, 1, (string)null, (string)null, (string)null).Execute(ctx);
			}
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

		private static Task<AttackCommand> WishHit(CardModel card, PlayerChoiceContext ctx, CardPlay play, Creature target)
		{
			return VegetaTurnEndFix.PlainHit(card, ctx, play, target);
		}

		private static async Task ExhaustAll(PlayerChoiceContext ctx, IEnumerable<CardModel> cards)
		{
			foreach (CardModel c in cards)
			{
				await VegetaBetaCompat.Exhaust(ctx, c, false, false);
			}
		}

		public static bool FollowsAttack(CardModel card)
		{
			return VegetaSkillDoubling.FollowsAttack(card);
		}

		public static bool HalfHpOrLess(CardModel card)
		{
			return VegetaCardsSparringPrinceWish.NoGlow(card);
		}

		public static bool NotAlreadySsj4(CardModel card, bool baseOk)
		{
			try
			{
				Creature val = Holder(card);
				return baseOk && (val == null || val.GetPower<VegetaSuperSaiyan4Power>() == null);
			}
			catch (CanonicalModelException)
			{
				return baseOk;
			}
			catch (MutableModelException)
			{
				return baseOk;
			}
		}

		public static bool NotAlreadyGod(CardModel card, bool baseOk)
		{
			return VegetaGodPride.StepReady(card, baseOk);
		}

		private static Creature Holder(CardModel card)
		{
			Player owner = card.Owner;
			if (owner != null)
			{
				return owner.Creature;
			}
			return null;
		}

		public static bool FinalShineReady(CardModel card, bool baseOk)
		{
			if (!baseOk)
			{
				return false;
			}
			Creature val = Holder(card);
			if (val != null)
			{
				return val.GetPower<VegetaSuperSaiyan4Power>() != null;
			}
			return false;
		}

		public static int StarCostNumber(CardModel card)
		{
			return (int)Value(card, "StarCost");
		}

		public static Task BigBang(CardModel card, PlayerChoiceContext ctx, CardPlay play)
		{
			return VegetaCardsIgnoranceBulmaBigBang.BigBang(card, ctx, play);
		}

		public static Task Combo(CardModel card, PlayerChoiceContext ctx, CardPlay play)
		{
			return VegetaCardsOutingExtenderKiBlast.Extender(card, ctx, play);
		}

		public static Task GreatApeDestruction(CardModel card, PlayerChoiceContext ctx, CardPlay play)
		{
			return VegetaCardsSadisticOverhandApe.Ape(card, ctx, play);
		}

		public static async Task ShineShot(CardModel card, PlayerChoiceContext ctx, CardPlay play)
		{
			await Strike(card, ctx, play, 1);
			await DrawCards(card, ctx, Count(card, "Draw"));
		}

		public static Task PrinceOfAllSaiyans(CardModel card, PlayerChoiceContext ctx, CardPlay play)
		{
			return VegetaTraining.Prince(card, ctx, play);
		}

		public static async Task RuthlessElimination(CardModel card, PlayerChoiceContext ctx, CardPlay play)
		{
			Creature target = play.Target;
			if (target == null)
			{
				return;
			}
			bool fatal = DeathCounts(target);
			AttackCommand hit = await WishHit(card, ctx, play, target);
			if (fatal && KilledAny(hit))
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
					room.AddExtraReward(card.Owner, (Reward)VegetaBetaCompat.NewCardReward(CardCreationOptions.ForRoom(card.Owner, ((AbstractRoom)room).RoomType), 3, card.Owner));
				}
			}
		}

		public static Task DragonBallWishRestoration(CardModel card, PlayerChoiceContext ctx, CardPlay play)
		{
			return VegetaCardsTamagamiRestorationInterrogation.Restoration(card, ctx, play);
		}

		public static Task Interrogation(CardModel card, PlayerChoiceContext ctx, CardPlay play)
		{
			return VegetaCardsTamagamiRestorationInterrogation.Interrogation(card, ctx, play);
		}

		public static Task EgoBlast(CardModel card, PlayerChoiceContext ctx, CardPlay play)
		{
			return VegetaEgoCards.EgoBlast(card, ctx, play);
		}

		public static Task EliteTraining(CardModel card, PlayerChoiceContext ctx, CardPlay play)
		{
			return VegetaCardsThrowTrainingGuard.Training(card, ctx, play);
		}

		public static Task DefensiveFighting(CardModel card, PlayerChoiceContext ctx, CardPlay play)
		{
			return VegetaCardsThrowTrainingGuard.Guard(card, ctx, play);
		}

		public static Task StrangeCoupling(CardModel card, PlayerChoiceContext ctx, CardPlay play)
		{
			return VegetaCardsPrinceStepRoarAlienWorld.StrangeCoupling(card, ctx, play);
		}

		public static Task UnshakeableWillpower(CardModel card, PlayerChoiceContext ctx, CardPlay play)
		{
			return VegetaCardsPrinceStepRoarAlienWorld.Willpower(card, ctx, play);
		}

		public static Task NaturalConfidence(CardModel card, PlayerChoiceContext ctx, CardPlay play)
		{
			Creature val = Self(card);
			return VegetaPowerCmd.Apply<VegetaNaturalConfidencePower>(ctx, val, 1m, val, card, false);
		}

		public static Task Ignorance(CardModel card, PlayerChoiceContext ctx, CardPlay play)
		{
			return VegetaCardsIgnoranceBulmaBigBang.Ignorance(card, ctx, play);
		}

		public static Task SpiritualBody(CardModel card, PlayerChoiceContext ctx, CardPlay play)
		{
			Creature val = Self(card);
			return VegetaPowerCmd.Apply<IntangiblePower>(ctx, val, Value(card, "IntangiblePower"), val, card, false);
		}

		public static Task PowerOfEgo(CardModel card, PlayerChoiceContext ctx, CardPlay play)
		{
			return VegetaEgoPlating.Play(card, ctx, play);
		}

		public static Task PrinceStep(CardModel card, PlayerChoiceContext ctx, CardPlay play)
		{
			return VegetaCardsPrinceStepRoarAlienWorld.PrinceStep(card, ctx, play);
		}

		public static Task Sadistic(CardModel card, PlayerChoiceContext ctx, CardPlay play)
		{
			return VegetaCardsSadisticOverhandApe.Sadistic(card, ctx, play);
		}

		public static Task MeVegeta(CardModel card, PlayerChoiceContext ctx, CardPlay play)
		{
			Creature val = Self(card);
			return VegetaPowerCmd.Apply<VegetaMeVegetaPower>(ctx, val, Value(card, "VegetaMeVegetaPower"), val, card, false);
		}

		public static Task HyperMode(CardModel card, PlayerChoiceContext ctx, CardPlay play)
		{
			Creature val = Self(card);
			return VegetaPowerCmd.Apply<VegetaHyperModePower>(ctx, val, Value(card, "VegetaHyperModePower"), val, card, false);
		}

		public static Task ZenkaiBoost(CardModel card, PlayerChoiceContext ctx, CardPlay play)
		{
			return VegetaCardsHumblingZenkaiForm.Zenkai(card, ctx, play);
		}

		public static Task DefensiveHeadMovement(CardModel card, PlayerChoiceContext ctx, CardPlay play)
		{
			return VegetaCardsThrowTrainingGuard.HeadMovement(card, ctx, play);
		}

		public static Task CounterBlast(CardModel card, PlayerChoiceContext ctx, CardPlay play)
		{
			return VegetaCounterBlastPlay.CounterBlast(card, ctx, play);
		}

		public static Task MyBulma(CardModel card, PlayerChoiceContext ctx, CardPlay play)
		{
			return VegetaCardsIgnoranceBulmaBigBang.Bulma(card, ctx, play);
		}

		public static Task Roar(CardModel card, PlayerChoiceContext ctx, CardPlay play)
		{
			return VegetaCardsPrinceStepRoarAlienWorld.Roar(card, ctx, play);
		}

		public static Task DragonThrow(CardModel card, PlayerChoiceContext ctx, CardPlay play)
		{
			return VegetaCardsThrowTrainingGuard.DragonThrow(card, ctx, play);
		}

		public static Task EgoCharge(CardModel card, PlayerChoiceContext ctx, CardPlay play)
		{
			return VegetaEgoCards.Charge(card, ctx, play);
		}

		public static Task ChargeKi(CardModel card, PlayerChoiceContext ctx, CardPlay play)
		{
			return Ki(card, Value(card, "Stars"));
		}

		public static Task PureRage(CardModel card, PlayerChoiceContext ctx, CardPlay play)
		{
			return VegetaCardsHumblingZenkaiForm.Form(card, ctx, play);
		}

		public static async Task ItsOverNineThousand(CardModel card, PlayerChoiceContext ctx, CardPlay play)
		{
			int most = (int)Value(card, "ExhaustPickMax");
			if (HandSize(card) == 0)
			{
				VegetaScouterPose.AfterPick(card);
			}
			else
			{
				List<CardModel> picked = (await VegetaCardSelectHelper.FromHandSelectRangeAsync(ctx, card.Owner, 0, most, (AbstractModel)(object)card)).ToList();
				VegetaScouterPose.AfterPick(card);
				await ExhaustAll(ctx, picked);
				if (picked.Count > 0)
				{
					await Ki(card, picked.Count * Value(card, "KiPer"));
				}
			}
		}

		public static Task PowerThroughRage(CardModel card, PlayerChoiceContext ctx, CardPlay play)
		{
			return VegetaCardsRageTrespass.Rage(card, ctx, play);
		}

		public static Task SuperElite(CardModel card, PlayerChoiceContext ctx, CardPlay play)
		{
			return VegetaEgoCards.Provoke(card, ctx, play);
		}

		public static Task AlienWorld(CardModel card, PlayerChoiceContext ctx, CardPlay play)
		{
			return VegetaCardsPrinceStepRoarAlienWorld.AlienWorld(card, ctx, play);
		}

		public static async Task SpiritTraining(CardModel card, PlayerChoiceContext ctx, CardPlay play)
		{
			await DrawCards(card, ctx, (int)Value(card, "Draw"));
			foreach (CardModel item in await VegetaCardSelectHelper.FromHandSelectAsync(cardsToPick: (int)Value(card, "RetainPicks"), choiceContext: ctx, player: card.Owner, source: (AbstractModel)(object)card))
			{
				item.AddKeyword((CardKeyword)5);
			}
		}

		public static async Task ScouterReading(CardModel card, PlayerChoiceContext ctx, CardPlay play)
		{
			Player owner = card.Owner;
			CardPile draw = owner.PlayerCombatState.DrawPile;
			List<CardModel> top = draw.Cards.Take(Count(card, "Look")).ToList();
			if (top.Count == 0)
			{
				VegetaScouterPose.AfterPick(card);
				return;
			}
			List<CardModel> picked = new List<CardModel>(await CardSelectCmd.FromSimpleGrid(ctx, top, owner, new CardSelectorPrefs(PickFromTop, Count(card, "DrawPick"))));
			VegetaScouterPose.AfterPick(card);
			foreach (CardModel c in picked)
			{
				if (c.Pile == draw)
				{
					await CardPileCmd.Add(c, (PileType)2, (CardPilePosition)2, (AbstractModel)(object)card, false);
					if (!c.EnergyCost.CostsX)
					{
						c.EnergyCost.SetThisTurnOrUntilPlayed(0, true);
					}
				}
			}
		}

		public static async Task SenzuBean(CardModel card, PlayerChoiceContext ctx, CardPlay play)
		{
			Creature me = Self(card);
			foreach (PowerModel p in me.Powers.Where((PowerModel val) => val.TypeForCurrentAmount == PowerType.Debuff).ToList())
			{
				if (p is TenderPower)
				{
					int owed = p.DisplayAmount;   // the cards played this turn: 1 Strength and 1 Dexterity each
					Creature from = p.Applier;
					await PowerCmd.Remove(p);
					if (owed > 0)
					{
						await VegetaPowerCmd.Apply<StrengthPower>(ctx, me, owed, from, null, true);
						await VegetaPowerCmd.Apply<DexterityPower>(ctx, me, owed, from, null, true);
					}
				}
				else if (p is ITemporaryPower temporary && temporary.InternallyAppliedPower != null)
				{
					decimal owed = p.Amount;
					PowerModel stat = temporary.InternallyAppliedPower.ToMutable(0);
					await PowerCmd.Remove(p);
					if (owed > 0m) { await VegetaPowerCmd.Apply(ctx, stat, me, owed, me, null, true); }
				}
			}
			foreach (PowerModel p in me.Powers.Where((PowerModel val) => val.TypeForCurrentAmount == PowerType.Debuff).ToList())
			{
				await PowerCmd.Remove(p);
			}
			await CreatureCmd.Heal(me, Value(card, "Heal"), true);
		}

		public static Task TamagamiNumberTwo(CardModel card, PlayerChoiceContext ctx, CardPlay play)
		{
			return VegetaCardsTamagamiRestorationInterrogation.Tamagami(card, ctx, play);
		}

		public static Task BlackStarDragonBalls(CardModel card, PlayerChoiceContext ctx, CardPlay play)
		{
			return VegetaCardsTamagamiRestorationInterrogation.DarkBalls(card, ctx, play);
		}

		public static Task DragonBallWishPower(CardModel card, PlayerChoiceContext ctx, CardPlay play)
		{
			return VegetaCardsSparringPrinceWish.Wish(card, ctx, play);
		}

		public static Task HumblingExperience(CardModel card, PlayerChoiceContext ctx, CardPlay play)
		{
			return VegetaCardsHumblingZenkaiForm.Humbling(card, ctx, play);
		}

		public static async Task Sleep(CardModel card, PlayerChoiceContext ctx, CardPlay play)
		{
			await PlayerCmd.GainEnergy(((DynamicVar)card.DynamicVars.Energy).BaseValue, card.Owner);
			await DrawCards(card, ctx, Count(card, "Draw"));
		}

		public static async Task DestroyerAwakens(CardModel card, PlayerChoiceContext ctx, CardPlay play)
		{
			Creature me = Self(card);
			if (!me.HasPower<VegetaUltraEgoPower>() && !me.HasPower<VegetaUltraEgoDestroyerPower>() && VegetaGreatApePower.HasOtherForm(me))
			{
				await VegetaUltraEgoTriggerHelper.RemoveSaiyanTransformsForUltraEgo(me);
			}
			await PowerCmd.Remove<VegetaSuperSaiyan4Power>(me);
			await PowerCmd.Remove<VegetaUltraEgoPower>(me);
			if (!me.HasPower<VegetaUltraEgoDestroyerPower>())
			{
				PowerModel destroyer = ((PowerModel)ModelDb.Power<VegetaUltraEgoDestroyerPower>()).ToMutable(0);
				await VegetaPowerCmd.Apply(ctx, destroyer, me, 1m, me, card);
			}
			if (play == null || play.IsLastInSeries)
			{
				await VegetaBetaCompat.Exhaust(ctx, card, false, false);
			}
			VegetaFormVisuals.Refresh(me);
		}

		public static Task SaiyanSpeech(CardModel card, PlayerChoiceContext ctx, CardPlay play)
		{
			return VegetaCoop.Speech(card, ctx, play);
		}

		public static Task BestowKi(CardModel card, PlayerChoiceContext ctx, CardPlay play)
		{
			return VegetaCoop.Bestow(card, ctx, play);
		}

		public static Task ArtificialMutation(CardModel card, PlayerChoiceContext ctx, CardPlay play)
		{
			return VegetaGodEnergy.ArtificialMutation(card, ctx, play);
		}

		public static Task GodTransform(CardModel card, PlayerChoiceContext ctx, CardPlay play)
		{
			return VegetaGodPride.Step(card, ctx, play);
		}

		public static async Task EnterGod(PlayerChoiceContext ctx, Player owner, CardModel source, bool addGodKiCard)
		{
			Creature me = ((owner == null) ? null : owner.Creature);
			if (me == null)
			{
				GD.PrintErr("[Vegeta] EnterSuperSaiyanGodForm aborted: owner/creature is null.");
				return;
			}
			await VegetaUltraEgoTriggerHelper.RemoveAllTransformPowers(me);
			PowerModel god = ((PowerModel)ModelDb.Power<VegetaSuperSaiyanGodPower>()).ToMutable(0);
			await VegetaPowerCmd.Apply(ctx, god, me, 1m, me, source);
			VegetaFormVisuals.Refresh(me);
			if (addGodKiCard)
			{
				ICombatState fight = me.CombatState;
				PlayerCombatState state = owner.PlayerCombatState;
				if (fight == null || state == null || state.Hand == null || state.Hand.Cards == null)
				{
					GD.PrintErr("[Vegeta] EnterSuperSaiyanGodForm skipped bonus card generation: combat state is unavailable.");
					return;
				}
				await CardPileCmd.AddGeneratedCardToCombat((CardModel)(object)fight.CreateCard<VegetaGodKi>(owner), (PileType)2, owner, (CardPilePosition)1);
			}
		}
	}
}
