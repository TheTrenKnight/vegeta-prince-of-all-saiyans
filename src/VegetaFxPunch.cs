using System;
using Godot;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Vfx.Utilities;
using VegetaMod.VegetaCode.Cards;
using VegetaMod.VegetaCode.Cards.Uncommon;
using VegetaMod.VegetaCode.Presentation;

namespace VegetaMod.VegetaCode.Characters
{
	public static class VegetaFxPunch
	{

		public static void Feedback(ShakeStrength strength, ShakeDuration duration, bool hitStop)
		{
			VegetaFxCraft.Feedback(strength, duration, hitStop);
		}

		public static void Schedule(Sprite2D model, Node visualsRoot, Player player, CardPlay cardPlay, int punches)
		{
			SceneTree val = ((model != null) ? ((Node)model).GetTree() : null);
			Node2D anchor = (Node2D)(object)((visualsRoot is Node2D) ? visualsRoot : null);
			if (val == null || anchor == null)
			{
				return;
			}
			VegetaKiSfxPunch.Start(player, cardPlay);
			int num = Math.Max(1, Math.Min(5, punches));
			bool overhand = cardPlay != null && cardPlay.Card is VegetaPowerfulOverhandStrike;
			bool whole = overhand || (cardPlay != null && cardPlay.Card is VegetaAllOutAttack);
			if (overhand)
			{
				val.CreateTimer(0.115 - VegetaKiBlows.OverhandLead, true, false, false).Timeout += delegate { Overhand(model, player, cardPlay); };
			}
			for (int i = 0; i < num; i++)
			{
				val.CreateTimer((double)(0.06f + (float)i * 0.21f), true, false, false).Timeout += delegate
				{
					try
					{
						if (GodotObject.IsInstanceValid((GodotObject)(object)model) && GodotObject.IsInstanceValid((GodotObject)(object)anchor) && !whole && !VegetaPoseAttacks.OwnBlow(cardPlay))
						{
							WindStreak(model, player);
						}
					}
					catch (Exception __caught1) { VegetaMod.VegetaCode.Characters.VegetaLog.Caught(__caught1, "VegetaFxPunch");
					}
				};
				val.CreateTimer((double)(0.115f + (float)i * 0.21f), true, false, false).Timeout += delegate
				{
					try
					{
						Feedback((ShakeStrength)1, (ShakeDuration)1, false);
						if (whole || VegetaPoseAttacks.OwnBlow(cardPlay))
						{
							return;
						}
						foreach (Creature item in VegetaFxKit.BeamVictims(player, cardPlay))
						{
							VegetaPoseEventAndVfxFixes.MeleeImpact(item, GodotObject.IsInstanceValid(model) && model.FlipH ? -1f : 1f);
						}
					}
					catch (Exception __caught2) { VegetaMod.VegetaCode.Characters.VegetaLog.Caught(__caught2, "VegetaFxPunch");
					}
				};
			}
		}

		private static Node Layer()
		{
			NCombatRoom room = NCombatRoom.Instance;
			return room == null ? null : room.CombatVfxContainer;
		}

		// the air his fist tears open, as high as the fist of his attack picture
		private static void WindStreak(Sprite2D model, Player player)
		{
			Vector2 fist = VegetaFrames.FistFor(VegetaFormVisuals.ResolveAttackPosePath(player.Creature));
			VegetaKiBlows.Wind(Layer(), model, model.ToGlobal(new Vector2(0f, fist.Y - 1024f)).Y);
		}

		// an ordinary punch lands, thrown to the right (<side> 1) or the left; violet while Dirty Fireworks is playing
		public static void Impact(Creature enemy, float side)
		{
			try
			{
				NCreature node = enemy == null || enemy.CurrentHp <= 0 ? null : VegetaFxKit.NodeOf(enemy);
				if (node == null)
				{
					return;
				}
				bool violet = Time.GetTicksMsec() <= VegetaPoseEventAndVfxFixes.s_dfUntilMs;
				VegetaKiBlows.Punch(Layer(), node.VfxSpawnPosition, side, 1f, violet ? new Vector3(0.70f, 0.30f, 1f) : (Vector3?)null);
			}
			catch (Exception ex)
			{
				VegetaLog.Caught(ex, "VegetaFxPunch.Impact");
			}
		}

		private static void Overhand(Sprite2D model, Player player, CardPlay cardPlay)
		{
			try
			{
				System.Collections.Generic.List<Creature> foes = VegetaFxKit.BeamVictims(player, cardPlay);
				NCreature node = foes.Count == 0 ? null : VegetaFxKit.NodeOf(foes[0]);
				if (node != null && GodotObject.IsInstanceValid(model))
				{
					VegetaKiBlows.Overhand(Layer(), model, node, node.VfxSpawnPosition, node.GlobalPosition.Y);
				}
			}
			catch (Exception ex)
			{
				VegetaLog.Caught(ex, "VegetaFxPunch.Overhand");
			}
		}

		// All Out Attack's hit: comes with the damage
		public static Node2D AllOut(CardModel card, Creature enemy)
		{
			Node2D holder = VegetaFxKi.HolderAtChest("VegetaAllOutAttackFx", enemy);
			try
			{
				NCreature node = VegetaFxKit.NodeOf(enemy);
				if (node != null)
				{
					VegetaKiBlows.AllOut(holder, VegetaFxKit.ModelOf(VegetaFxKit.NodeOf(card.Owner.Creature)), node, node.VfxSpawnPosition, node.GlobalPosition.Y);
				}
			}
			catch (Exception ex)
			{
				VegetaLog.Caught(ex, "VegetaFxPunch.AllOut");   // the damage never waits for a picture
			}
			return holder;
		}
	}
}
