using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.ValueProps;
using VegetaMod.VegetaCode.Monsters.Cell;
using VegetaMod.VegetaCode.Powers;
using VegetaMod.VegetaCode.Cards;

namespace VegetaMod.VegetaCode.Monsters.Cell
{
	public static class VegetaCellMind
	{

		public static MegaCrit.Sts2.Core.Localization.LocString CellTitle(CellBoss self)
		{
			int phase = self == null ? 1 : self.Phase;
			string key = phase >= 3 ? "name_p3" : (phase == 2 ? "name_p2" : "name_p1");
			return new MegaCrit.Sts2.Core.Localization.LocString("monsters", "VEGETAMOD-CELL_BOSS." + key);
		}

		private static bool IsAlivePlayer(Player player)
		{
			return player.Creature.IsAlive;
		}

		private static Creature BodyOf(Player player)
		{
			return player.Creature;
		}

		private static bool IsLiveJunior(Creature enemy)
		{
			if (enemy.IsAlive)
			{
				return enemy.Monster is CellJuniorBase;
			}
			return false;
		}

		private static IEnumerable<Player> StandingPlayers(CellBoss self)
		{
			return ((MonsterModel)self).CombatState.Players.Where(IsAlivePlayer);
		}

		public static IEnumerable<Creature> LivingPlayerCreatures(CellBoss self)
		{
			return StandingPlayers(self).Select(BodyOf);
		}

		public static int PlayerCount(CellBoss self)
		{
			int count = ((MonsterModel)self).CombatState.Players.Count;
			return Math.Max(1, count);
		}

		public static bool IsAwaitingFullPowerTransformation(CellBoss self)
		{
			if (self.Phase == 1)
			{
				return self.PhaseTransitionPending;
			}
			return false;
		}

		public static CellBigBangAttackPower GetBigBangPower(CellBoss self)
		{
			return ((MonsterModel)self).Creature.GetPower<CellBigBangAttackPower>();
		}

		public static CellBeamStrugglePower GetSolarKamehamehaPower(CellBoss self)
		{
			return ((MonsterModel)self).Creature.GetPower<CellBeamStrugglePower>();
		}

		public static ulong BigBangTargetNetId(CellBoss self)
		{
			CellBigBangAttackPower bigBangPower = GetBigBangPower(self);
			if (bigBangPower == null)
			{
				return 0uL;
			}
			IReadOnlyList<Player> players = ((MonsterModel)self).CombatState.Players;
			int targetIndex = bigBangPower.TargetIndex;
			if (targetIndex >= players.Count)
			{
				return 0uL;
			}
			return players[targetIndex].NetId;
		}

		private static Color FormTint(int phase, bool beam)
		{
			float num = 1f;
			float num2;
			float num3;
			switch (phase)
			{
			case 2:
				num2 = (beam ? 1f : 0.78f);
				num3 = (beam ? 0.82f : 0.3f);
				if (beam)
				{
					num = 0.22f;
				}
				break;
			case 3:
				num2 = (beam ? 0.72f : 0.52f);
				num3 = (beam ? 0.3f : 0.12f);
				if (!beam)
				{
					num = 0.88f;
				}
				break;
			default:
				num2 = (beam ? 0.66f : 0.86f);
				num3 = (beam ? 0.32f : 0.56f);
				break;
			}
			return new Color(num2, num3, num, 1f);
		}

		public static Color PhaseKiColor(CellBoss self)
		{
			return FormTint(self.Phase, false);
		}

		public static MonsterMoveStateMachine GenerateMoveStateMachine(CellBoss self)
		{
			return VegetaCellBossBrain.GenerateMoveStateMachine(self);
		}

		public static Task AfterAddedToRoom(CellBoss self)
		{
			return VegetaCellBossBrain.AfterAddedToRoom(self);
		}

		public static Task AfterSideTurnStart(CellBoss self, CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
		{
			return VegetaCellBossBrain.AfterSideTurnStart(self, side, participants, combatState);
		}

		public static Task AfterSideTurnStartLate(CellBoss self, CombatSide side, ICombatState combatState)
		{
			return VegetaCellBossBrain.AfterSideTurnStartLate(self, side, combatState);
		}

		public static decimal ModifyHpLostAfterOsty(CellBoss self, Creature target, decimal amount, ValueProp props, Creature dealer, CardModel cardSource)
		{
			return VegetaCellBossBrain.ModifyHpLostAfterOsty(self, target, amount, props, dealer, cardSource);
		}

		public static Task AfterCurrentHpChanged(CellBoss self, Creature creature, decimal delta)
		{
			return VegetaCellBossBrain.AfterCurrentHpChanged(self, creature, delta);
		}

		public static bool ShouldDie(CellBoss self, Creature creature)
		{
			return VegetaCellBossBrain.ShouldDie(self, creature);
		}

		public static Task AfterPreventingDeath(CellBoss self, Creature creature)
		{
			return VegetaCellBossBrain.AfterPreventingDeath(self, creature);
		}

		public static Task AfterCardPlayedLate(CellBoss self, PlayerChoiceContext choiceContext, CardPlay cardPlay)
		{
			return VegetaCellBossBrain.AfterCardPlayedLate(self, choiceContext, cardPlay);
		}

		public static Task AfterAttack(CellBoss self, PlayerChoiceContext choiceContext, AttackCommand command)
		{
			return VegetaCellBossBrain.AfterAttack(self, choiceContext, command);
		}

		public static Task AfterPotionUsed(CellBoss self, PotionModel potion, Creature target)
		{
			return VegetaCellBossBrain.AfterPotionUsed(self, potion, target);
		}

		public static Task AfterSideTurnEnd(CellBoss self, PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
		{
			return VegetaCellBossBrain.AfterSideTurnEnd(self, choiceContext, side, participants);
		}

		public static Task AfterDamageReceivedLate(CellBoss self, PlayerChoiceContext choiceContext, Creature target, DamageResult result, ValueProp props, Creature dealer, CardModel cardSource)
		{
			return VegetaCellBossBrain.AfterDamageReceivedLate(self, choiceContext, target, result, props, dealer, cardSource);
		}

		public static Task AfterDeath(CellBoss self, PlayerChoiceContext choiceContext, Creature creature, bool wasRemovalPrevented, float deathAnimLength)
		{
			return VegetaCellBossBrain.AfterDeath(self, choiceContext, creature, wasRemovalPrevented, deathAnimLength);
		}

		public static async Task WithdrawSummons(CellBoss self)
		{
			List<Creature> leaving = ((MonsterModel)self).CombatState.Enemies.Where(IsLiveJunior).ToList();
			foreach (Creature junior in leaving)
			{
				await CreatureCmd.Escape(junior, true);
			}
		}

		public static async Task ClearPhasePowers(CellBoss self)
		{
			List<PowerModel> held = ((MonsterModel)self).Creature.Powers.ToList();
			foreach (PowerModel power in held)
			{
				await PowerCmd.Remove(power);
			}
		}

		public static async Task SetPhaseHp(CellBoss self, int baseHp)
		{
			ICombatState fight = ((MonsterModel)self).CombatState;
			decimal scaled = Creature.ScaleHpForMultiplayer((decimal)baseHp, fight.Encounter, PlayerCount(self), ((MonsterModel)self).CombatState.RunState.CurrentActIndex);
			int hp = (int)scaled;
			await CreatureCmd.SetMaxAndCurrentHp(((MonsterModel)self).Creature, (decimal)hp);
		}
	}
}
