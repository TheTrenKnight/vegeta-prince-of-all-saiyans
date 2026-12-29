using System;
using System.Collections.Generic;
using System.Reflection;
using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using VegetaMod.VegetaCode.Characters;
using MegaCrit.Sts2.Core.Nodes.Vfx.Utilities;
using VegetaMod.VegetaCode.Cards;

namespace VegetaMod.VegetaCode.Presentation
{
	public static class VegetaCounterBlastVfx
	{

		public static void CounterBlast(Node visualsRoot, Sprite2D staticModel, Player player, CardPlay cardPlay)
		{
			VegetaCounterBlastTarget.RememberBlastTarget(cardPlay);
			try
			{
				Creature val = ((player != null) ? player.Creature : null);
				if (val != null)
				{
					Creature val2 = ((cardPlay != null) ? cardPlay.Target : null);
					if (val2 != null)
					{
						VegetaFormVisuals.RefreshFacingToTarget(val, val2);
					}
					else
					{
						VegetaFormVisuals.RefreshFacing(val);
					}
					Play(val, visualsRoot, staticModel);
				}
			}
			catch (Exception ex)
			{
				GD.PrintErr("[Vegeta][Vfx] Counter Blast failed: " + ex.Message);
			}
		}

		private static void Play(Creature caster, Node visualsRoot, Sprite2D staticModel)
		{
			Node2D anchor = (Node2D)(object)((visualsRoot is Node2D) ? visualsRoot : null);
			if (anchor == null || staticModel == null)
			{
				return;
			}
			string text = VegetaFormVisuals.ResolveAttackPosePath(caster);
			Do("TrySwapToPose", () => VegetaCombatPresentation.TrySwapToPose(caster, staticModel, text, 0.55f));
			Vector2 fist = VegetaKiFistFlight.FistFor(text);
			SceneTree tree = ((Node)staticModel).GetTree();
			if (tree == null)
			{
				return;
			}
			float num = (staticModel.FlipH ? (-1f) : 1f);
			VegetaKiHits.CounterCharge(anchor, ((Node2D)staticModel).ToGlobal(new Vector2((fist.X - 1024f) * num, fist.Y - 1024f)));
			List<Creature> targets = new List<Creature>();
			ICombatState combatState = caster.CombatState;
			if (combatState != null && combatState.HittableEnemies != null)
			{
				foreach (Creature hittableEnemy in combatState.HittableEnemies)
				{
					if (hittableEnemy != null && hittableEnemy.CurrentHp > 0)
					{
						targets.Add(hittableEnemy);
					}
				}
			}
			List<Creature> list = targets;
			VegetaCounterBlastTarget.KeepBlastTarget(list);
			if (list.Count == 0)
			{
				return;
			}
			tree.CreateTimer(0.15000000596046448, true, false, false).Timeout += delegate
			{
				try
				{
					if (!GodotObject.IsInstanceValid((GodotObject)(object)staticModel) || !GodotObject.IsInstanceValid((GodotObject)(object)anchor))
					{
						return;
					}
					float num2 = (staticModel.FlipH ? (-1f) : 1f);
					Vector2 val = ((Node2D)staticModel).ToGlobal(new Vector2((fist.X - 1024f) * num2, fist.Y - 1024f));
					VegetaKiHits.CounterMuzzle(anchor, val, num2);
					bool shake = true;
					foreach (Creature item in targets)
					{
						object obj = Get("ResolveKiBlastImpactWorld", () => VegetaCombatPresentation.ResolveKiBlastImpactWorld(item, val, num2));
						Vector2 impact = (Vector2)((obj is Vector2) ? ((Vector2)obj) : (val + new Vector2(560f * num2, 0f)));
						bool shakes = shake;
						VegetaKiHits.CounterBall(anchor, val, impact, delegate
						{
							if (shakes)
							{
								Do("PlayImpactFeedback", () => VegetaCombatPresentation.PlayImpactFeedback((ShakeStrength)2, (ShakeDuration)1, false));
							}
						});
						shake = false;
					}
				}
				catch (Exception ex)
				{
					GD.PrintErr("[Vegeta][Vfx] Counter Blast failed: " + ex.Message);
				}
			};
		}

		private static void Do(string name, Action call)
		{
			try
			{
				call();
			}
			catch (Exception ex)
			{
				GD.PrintErr("[Vegeta][Vfx] Counter Blast helper " + name + " skipped: " + ex.Message);
			}
		}

		private static object Get(string name, Func<object> call)
		{
			try
			{
				return call();
			}
			catch (Exception ex)
			{
				GD.PrintErr("[Vegeta][Vfx] Counter Blast helper " + name + " skipped: " + ex.Message);
				return null;
			}
		}
	}
}
