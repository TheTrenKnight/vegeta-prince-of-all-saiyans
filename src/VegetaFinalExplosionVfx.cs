using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using VegetaMod.VegetaCode.Characters;
using VegetaMod.VegetaCode.Monsters.Cell;
using VegetaMod.VegetaCode.Cards;

namespace VegetaMod.VegetaCode.Presentation
{
	public static class VegetaFinalExplosionVfx
	{
		private const string FinalExplosionId = "VEGETAMOD-VEGETA_FINAL_EXPLOSION";

		private static ulong s_dueUsec;

		private static void Logged(string method, Action call)
		{
			try
			{
				call();
			}
			catch (Exception ex)
			{
				GD.PrintErr("[Vegeta][Cell] " + method + " failed: " + ex.Message);
			}
		}

		public static void AuraTryPlay(Sprite2D staticModel, Creature creature, string cardEntryId)
		{
			VegetaAuraTryPlay.AuraTryPlay(staticModel, creature, cardEntryId);
			if (cardEntryId != "VEGETAMOD-VEGETA_FINAL_EXPLOSION" || staticModel == null || creature == null)
			{
				return;
			}
			try
			{
				Player player = creature.Player;
				Node parent = ((Node)staticModel).GetParent();
				if (player == null || parent == null)
				{
					return;
				}
				VegetaCombatPresentation.TrySwapToPose(creature, staticModel, VegetaFormVisuals.ResolveAttackPosePath(creature), 0.42f);
				VegetaCombatPresentation.TryPlayFinalExplosionVfx(player, parent, staticModel);
			}
			catch (Exception ex)
			{
				GD.PrintErr("[Vegeta][Vfx] final explosion skipped: " + ex.Message);
			}
		}

		public static Tween ImpactParallel(Tween tween, bool parallel)
		{
			tween.SetParallel(parallel);
			return tween.Chain();
		}

		public static PropertyTweener SpinFromZero(Tween tween, GodotObject target, NodePath property, Variant finalValue, double duration)
		{
			Variant val = (Variant)(0f);
			return tween.TweenProperty(target, property, finalValue, duration).From(val);
		}

		public static void Bolts(Creature source, IEnumerable<Creature> targets, Color color, int hits, float size, float arcHeight)
		{
			Logged("PlayBolts", () => CellVfxKit.PlayBolts(source, targets, color, hits, size, arcHeight));
			s_dueUsec = Time.GetTicksUsec() + 240000;
		}

		public static async Task Attack(CellBoss boss, int damage, int hits, string hitFx, string fallbackSfx, bool hitVfxAtBase)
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
			Task task = boss.Attack(damage, hits, hitFx, fallbackSfx, hitVfxAtBase);
			if (task != null)
			{
				await task;
			}
		}

		static VegetaFinalExplosionVfx()
		{
		}
	}
}
