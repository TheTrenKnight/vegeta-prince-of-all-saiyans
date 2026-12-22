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

		private static readonly Color Core;

		private static readonly Color Edge;

		private static readonly Color Rim;

		private static readonly Color Tint;

		private static bool s_hakai;

		private static ulong s_hakaiAtMs;

		private static ulong s_blowAtMs;

		private static readonly Dictionary<string, Texture2D> s_tex;

		private static Material s_add;

		private static readonly Random s_rng;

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

		private static float Rand(float a, float b)
		{
			return a + (float)s_rng.NextDouble() * (b - a);
		}

		private static Texture2D Glow(int size, Color inner, Color outer)
		{
			string key = string.Concat("glow", size, inner, outer);
			Texture2D value;
			if (!s_tex.TryGetValue(key, out value))
			{
				object obj = VegetaCombatPresentation.CreateRadialGlowTexture(size, inner, outer);
				value = (Texture2D)((obj is Texture2D) ? obj : null);
				s_tex[key] = value;
			}
			return value;
		}

		private static Texture2D Ring(int size, float thickness, Color inner, Color outer)
		{
			string key = string.Concat("ring", size, "/", thickness, inner, outer);
			Texture2D value;
			if (!s_tex.TryGetValue(key, out value))
			{
				object obj = VegetaCombatPresentation.CreateRingTexture(size, thickness, inner, outer);
				value = (Texture2D)((obj is Texture2D) ? obj : null);
				s_tex[key] = value;
			}
			return value;
		}

		private static Texture2D Shard()
		{
			Texture2D value;
			if (!s_tex.TryGetValue("shard", out value))
			{
				object obj = VegetaCombatPresentation.CreateShardTexture(64, 16, Core, Edge);
				value = (Texture2D)((obj is Texture2D) ? obj : null);
				s_tex["shard"] = value;
			}
			return value;
		}

		private static Texture2D Sphere()
		{
			return VegetaLookCraft.Sphere();
		}

		private static Material Additive()
		{
			if (s_add == null)
			{
				object obj = VegetaCombatPresentation.CreateAdditiveMaterial();
				s_add = (Material)((obj is Material) ? obj : null);
			}
			return s_add;
		}

		private static Sprite2D Sprite(Node parent, Texture2D tex, bool additive, float alpha, int z, float scale)
		{
			Sprite2D val = new Sprite2D();
			val.Texture = tex;
			val.Centered = true;
			if (additive)
			{
				((CanvasItem)val).Material = Additive();
			}
			((CanvasItem)val).Modulate = new Color(1f, 1f, 1f, alpha);
			((CanvasItem)val).ZIndex = z;
			((Node2D)val).Scale = Vector2.One * scale;
			parent.AddChild((Node)(object)val, false, (Node.InternalMode)0);
			return val;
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
					num = 0.125f;
					num2 = 0.205f;
				}
			}
			VegetaCombatPresentation.TrySwapToPose(val, model, text2, 0.61f);
			float num3 = (model.FlipH ? (-1f) : 1f);
			Rect2 rect = model.GetRect();
			Vector2 val2 = ((Node2D)model).ToGlobal(new Vector2(rect.Position.X + rect.Size.X * (0.5f + num * num3), rect.Position.Y + rect.Size.Y * num2));
			s_blowAtMs = Time.GetTicksMsec() + 4230;
			Node2D ball = Holder("VegetaHakaiBall", 42);
			ball.GlobalPosition = val2;
			Sprite2D val3 = Sprite((Node)(object)ball, Glow(128, Core, Edge), true, 0f, 0, 0.1f);
			Sprite2D val4 = Sprite((Node)(object)ball, Sphere(), false, 1f, 0, 0.05f);
			Sprite2D val5 = Sprite((Node)(object)ball, Ring(128, 0.2f, Rim, Core), true, 0f, 0, 0.05f);
			Sprite2D val6 = Sprite((Node)(object)ball, Glow(128, Rim, Edge), true, 0f, -1, 0.1f);
			Tween val7 = ((Node)val6).CreateTween();
			val7.SetParallel(true);
			val7.TweenProperty((GodotObject)(object)val6, (NodePath)("modulate:a"), (Variant)(0.6f), 0.2);
			val7.TweenProperty((GodotObject)(object)val6, (NodePath)("scale"), (Variant)(Vector2.One * 3.6f), 0.550000011920929).SetTrans((Tween.TransitionType)1).SetEase((Tween.EaseType)1);
			Texture2D tex = Glow(32, new Color(1f, 0.92f, 1f, 1f), Rim);
			for (int i = 0; i < 7; i++)
			{
				Sprite2D sp = Sprite((Node)(object)ball, tex, true, 1f, 0, 0.9f);
				float a0 = (float)Math.PI * 2f * (float)i / 7f;
				int kk = i;
				Tween val8 = ((Node)sp).CreateTween();
				val8.TweenMethod(Callable.From<float>((Action<float>)delegate(float t)
				{
					if (GodotObject.IsInstanceValid((GodotObject)(object)sp))
					{
						float num6 = Mathf.Lerp(18f, 58f, Math.Min(1f, t));
						((Node2D)sp).Position = new Vector2(Mathf.Cos(a0 + t * 9f), Mathf.Sin(a0 + t * 9f)) * num6 * (0.8f + 0.4f * Mathf.Sin(t * 37f + (float)kk));
						Color modulate = ((CanvasItem)sp).Modulate;
						modulate.A = 0.5f + 0.5f * Mathf.Sin(t * 53f + (float)kk * 2f);
						((CanvasItem)sp).Modulate = modulate;
					}
				}), (Variant)(0f), (Variant)(1f), 0.8100000023841858);
			}
			Tween val9 = ((Node)ball).CreateTween();
			val9.SetParallel(true);
			val9.TweenProperty((GodotObject)(object)val3, (NodePath)("modulate:a"), (Variant)(1f), 0.15);
			val9.TweenProperty((GodotObject)(object)val3, (NodePath)("scale"), (Variant)(Vector2.One * 2.2f), 0.550000011920929).SetTrans((Tween.TransitionType)10).SetEase((Tween.EaseType)1);
			val9.TweenProperty((GodotObject)(object)val4, (NodePath)("scale"), (Variant)(Vector2.One * 0.8f), 0.550000011920929).SetTrans((Tween.TransitionType)10).SetEase((Tween.EaseType)1);
			val9.TweenProperty((GodotObject)(object)val5, (NodePath)("modulate:a"), (Variant)(1f), 0.2);
			val9.TweenProperty((GodotObject)(object)val5, (NodePath)("scale"), (Variant)(Vector2.One * 0.9f), 0.550000011920929).SetTrans((Tween.TransitionType)10).SetEase((Tween.EaseType)1);
			val9.TweenProperty((GodotObject)(object)val5, (NodePath)("rotation"), (Variant)((float)Math.PI * 3f), 0.8100000023841858);
			Texture2D tex2 = Glow(64, Core, Edge);
			for (int num4 = 0; num4 < 14; num4++)
			{
				float num5 = (float)Math.PI * 2f * (float)num4 / 14f + Rand(0f, 0.3f);
				Node2D mh = Holder("VegetaHakaiMote", 41);
				mh.GlobalPosition = val2 + new Vector2(Mathf.Cos(num5), Mathf.Sin(num5)) * Rand(110f, 200f);
				Sprite2D val10 = Sprite((Node)(object)mh, tex2, true, 0f, 0, Rand(0.22f, 0.42f));
				Tween val11 = ((Node)mh).CreateTween();
				val11.TweenInterval((double)Rand(0f, 0.25f));
				val11.TweenProperty((GodotObject)(object)val10, (NodePath)("modulate:a"), (Variant)(1f), 0.05);
				val11.Parallel().TweenProperty((GodotObject)(object)mh, (NodePath)("global_position"), (Variant)(val2), (double)Rand(0.22f, 0.3f)).SetTrans((Tween.TransitionType)5)
					.SetEase((Tween.EaseType)0);
				val11.TweenCallback(Callable.From((Action)delegate
				{
					Free((Node)(object)mh);
				}));
			}
			After(0.55f, delegate
			{
				if (GodotObject.IsInstanceValid((GodotObject)(object)ball))
				{
					Vector2 to;
					if (!Chest(target, out to))
					{
						to = targetWorld;
					}
					Tween val12 = ((Node)ball).CreateTween();
					val12.TweenProperty((GodotObject)(object)ball, (NodePath)("global_position"), (Variant)(to), 0.25999999046325684).SetTrans((Tween.TransitionType)4).SetEase((Tween.EaseType)0);
					val12.TweenCallback(Callable.From((Action)delegate
					{
						Free((Node)(object)ball);
						SphereAt(to + new Vector2(0f, 8f), target);
					}));
					Trail(ball);
				}
			});
			return true;
		}

		private static void Trail(Node2D ball)
		{
			Texture2D tex = Glow(128, Core, Edge);
			int num = 7;
			for (int i = 0; i < num; i++)
			{
				After((float)i / 30f, delegate
				{
					if (GodotObject.IsInstanceValid((GodotObject)(object)ball) && NCombatRoom.Instance != null)
					{
						Node2D h = Holder("VegetaHakaiTrail", 41);
						h.GlobalPosition = ball.GlobalPosition;
						Sprite2D val = Sprite((Node)(object)h, tex, true, 0.8f, 0, 1.9f);
						Tween val2 = ((Node)h).CreateTween();
						val2.SetParallel(true);
						val2.TweenProperty((GodotObject)(object)val, (NodePath)("modulate:a"), (Variant)(0f), 0.16);
						val2.TweenProperty((GodotObject)(object)val, (NodePath)("scale"), (Variant)(Vector2.One * 0.4f), 0.16);
						val2.Chain().TweenCallback(Callable.From((Action)delegate
						{
							Free((Node)(object)h);
						}));
					}
				});
			}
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

		private static void SphereAt(Vector2 centre, Creature target)
		{
			if (NCombatRoom.Instance == null)
			{
				return;
			}
			float num = 3.4375f;
			Node2D s = Holder("VegetaHakaiSphere", 42);
			s.GlobalPosition = centre;
			Sprite2D val = Sprite((Node)(object)s, Glow(128, Rim, Edge), true, 0.45f, -2, 0.6f);
			Sprite2D val2 = Sprite((Node)(object)s, Glow(128, Core, Edge), true, 0.85f, -1, 0.6f);
			Sprite2D val3 = Sprite((Node)(object)s, Sphere(), false, 0.88f, 0, 0.6f);
			Sprite2D val4 = Sprite((Node)(object)s, Ring(128, 0.2f, Rim, Core), true, 1f, 1, 0.6f);
			Tween val5 = ((Node)s).CreateTween();
			val5.SetParallel(true);
			val5.TweenProperty((GodotObject)(object)val, (NodePath)("scale"), (Variant)(Vector2.One * (num * 3.5f)), 0.30000001192092896).SetTrans((Tween.TransitionType)10).SetEase((Tween.EaseType)1);
			val5.TweenProperty((GodotObject)(object)val2, (NodePath)("scale"), (Variant)(Vector2.One * (num * 2.75f)), 0.30000001192092896).SetTrans((Tween.TransitionType)10).SetEase((Tween.EaseType)1);
			val5.TweenProperty((GodotObject)(object)val3, (NodePath)("scale"), (Variant)(Vector2.One * num), 0.30000001192092896).SetTrans((Tween.TransitionType)10).SetEase((Tween.EaseType)1);
			val5.TweenProperty((GodotObject)(object)val4, (NodePath)("scale"), (Variant)(Vector2.One * (num / 0.78f)), 0.30000001192092896).SetTrans((Tween.TransitionType)10).SetEase((Tween.EaseType)1);
			Sprite2D foe = TargetSprite(target);
			Color original = ((foe != null) ? ((CanvasItem)foe).Modulate : Colors.White);
			if (foe != null)
			{
				Tween val6 = ((Node)foe).CreateTween();
				val6.TweenProperty((GodotObject)(object)foe, (NodePath)("modulate"), (Variant)(new Color(Tint.R, Tint.G, Tint.B, original.A)), 0.25);
			}
			Tween val7 = ((Node)s).CreateTween().SetLoops(6);
			val7.TweenProperty((GodotObject)(object)s, (NodePath)("scale"), (Variant)(Vector2.One * 1.04f), 0.25).SetTrans((Tween.TransitionType)1);
			val7.TweenProperty((GodotObject)(object)s, (NodePath)("scale"), (Variant)(Vector2.One), 0.25).SetTrans((Tween.TransitionType)1);
			Tween val8 = ((Node)val4).CreateTween();
			val8.TweenProperty((GodotObject)(object)val4, (NodePath)("rotation"), (Variant)((float)Math.PI * 4f), 3.300000011920929);
			Texture2D tex = Glow(32, new Color(1f, 0.92f, 1f, 1f), Rim);
			for (int i = 0; i < 12; i++)
			{
				Sprite2D sp = Sprite((Node)(object)s, tex, true, 1f, 0, 1.4f);
				float a0 = (float)Math.PI * 2f * (float)i / 12f;
				int ii = i;
				Tween val9 = ((Node)sp).CreateTween();
				val9.TweenMethod(Callable.From<float>((Action<float>)delegate(float t)
				{
					if (GodotObject.IsInstanceValid((GodotObject)(object)sp))
					{
						float num4 = 220f * (0.55f + 0.4f * Math.Abs(Mathf.Sin(t * 7f + (float)ii)));
						((Node2D)sp).Position = new Vector2(Mathf.Cos(a0 + t * 2.4f), Mathf.Sin(a0 + t * 2.4f)) * num4;
						Color modulate = ((CanvasItem)sp).Modulate;
						modulate.A = Mathf.Clamp(0.5f + 0.6f * Mathf.Sin(t * 41f + (float)ii * 2f), 0f, 1f);
						((CanvasItem)sp).Modulate = modulate;
					}
				}), (Variant)(0f), (Variant)(3.3f), 3.300000011920929);
			}
			Texture2D mote = Glow(64, Core, Edge);
			int num2 = 37;
			for (int num3 = 0; num3 < num2; num3++)
			{
				After(0.3f + (float)num3 * 0.08f, delegate
				{
					if (GodotObject.IsInstanceValid((GodotObject)(object)s) && NCombatRoom.Instance != null)
					{
						float num4 = Rand(0f, (float)Math.PI * 2f);
						Vector2 val10 = default(Vector2);
						val10 = new Vector2(Mathf.Cos(num4), Mathf.Sin(num4));
						Node2D mh = Holder("VegetaHakaiMote", 41);
						mh.GlobalPosition = centre + val10 * Rand(300f, 390f);
						Sprite2D val11 = Sprite((Node)(object)mh, mote, true, 0f, 0, Rand(0.3f, 0.6f));
						Tween val12 = ((Node)mh).CreateTween();
						val12.TweenProperty((GodotObject)(object)val11, (NodePath)("modulate:a"), (Variant)(1f), 0.05);
						val12.Parallel().TweenProperty((GodotObject)(object)mh, (NodePath)("global_position"), (Variant)(centre + val10 * 220f * 0.8f), 0.3).SetTrans((Tween.TransitionType)5)
							.SetEase((Tween.EaseType)0);
						val12.TweenCallback(Callable.From((Action)delegate
						{
							Free((Node)(object)mh);
						}));
					}
				});
			}
			After(3.3f, delegate
			{
				if (GodotObject.IsInstanceValid((GodotObject)(object)s))
				{
					Tween val10 = ((Node)s).CreateTween();
					val10.TweenProperty((GodotObject)(object)s, (NodePath)("scale"), (Variant)(Vector2.One * 0.82f), 0.11999999731779099).SetTrans((Tween.TransitionType)5).SetEase((Tween.EaseType)0);
					val10.TweenCallback(Callable.From((Action)delegate
					{
						Feedback();
						Blow(centre);
						Tween val11 = ((Node)s).CreateTween();
						val11.SetParallel(true);
						val11.TweenProperty((GodotObject)(object)s, (NodePath)("scale"), (Variant)(Vector2.One * 1.6f), 0.25).SetTrans((Tween.TransitionType)4).SetEase((Tween.EaseType)1);
						val11.TweenProperty((GodotObject)(object)s, (NodePath)("modulate:a"), (Variant)(0f), 0.25);
						val11.Chain().TweenCallback(Callable.From((Action)delegate
						{
							Free((Node)(object)s);
						}));
						if (foe != null && GodotObject.IsInstanceValid((GodotObject)(object)foe))
						{
							Tween val12 = ((Node)foe).CreateTween();
							val12.TweenInterval(0.15);
							val12.TweenProperty((GodotObject)(object)foe, (NodePath)("modulate"), (Variant)(original), 0.3);
						}
					}));
				}
			});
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

		private static void Blow(Vector2 target)
		{
			if (NCombatRoom.Instance == null)
			{
				return;
			}
			Node2D fh = Holder("VegetaHakaiFlash", 43);
			fh.GlobalPosition = target;
			Sprite2D val = Sprite((Node)(object)fh, Glow(128, new Color(1f, 0.93f, 1f, 1f), Core), true, 1f, 0, 2f);
			Tween val2 = ((Node)fh).CreateTween();
			val2.TweenProperty((GodotObject)(object)val, (NodePath)("scale"), (Variant)(Vector2.One * 11f), 0.2).SetTrans((Tween.TransitionType)4).SetEase((Tween.EaseType)1);
			val2.TweenProperty((GodotObject)(object)val, (NodePath)("modulate:a"), (Variant)(0f), 0.3);
			val2.TweenCallback(Callable.From((Action)delegate
			{
				Free((Node)(object)fh);
			}));
			Node2D rh = Holder("VegetaHakaiRing", 42);
			rh.GlobalPosition = target + new Vector2(0f, 150f);
			Sprite2D val3 = Sprite((Node)(object)rh, Ring(160, 0.085f, new Color(1f, 0.85f, 1f, 1f), Core), true, 0.95f, 0, 1f);
			((Node2D)val3).Scale = new Vector2(1.2f, 0.5f);
			Tween val4 = ((Node)rh).CreateTween();
			val4.SetParallel(true);
			val4.TweenProperty((GodotObject)(object)val3, (NodePath)("scale"), (Variant)(new Vector2(8f, 3.36f)), 0.34).SetTrans((Tween.TransitionType)4).SetEase((Tween.EaseType)1);
			val4.TweenProperty((GodotObject)(object)val3, (NodePath)("modulate:a"), (Variant)(0f), 0.34).SetTrans((Tween.TransitionType)1).SetEase((Tween.EaseType)0);
			val4.Chain().TweenCallback(Callable.From((Action)delegate
			{
				Free((Node)(object)rh);
			}));
			Texture2D tex = Shard();
			for (int num = 0; num < 24; num++)
			{
				float num2 = (float)Math.PI * 2f * (float)num / 24f + Rand(0f, 0.3f);
				float num3 = Rand(0.9f, 2f);
				Node2D sh = Holder("VegetaHakaiShard", 42);
				sh.GlobalPosition = target;
				Sprite2D val5 = Sprite((Node)(object)sh, tex, true, 1f, 0, 1f);
				((Node2D)val5).Rotation = num2;
				((Node2D)val5).Scale = new Vector2(num3 * 1.1f, num3 * 0.9f);
				Tween val6 = ((Node)sh).CreateTween();
				val6.SetParallel(true);
				val6.TweenProperty((GodotObject)(object)sh, (NodePath)("global_position"), (Variant)(target + new Vector2(Mathf.Cos(num2), Mathf.Sin(num2) * 0.72f) * Rand(300f, 620f)), 0.3).SetTrans((Tween.TransitionType)4).SetEase((Tween.EaseType)1);
				val6.TweenProperty((GodotObject)(object)val5, (NodePath)("modulate:a"), (Variant)(0f), 0.3).SetTrans((Tween.TransitionType)1).SetEase((Tween.EaseType)0);
				val6.Chain().TweenCallback(Callable.From((Action)delegate
				{
					Free((Node)(object)sh);
				}));
			}
			Texture2D tex2 = Glow(64, Core, Edge);
			for (int num4 = 0; num4 < 26; num4++)
			{
				Node2D eh = Holder("VegetaHakaiEmber", 40);
				eh.GlobalPosition = target + new Vector2(Rand(-0.5f, 0.5f) * 380f, Rand(-0.5f, 0.5f) * 340f);
				Sprite2D val7 = Sprite((Node)(object)eh, tex2, true, 0.9f, 0, Rand(0.25f, 0.7f));
				Tween val8 = ((Node)eh).CreateTween();
				val8.SetParallel(true);
				val8.TweenProperty((GodotObject)(object)eh, (NodePath)("global_position"), (Variant)(eh.GlobalPosition + new Vector2(Rand(-0.5f, 0.5f) * 140f, -Rand(160f, 360f))), (double)Rand(0.5f, 0.9f)).SetTrans((Tween.TransitionType)1).SetEase((Tween.EaseType)1);
				val8.TweenProperty((GodotObject)(object)val7, (NodePath)("modulate:a"), (Variant)(0f), (double)Rand(0.45f, 0.8f));
				val8.Chain().TweenCallback(Callable.From((Action)delegate
				{
					Free((Node)(object)eh);
				}));
			}
		}

		static VegetaHakaiVfx()
		{
			Core = new Color(0.78f, 0.42f, 1f, 1f);
			Edge = new Color(0.34f, 0.03f, 0.52f, 1f);
			Rim = new Color(0.96f, 0.42f, 1f, 1f);
			Tint = new Color(0.62f, 0.3f, 0.95f, 1f);
			s_tex = new Dictionary<string, Texture2D>();
			s_rng = new Random();
		}
	}
}
