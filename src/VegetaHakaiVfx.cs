using System;
using VegetaMod.VegetaCode.Compatibility;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using Godot;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using VegetaMod.VegetaCode.Characters;
using MegaCrit.Sts2.Core.Nodes.Vfx.Utilities;
using VegetaMod.VegetaCode.Cards;

namespace VegetaMod.VegetaCode.Presentation
{
	public static class VegetaHakaiVfx
	{

		private static readonly Color Tint;

		private const float Small = 51f, Big = 260f, BlowAt = 4.23f;

		private static readonly Vector3[] Ki = { new Vector3(0.82f, 0.136f, 0.896f), new Vector3(1f, 0.80f, 0.96f) };

		private static bool s_hakai;

		private static ulong s_hakaiAtMs;

		private static ulong s_blowAtMs;

		[SpecialName]
		private static bool get_s_hakaiNow()
		{
			if (s_hakai)
			{
				return Time.GetTicksMsec() - s_hakaiAtMs < 250;
			}
			return false;
		}

		[SpecialName]
		private static void set_s_hakaiNow(bool value)
		{
			s_hakai = value;
			s_hakaiAtMs = Time.GetTicksMsec();
		}

		private static Node2D Holder(string name, int z)
		{
			Node2D val = new Node2D();
			((Node)val).Name = (StringName)(name);
			((CanvasItem)val).ZIndex = z;
			((CanvasItem)val).ZAsRelative = false;
			((Node)NCombatRoom.Instance).AddChild((Node)(object)val, false, (Node.InternalMode)0);
			return val;
		}

		private static void Free(Node n)
		{
			if (n != null && GodotObject.IsInstanceValid((GodotObject)(object)n))
			{
				n.QueueFree();
			}
		}

		private static void After(float seconds, Action a)
		{
			MainLoop mainLoop = Engine.GetMainLoop();
			SceneTree val = (SceneTree)(object)((mainLoop is SceneTree) ? mainLoop : null);
			if (val == null)
			{
				return;
			}
			val.CreateTimer((double)seconds, true, false, false).Timeout += delegate
			{
				try
				{
					a();
				}
				catch (Exception ex)
				{
					GD.PrintErr("[Vegeta][Hakai] step failed: " + ex.Message);
				}
			};
		}

		public static int RepeatCount(string cardEntryId)
		{
			set_s_hakaiNow(string.Equals(cardEntryId, "VEGETAMOD-VEGETA_HAKAI", StringComparison.OrdinalIgnoreCase));
			object obj = VegetaCombatPresentation.ResolveAttackRepeatCount(cardEntryId);
			if (!(obj is int))
			{
				return 1;
			}
			return (int)obj;
		}

		public static void Windup(Sprite2D staticModel, int repeatCount, Vector2 basePos, Vector2 baseScale, float scaleMultiplier)
		{
			if (!get_s_hakaiNow())
			{
				VegetaCombatPresentation.PlayWindupTween(staticModel, repeatCount, basePos, baseScale, scaleMultiplier);
			}
		}

		public static void SwapPose(Creature creature, Sprite2D staticModel, string posePath, float durationSeconds)
		{
			if (!get_s_hakaiNow())
			{
				VegetaCombatPresentation.TrySwapToPose(creature, staticModel, posePath, durationSeconds);
			}
		}

		public static void ScheduleMelee(Sprite2D staticModel, Node visualsRoot, Player player, CardPlay cardPlay, int repeatCount)
		{
			if (!get_s_hakaiNow())
			{
				VegetaPoseEventAndVfxFixes.ScheduleMelee(staticModel, visualsRoot, player, cardPlay, repeatCount);
			}
		}

		public static AttackCommand FromCard(AttackCommand command, CardModel card, CardPlay cardPlay)
		{
			AttackCommand val = command.FromVegetaCard(card, cardPlay);
			try
			{
				ulong ticksMsec = Time.GetTicksMsec();
				if (s_blowAtMs > ticksMsec && s_blowAtMs - ticksMsec < 6000)
				{
					float num = (float)(s_blowAtMs - ticksMsec) / 1000f;
					val = val.WithWaitBeforeHit(num, num);
				}
			}
			catch (Exception ex)
			{
				GD.PrintErr("[Vegeta][Hakai] damage wait skipped: " + ex.Message);
			}
			return val;
		}

		public static void HakaiVfx(Player player, CardPlay cardPlay, Node visualsRoot, Sprite2D staticModel)
		{
			set_s_hakaiNow(false);
			try
			{
				if (Ball(player, cardPlay, staticModel))
				{
					return;
				}
			}
			catch (Exception ex)
			{
				GD.PrintErr("[Vegeta][Hakai] ball failed: " + ex.Message);
			}
			s_blowAtMs = 0uL;
		}

		private static bool Chest(Creature creature, out Vector2 world)
		{
			world = Vector2.Zero;
			if (VegetaCombatPresentation.TryGetCreatureChestWorld(creature, out world))
			{
				return true;
			}
			world = Vector2.Zero;
			return false;
		}

		private static bool Ball(Player player, CardPlay cardPlay, Sprite2D model)
		{
			Creature val = ((player != null) ? player.Creature : null);
			if (val == null || model == null || NCombatRoom.Instance == null)
			{
				return false;
			}
			object obj = cardPlay.Target;
			if (obj == null)
			{
				object obj2 = VegetaCombatPresentation.ResolvePrimaryBeamTarget(player, cardPlay);
				obj = ((obj2 is Creature) ? obj2 : null);
			}
			Creature target = (Creature)obj;
			Vector2 targetWorld;
			if (target == null || !Chest(target, out targetWorld))
			{
				return false;
			}
			string text = VegetaFormVisuals.ResolveAttackPosePath(val);
			string text2 = text;
			float num = VegetaThrowHand.ThrowHx(player);
			float num2 = VegetaThrowHand.ThrowHy(player);
			if (!string.IsNullOrEmpty(text) && text.EndsWith("_attack_pose.png", StringComparison.Ordinal))
			{
				string text3 = text.Substring(0, text.Length - "_attack_pose.png".Length) + "_power_ball_pose.png";
				if (ResourceLoader.Exists(text3, ""))
				{
					text2 = text3;
					Vector2 ballAt = VegetaFrames.BallPointOf(text3);
					num = ballAt.X;
					num2 = ballAt.Y;
					string bare = text.Substring(0, text.Length - "_attack_pose.png".Length) + "_hakai_pose.png";
					if (ResourceLoader.Exists(bare, ""))
					{
						text2 = bare;
					}
				}
			}
			VegetaCombatPresentation.TrySwapToPose(val, model, text2, 0.61f);
			string thrown = null;
			if (text2.EndsWith("_hakai_pose.png", StringComparison.Ordinal))
			{
				thrown = VegetaGreatApeBeamPoses.ThrowPoseFor(model);
				After(0.45f, delegate
				{
					if (!val.IsDead && GodotObject.IsInstanceValid(model))
					{
						VegetaCombatPresentation.TrySwapToPose(val, model, thrown, 0.6f);
					}
				});
			}
			float num3 = (model.FlipH ? (-1f) : 1f);
			Rect2 rect = model.GetRect();
			Vector2 val2 = ((Node2D)model).ToGlobal(new Vector2(rect.Position.X + rect.Size.X * (0.5f + num * num3), rect.Position.Y + rect.Size.Y * num2));
			s_blowAtMs = Time.GetTicksMsec() + (ulong)(BlowAt * 1000f);
			Vector2 palms = val2;
			if (thrown != null)
			{
				Vector2 palm = VegetaGreatApeBeamPoses.Fire(model);
				palms = VegetaChargeOrb.InFront(model, thrown, ((Node2D)model).ToGlobal(new Vector2((palm.X - 1024f) * num3, palm.Y - 1024f)), Small * 0.8f);
			}
			Play(val2, palms, target, targetWorld);
			return true;
		}

		// In his hands .. 0.45, to his palms .. 0.55, flies .. 0.81, swells round the enemy and holds him, draws in 4.11 .. 4.23,
		// then the blast and bits of him that drift off.
		private static void Play(Vector2 hands, Vector2 palms, Creature target, Vector2 targetWorld)
		{
			Node2D root = Holder("VegetaHakaiBall", 42);
			Sprite2D ring = VegetaKiMoves.Ring(root, Ki), tail = VegetaKiMoves.Tail(root, Ki), ball = VegetaKiMoves.Destruction(root), blast = VegetaKiMoves.Ball(root, Ki);
			VegetaKiMoves.Dust dust = new VegetaKiMoves.Dust(root, Ki[0], 80, 230f, 1.1f, 70);
			Vector2 to = targetWorld, floor = targetWorld;
			Sprite2D foe = null;
			Color original = Colors.White;
			int step = 0;
			const float length = BlowAt + 1.1f;
			Tween tw = ((Node)root).CreateTween();
			tw.TweenMethod(Callable.From<float>((Action<float>)delegate(float t)
			{
				if (!GodotObject.IsInstanceValid((GodotObject)(object)root) || !((Node)root).IsInsideTree())
				{
					return;
				}
				if (t >= 0.55f && step == 0)
				{
					step = 1;
					Vector2 now;
					to = Chest(target, out now) ? now : targetWorld;
					floor = Floor(target, to);
					to += new Vector2(0f, 8f);
				}
				if (t >= 0.81f && step == 1)
				{
					step = 2;
					foe = TargetSprite(target);
					if (foe != null)
					{
						original = ((CanvasItem)foe).Modulate;
						((Node)foe).CreateTween().TweenProperty((GodotObject)(object)foe, (NodePath)("modulate"), (Variant)(new Color(Tint.R, Tint.G, Tint.B, original.A)), 0.25);
					}
				}
				if (t >= BlowAt && step == 2)
				{
					step = 3;
					VegetaKiMoves.Hide(ball);
					Feedback();
					if (foe != null && GodotObject.IsInstanceValid((GodotObject)(object)foe))
					{
						Tween back = ((Node)foe).CreateTween();
						back.TweenInterval(0.15);
						back.TweenProperty((GodotObject)(object)foe, (NodePath)("modulate"), (Variant)(original), 0.3);
					}
				}
				VegetaKiMoves.Hide(tail);
				if (t < 0.55f)
				{
					float push = VegetaKiMoves.Win(t, 0.45f, 0.55f);
					VegetaKiMoves.SetDestruction(ball, hands.Lerp(palms, push * push * (3f - 2f * push)), Small * (0.15f + 0.85f * VegetaKiMoves.Out(t / 0.55f)), t);
				}
				else if (t < 0.81f)
				{
					float e = (t - 0.55f) / 0.26f;
					Vector2 at = palms.Lerp(to, e * e);
					VegetaKiMoves.SetTail(tail, palms, at, 48f, t, 9f);
					VegetaKiMoves.SetDestruction(ball, at, Small, t);
				}
				else if (t < BlowAt)
				{
					VegetaKiMoves.SetDestruction(ball, to, (Small + (Big - Small) * VegetaKiMoves.Out((t - 0.81f) / 0.3f)) * (1f - 0.18f * VegetaKiMoves.Win(t, BlowAt - 0.12f, BlowAt)), t);
				}
				float u = t - BlowAt;
				if (u >= 0f)
				{
					float go = VegetaKiMoves.Out(u / 0.4f);
					VegetaKiMoves.SetRing(ring, floor, new Vector2(200f + 900f * go, 60f + 300f * go), t, 1f - VegetaKiMoves.Win(u, 0.1f, 0.45f));
					VegetaKiMoves.SetBurst(blast, to, 225f, u, 0.6f, t);
					dust.Set(to, u + 0.1f);
				}
			}), (Variant)(0f), (Variant)(length), (double)length);
			tw.TweenCallback(Callable.From((Action)delegate
			{
				Free((Node)(object)root);
			}));
		}

		// the ground under the enemy
		private static Vector2 Floor(Creature target, Vector2 chest)
		{
			NCreature node = NCombatRoom.Instance.GetCreatureNode(target);
			float y = ((node != null) ? ((Control)node).GlobalPosition.Y : (chest.Y + 150f));
			return new Vector2(chest.X, Mathf.Clamp(y, chest.Y + 30f, chest.Y + 260f));
		}

		private static Sprite2D TargetSprite(Creature target)
		{
			NCombatRoom instance = NCombatRoom.Instance;
			NCreature val = ((instance != null && target != null) ? instance.GetCreatureNode(target) : null);
			Node val2 = (Node)(object)((val != null) ? val.Visuals : null);
			if (val2 == null)
			{
				return null;
			}
			return val2.GetNodeOrNull<Sprite2D>((NodePath)("StaticModel")) ?? val2.GetNodeOrNull<Sprite2D>((NodePath)("Visuals/StaticModel"));
		}

		private static void Feedback()
		{
			try
			{
				VegetaCombatPresentation.PlayImpactFeedback((ShakeStrength)4, (ShakeDuration)2, true);
			}
			catch (Exception ex)
			{
				GD.PrintErr("[Vegeta][Hakai] shake skipped: " + ex.Message);
			}
		}

		static VegetaHakaiVfx()
		{
			Tint = new Color(0.62f, 0.3f, 0.95f, 1f);
		}
	}
}
