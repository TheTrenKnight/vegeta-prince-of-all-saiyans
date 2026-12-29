using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using VegetaMod.VegetaCode.Monsters.Cell;
using VegetaMod.VegetaCode.Cards;

namespace VegetaMod.VegetaCode.Monsters.Cell
{
	public static class VegetaCellBrood
	{
		private const string PlainHit = "vfx/vfx_attack_blunt";

		public static MonsterMoveStateMachine JuniorRotation(CellJunior self)
		{
			return VegetaCellJuniorMoves.JuniorRotation(self);
		}

		public static Task KeepBreathing(CellJuniorBase self, CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
		{
			if (((MonsterModel)self).CombatState == combatState)
			{
				CellBossVisuals.EnsureBreathing(((MonsterModel)self).Creature, 2.5f);
			}
			return Task.CompletedTask;
		}

		public static Task JuniorBlow(CellJuniorBase self, int damage, [Optional] int hits, [Optional] string hitFx, [Optional] string fallbackSfx, [Optional] bool hitVfxAtBase, Func<Creature, Godot.Node2D> hitNode = null)
		{
			AttackCommand val = DamageCmd.Attack((decimal)damage).WithHitCount(hits);
			val = val.FromMonster((MonsterModel)(object)self).WithNoAttackerAnim();
			val = val.WithHitFx(hitFx, (string)null, fallbackSfx);
			if (hitNode != null)
			{
				val = val.WithHitVfxNode(hitNode);
			}
			if (hitVfxAtBase)
			{
				val.WithHitVfxSpawnedAtBase();
			}
			return val.Execute((PlayerChoiceContext)null);
		}

		private static void Gauge(PowerModel power, string leadName, int lead, int band, int damage, int threshold)
		{
			((AbstractModel)power).AssertMutable();
			int num = ((damage >= 0) ? damage : 0);
			if (num > threshold)
			{
				num = threshold;
			}
			if (leadName != null)
			{
				Show(power, leadName, lead);
			}
			Show(power, "Damage", num);
			Show(power, "Threshold", threshold);
			power.SetAmount(band * 10000 + num + 1, false);
		}

		private static void Show(PowerModel power, string name, int value)
		{
			DynamicVar val = power.DynamicVars[name];
			val.BaseValue = value;
		}

		public static void SolarGauge(PowerModel power, int turns, int damage, int threshold)
		{
			int band = ((turns > 0) ? turns : 0);
			Gauge(power, "Turns", turns, band, damage, threshold);
		}

		public static void BigBangGauge(PowerModel power, int target, int damage, int threshold)
		{
			int band = ((target > 0) ? target : 0) + 1;
			Gauge(power, null, 0, band, damage, threshold);
		}
	}
}
