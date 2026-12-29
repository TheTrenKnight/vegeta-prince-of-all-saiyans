using System;
using System.Collections.Generic;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.ValueProps;
using VegetaMod.VegetaCode.Monsters.Cell;
using VegetaMod.VegetaCode.Cards;

namespace VegetaMod.VegetaCode.Monsters.Cell
{
	public static class VegetaCellSolarKamehamehaBeam
	{

		public static List<Creature> s_pending = new List<Creature>();

		// the game resets the fight (VegetaFightReset): the old fight's creatures are let go
		public static void ForgetFights() { s_pending = new List<Creature>(); }

		public static ulong s_dueUsec;

		public static void PlayCharge(Creature creature, int level)
		{
			VegetaCellBeamEffects.PlayCharge(creature, level);
		}

		public static void QueueDetonate(Creature target)
		{
			if (target != null)
			{
				s_pending.Add(target);
			}
		}

		public static void ThrowShockwave(Creature boss, Color color, float size)
		{
			VegetaCellBeamEffects.Release(boss, color, size);
		}

		public static async Task<IEnumerable<DamageResult>> DetonateDamage(PlayerChoiceContext context, IEnumerable<Creature> targets, decimal amount, ValueProp props, Creature dealer)
		{
			ulong now = Time.GetTicksUsec();
			ulong due = s_dueUsec;
			s_dueUsec = 0uL;
			if (due > now)
			{
				float wait = (float)((double)(due - now) / 1000000.0);
				if (wait > 0.02f)
				{
					await Cmd.CustomScaledWait(wait, wait, false, default(CancellationToken));
				}
			}
			return await CreatureCmd.Damage(context, targets, amount, props, dealer);
		}
	}
}
