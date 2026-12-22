using System;
using System.Collections.Generic;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Vfx.Utilities;
using VegetaMod.VegetaCode.Characters;
using VegetaMod.VegetaCode.Powers;
using VegetaMod.VegetaCode.Cards;
using VegetaMod.VegetaCode.Forms;

namespace VegetaMod.VegetaCode.Presentation
{
	public static class VegetaPoseAttacks
	{
		public const string Combo = "VEGETAMOD-VEGETA_COMBO_EXTENDER";

		public const string Vicious = "VEGETAMOD-VEGETA_VICIOUS_STRIKE";

		public const string Ruthless = "VEGETAMOD-VEGETA_RUTHLESS_ELIMINATION";

		public const string Tamagami = "VEGETAMOD-VEGETA_TAMAGAMI_NUMBER_TWO";

		public const string Prince = "VEGETAMOD-VEGETA_PRINCE_OF_ALL_SAIYANS";

		private static readonly Vector2 GalickPalm;

		private static readonly Dictionary<string, string> GuardPrefix;

		private static GradientTexture2D s_glow;

		private static GradientTexture2D s_ring;

		private static CanvasItemMaterial s_add;

		public static void AfterCardPlayed(Player player, CardPlay cardPlay)
		{
			try
			{
				CardModel val = ((cardPlay == null) ? null : cardPlay.Card);
				string text = ((val == null || ((AbstractModel)val).Id == (ModelId)null) ? null : ((AbstractModel)val).Id.Entry);
				if (player == null || player.Creature == null || text == null || val.Owner != player || (text != "VEGETAMOD-VEGETA_COMBO_EXTENDER" && text != "VEGETAMOD-VEGETA_DISRUPTING_STRIKE" && text != "VEGETAMOD-VEGETA_VICIOUS_STRIKE" && text != "VEGETAMOD-VEGETA_RUTHLESS_ELIMINATION" && text != "VEGETAMOD-VEGETA_INTERROGATION" && text != "VEGETAMOD-VEGETA_TAMAGAMI_NUMBER_TWO" && text != "VEGETAMOD-VEGETA_PRINCE_OF_ALL_SAIYANS"))
				{
					return;
				}
				Creature creature = player.Creature;
				if (!VegetaFxKit.IsVegeta(creature) || VegetaGogetaPower.IsFused(creature) || creature.IsDead)
				{
					return;
				}
				List<Creature> list = new List<Creature>();
				if (text == "VEGETAMOD-VEGETA_PRINCE_OF_ALL_SAIYANS")
				{
					if (val.CombatState != null)
					{
						foreach (Creature hittableEnemy in val.CombatState.HittableEnemies)
						{
							if (hittableEnemy != null && hittableEnemy.IsAlive)
							{
								list.Add(hittableEnemy);
							}
						}
					}
				}
				else if (cardPlay.Target != null)
				{
					list.Add(cardPlay.Target);
				}
				Play(player, cardPlay, creature, text, list);
			}
			catch (Exception ex)
			{
				GD.PrintErr("[Vegeta] pose attack skipped: " + ex.Message);
			}
		}

		private static void Play(Player player, CardPlay cardPlay, Creature me, string id, List<Creature> foes)
		{
			NCombatRoom instance = NCombatRoom.Instance;
			NCreature val = ((instance == null) ? null : instance.GetCreatureNode(me));
			Sprite2D val2 = ((val == null || val.Visuals == null) ? null : ((Node)val.Visuals).GetNodeOrNull<Sprite2D>(new NodePath("StaticModel")));
			Node val3 = (Node)(object)((instance == null) ? null : instance.CombatVfxContainer);
			if (val2 == null || !GodotObject.IsInstanceValid((GodotObject)(object)val2) || val3 == null)
			{
				return;
			}
			string text = VegetaFormVisuals.ResolveAttackPosePath(me);
			if (string.IsNullOrEmpty(text) || !text.EndsWith("_attack_pose.png", StringComparison.Ordinal))
			{
				return;
			}
			string text2 = text.Substring(0, text.Length - "_attack_pose.png".Length);
			string key = text2.Substring(text2.LastIndexOf('/') + 1);
			Make();
			float k = Mathf.Abs(((Node2D)val2).GlobalScale.Y) / 0.085f;
			float num = (val2.FlipH ? (-1f) : 1f);
			List<Vector2> list = new List<Vector2>();
			foreach (Creature foe in foes)
			{
				NCreature creatureNode = instance.GetCreatureNode(foe);
				if (creatureNode != null)
				{
					list.Add(creatureNode.VfxSpawnPosition);
				}
			}
			if (list.Count == 0)
			{
				list.Add(val.VfxSpawnPosition + new Vector2(400f * num, 0f));
			}
			Vector2 vfxSpawnPosition = val.VfxSpawnPosition;
			Node2D root = new Node2D();
			((CanvasItem)root).ZIndex = 30;
			val3.AddChild((Node)(object)root, false, (Node.InternalMode)0);
			Tween val4 = ((Node)root).CreateTween();
			switch (id)
			{
			case "VEGETAMOD-VEGETA_COMBO_EXTENDER":
				ComboFx(root, val4, list[0], k);
				break;
			case "VEGETAMOD-VEGETA_DISRUPTING_STRIKE":
				DisruptFx(root, val4, list[0], k);
				break;
			case "VEGETAMOD-VEGETA_INTERROGATION":
				InterroFx(root, val4, val2, list[0], k);
				break;
			case "VEGETAMOD-VEGETA_TAMAGAMI_NUMBER_TWO":
				TamagamiFx(root, val4, val2, vfxSpawnPosition, list[0], (foes.Count > 0) ? foes[0] : null, k);
				break;
			case "VEGETAMOD-VEGETA_VICIOUS_STRIKE":
			{
				string value;
				string text5 = (GuardPrefix.TryGetValue(key, out value) ? ("res://Vegeta/Images/Charui/vegeta_combat_model_frame_" + value + "block_1_guard.png") : null);
				if (text5 != null && ResourceLoader.Exists(text5, ""))
				{
					VegetaHakaiVfx.SwapPose(me, val2, text5, 0.14f);
				}
				PunchLater(val2, (Node)(object)val.Visuals, player, cardPlay, me);
				ImpactFx(root, val4, list[0], k, 0.25f);
				break;
			}
			case "VEGETAMOD-VEGETA_RUTHLESS_ELIMINATION":
			{
				string text4 = VegetaFormVisuals.ResolveGalickGunPosePath(me);
				if (!string.IsNullOrEmpty(text4) && ResourceLoader.Exists(text4, ""))
				{
					VegetaHakaiVfx.SwapPose(me, val2, text4, 0.66f);
				}
				Vector2 origin;
				if (!VegetaGreatApeBeam.TryMouthOrigin(val2, me, out origin))
				{
					Vector2 galickPalm = GalickPalm;
					if (val2.FlipH)
					{
						galickPalm.X = 1f - galickPalm.X;
					}
					Rect2 rect = val2.GetRect();
					origin = ((Node2D)val2).ToGlobal(rect.Position + new Vector2(rect.Size.X * galickPalm.X, rect.Size.Y * galickPalm.Y));
				}
				RuthlessFx(root, val4, origin, list[0], k);
				break;
			}
			case "VEGETAMOD-VEGETA_PRINCE_OF_ALL_SAIYANS":
			{
				string text3 = text2 + "_charge_pose.png";
				if (ResourceLoader.Exists(text3, ""))
				{
					VegetaHakaiVfx.SwapPose(me, val2, text3, 0.7f);
				}
				PrinceFx(root, val4, vfxSpawnPosition, list, num, k);
				break;
			}
			}
			val4.TweenCallback(Callable.From((Action)delegate
			{
				if (GodotObject.IsInstanceValid((GodotObject)(object)root))
				{
					((Node)root).QueueFree();
				}
			}));
		}

		private static void PunchLater(Sprite2D model, Node visuals, Player player, CardPlay cardPlay, Creature me)
		{
			SceneTree tree = ((Node)model).GetTree();
			if (tree == null)
			{
				return;
			}
			tree.CreateTimer(0.14, true, false, false).Timeout += delegate
			{
				try
				{
					if (GodotObject.IsInstanceValid((GodotObject)(object)model) && !me.IsDead)
					{
						Melee(player, cardPlay, "VEGETAMOD-VEGETA_VICIOUS_STRIKE", me, model, visuals, VegetaFormVisuals.ResolveAttackPosePath(me), 0.26f);
					}
				}
				catch (Exception ex)
				{
					GD.PrintErr("[Vegeta] Vicious Strike punch skipped: " + ex.Message);
				}
			};
		}

		public static void Melee(Player player, CardPlay cardPlay, string id, Creature me, Sprite2D model, Node visuals, string pose, float hold)
		{
			try
			{
				Creature val = ((cardPlay == null) ? null : cardPlay.Target);
				if (val != null)
				{
					VegetaFormVisuals.RefreshFacingToTarget(me, val);
				}
				if (!string.IsNullOrEmpty(pose) && ResourceLoader.Exists(pose, ""))
				{
					VegetaHakaiVfx.SwapPose(me, model, pose, hold);
				}
				SceneTree tree = (id == VegetaDiveKickPose.Throw && ((Node)model).IsInsideTree()) ? ((Node)model).GetTree() : null;
				if (tree == null)
				{
					MeleeMotion(player, cardPlay, id, me, model, visuals);
					return;
				}
				VegetaFrames.AfterTwoFrames(tree, delegate
				{
					tree.CreateTimer(0.145f, true, false, false).Timeout += delegate
					{
						try
						{
							if (GodotObject.IsInstanceValid((GodotObject)(object)model) && !me.IsDead)
							{
								MeleeMotion(player, cardPlay, id, me, model, visuals);
							}
						}
						catch (Exception ex2)
						{
							GD.PrintErr("[Vegeta] melee skipped: " + ex2.Message);
						}
					};
				});
			}
			catch (Exception ex)
			{
				GD.PrintErr("[Vegeta] melee skipped: " + ex.Message);
			}
		}

		public static void MeleeMotion(Player player, CardPlay cardPlay, string id, Creature me, Sprite2D model, Node visuals)
		{
			ValueTuple<Vector2, Vector2> restTransform = VegetaFormVisuals.GetRestTransform(me);
			VegetaFormRetrieval.Windup(model, 1, restTransform.Item1, restTransform.Item2, 1f, cardPlay);
			if (visuals != null && GodotObject.IsInstanceValid((GodotObject)(object)visuals))
			{
				VegetaFxKit.Play(visuals, "AttackSfx", VegetaCombatPresentation.ResolveAttackSfx(id), -4f, true);
			}
			VegetaHakaiVfx.ScheduleMelee(model, visuals, player, cardPlay, 1);
		}

		private static void ComboFx(Node2D root, Tween tw, Vector2 hit, float k)
		{
			Sprite2D[] s = Glows((Node)(object)root, 3);
			tw.TweenMethod(Callable.From<float>((Action<float>)delegate(float u)
			{
				for (int i = 0; i < 3; i++)
				{
					((CanvasItem)s[i]).Modulate = Fade(Colors.White, 0f);
					float num = (u - 0.17f - 0.04f - (float)i * 0.08f) / 0.18f;
					if (!(num < 0f) && !(num > 1f))
					{
						((Node2D)s[i]).GlobalPosition = hit + new Vector2(0f, (-20f + 18f * (float)i) * k);
						((Node2D)s[i]).Rotation = 0.5f * (float)i - 0.5f;
						((Node2D)s[i]).Scale = new Vector2(0.9f, 0.35f) * (0.4f + 0.6f * num) * k;
						((CanvasItem)s[i]).Modulate = new Color(1f, 0.95f, 0.6f, 1f - num);
					}
				}
			}), (Variant)(0f), (Variant)(0.8f), 0.800000011920929);
		}

		private static void DisruptFx(Node2D root, Tween tw, Vector2 tgt, float k)
		{
			Sprite2D ring = Glow((Node)(object)root, (Texture2D)(object)s_ring);
			Sprite2D[] s = Glows((Node)(object)root, 2);
			tw.TweenMethod(Callable.From<float>((Action<float>)delegate(float u)
			{
				((CanvasItem)ring).Modulate = Fade(Colors.White, 0f);
				((CanvasItem)s[0]).Modulate = Fade(Colors.White, 0f);
				((CanvasItem)s[1]).Modulate = Fade(Colors.White, 0f);
				float num = (u - 0.17f) / 0.6f;
				if (!(num < 0f) && !(num > 1f))
				{
					((Node2D)ring).GlobalPosition = tgt;
					((Node2D)ring).Scale = new Vector2(0.75f, 0.95f) * (1f - 0.45f * num) * k;
					((CanvasItem)ring).Modulate = new Color(0.55f, 0.2f, 0.9f, 0.9f * (1f - num * 0.7f));
					((Node2D)s[0]).GlobalPosition = tgt;
					((Node2D)s[0]).Scale = new Vector2(1f, 1.4f) * k;
					((CanvasItem)s[0]).Modulate = new Color(0.4f, 0.1f, 0.6f, 0.45f * Mathf.Sin(num * (float)Math.PI));
					((Node2D)s[1]).GlobalPosition = tgt;
					((Node2D)s[1]).Scale = Vector2.One * (0.4f + 0.5f * num) * k;
					((CanvasItem)s[1]).Modulate = new Color(0.8f, 0.5f, 1f, 1f - num);
				}
			}), (Variant)(0f), (Variant)(0.8f), 0.800000011920929);
		}

		private static void InterroFx(Node2D root, Tween tw, Sprite2D model, Vector2 tgt, float k)
		{
			Sprite2D aura = Glow((Node)(object)root, (Texture2D)(object)s_glow);
			Sprite2D hit = Glow((Node)(object)root, (Texture2D)(object)s_glow);
			tw.TweenMethod(Callable.From<float>((Action<float>)delegate(float u)
			{
				float num = Mathf.Clamp((u - 0.03f) / 0.15f, 0f, 1f) * Mathf.Clamp((0.75f - u) / 0.2f, 0f, 1f);
				if (GodotObject.IsInstanceValid((GodotObject)(object)model))
				{
					Rect2 rect = model.GetRect();
					((Node2D)aura).GlobalPosition = ((Node2D)model).ToGlobal(rect.Position + new Vector2(rect.Size.X * 0.5f, rect.Size.Y * 0.6f));
				}
				((Node2D)aura).Scale = new Vector2(1.3f, 1.8f) * (0.85f + 0.2f * num) * k;
				((CanvasItem)aura).Modulate = new Color(0.85f, 0.12f, 0.1f, 0.6f * num);
				((CanvasItem)hit).Modulate = Fade(Colors.White, 0f);
				float num2 = (u - 0.17f) / 0.3f;
				if (num2 >= 0f && num2 <= 1f)
				{
					((Node2D)hit).GlobalPosition = tgt;
					((Node2D)hit).Scale = Vector2.One * (0.5f + 1f * num2) * k;
					((CanvasItem)hit).Modulate = new Color(1f, 0.25f, 0.2f, 1f - num2);
				}
			}), (Variant)(0f), (Variant)(0.8f), 0.800000011920929);
		}

		private static void TamagamiFx(Node2D root, Tween tw, Sprite2D model, Vector2 body, Vector2 tgt, Creature target, float k)
		{
			Sprite2D hit = Glow((Node)(object)root, (Texture2D)(object)s_glow);
			Sprite2D aura = Glow((Node)(object)root, (Texture2D)(object)s_glow);
			Sprite2D[] motes = Glows((Node)(object)root, 6);
			bool killed = false;
			tw.TweenMethod(Callable.From<float>((Action<float>)delegate(float u)
			{
				((CanvasItem)hit).Modulate = Fade(Colors.White, 0f);
				((CanvasItem)aura).Modulate = Fade(Colors.White, 0f);
				Sprite2D[] array = motes;
				foreach (Sprite2D val in array)
				{
					((CanvasItem)val).Modulate = Fade(Colors.White, 0f);
				}
				float num = (u - 0.17f) / 0.3f;
				if (num >= 0f && num <= 1f)
				{
					((Node2D)hit).GlobalPosition = tgt;
					((Node2D)hit).Scale = Vector2.One * (0.5f + 1f * num) * k;
					((CanvasItem)hit).Modulate = new Color(1f, 1f, 1f, 1f - num);
				}
				if (u >= 0.4f && !killed)
				{
					killed = target != null && target.IsDead;
				}
				if (killed)
				{
					for (int j = 0; j < 6; j++)
					{
						float num2 = (u - 0.42f - (float)j * 0.05f) / 0.4f;
						if (!(num2 < 0f) && !(num2 > 1f))
						{
							((Node2D)motes[j]).GlobalPosition = tgt.Lerp(body, num2) + new Vector2(0f, -40f * Mathf.Sin(num2 * (float)Math.PI) + ((float)j - 2.5f) * 6f) * k;
							((Node2D)motes[j]).Scale = Vector2.One * 0.16f * k;
							((CanvasItem)motes[j]).Modulate = new Color(0.45f, 1f, 0.5f, Mathf.Sin(num2 * (float)Math.PI));
						}
					}
					float num3 = (u - 0.75f) / 0.3f;
					if (num3 >= 0f && num3 <= 1f)
					{
						((Node2D)aura).GlobalPosition = body;
						((Node2D)aura).Scale = new Vector2(1.1f, 1.5f) * k;
						((CanvasItem)aura).Modulate = new Color(0.45f, 1f, 0.5f, 0.5f * Mathf.Sin(num3 * (float)Math.PI));
					}
				}
			}), (Variant)(0f), (Variant)(1.1f), 1.100000023841858);
		}

		private static void ImpactFx(Node2D root, Tween tw, Vector2 hit, float k, float at)
		{
			Sprite2D[] s = Glows((Node)(object)root, 2);
			bool shook = false;
			tw.TweenMethod(Callable.From<float>((Action<float>)delegate(float u)
			{
				((CanvasItem)s[0]).Modulate = Fade(Colors.White, 0f);
				((CanvasItem)s[1]).Modulate = Fade(Colors.White, 0f);
				float num = (u - at - 0.06f) / 0.35f;
				if (!(num < 0f) && !(num > 1f))
				{
					((Node2D)s[0]).GlobalPosition = hit;
					((Node2D)s[0]).Rotation = -0.3f;
					((Node2D)s[0]).Scale = new Vector2(1.6f, 0.6f) * (0.5f + num) * k;
					((CanvasItem)s[0]).Modulate = new Color(1f, 1f, 1f, 1f - num);
					((Node2D)s[1]).GlobalPosition = hit;
					((Node2D)s[1]).Rotation = 0.4f;
					((Node2D)s[1]).Scale = new Vector2(0.6f, 1.6f) * (0.5f + 0.8f * num) * k;
					((CanvasItem)s[1]).Modulate = new Color(1f, 0.9f, 0.7f, 1f - num);
					if (!shook)
					{
						shook = true;
						Shake(true);
					}
				}
			}), (Variant)(0f), (Variant)(0.8f), 0.800000011920929);
		}

		private static void RuthlessFx(Node2D root, Tween tw, Vector2 from, Vector2 tgt, float k)
		{
			Color col = new Color(0.75f, 0.35f, 1f, 1f);
			Sprite2D orb = Glow((Node)(object)root, (Texture2D)(object)s_glow);
			Sprite2D core = Glow((Node)(object)root, (Texture2D)(object)s_glow);
			Sprite2D burst = Glow((Node)(object)root, (Texture2D)(object)s_glow);
			Sprite2D[] trail = Glows((Node)(object)root, 3);
			Vector2 val = tgt - from;
			float ang = val.Angle();
			tw.TweenMethod(Callable.From<float>((Action<float>)delegate(float u)
			{
				((CanvasItem)orb).Modulate = Fade(col, 0f);
				((CanvasItem)core).Modulate = Fade(Colors.White, 0f);
				((CanvasItem)burst).Modulate = Fade(col, 0f);
				Sprite2D[] array = trail;
				foreach (Sprite2D val2 in array)
				{
					((CanvasItem)val2).Modulate = Fade(col, 0f);
				}
				float num = (u - 0.1f) / 0.16f;
				if (num >= 0f && num <= 1f)
				{
					Vector2 globalPosition = from.Lerp(tgt, num);
					((Node2D)orb).GlobalPosition = globalPosition;
					((Node2D)orb).Rotation = ang;
					((Node2D)orb).Scale = new Vector2(0.9f, 0.35f) * k;
					((CanvasItem)orb).Modulate = Fade(col, 1f);
					((Node2D)core).GlobalPosition = globalPosition;
					((Node2D)core).Rotation = ang;
					((Node2D)core).Scale = new Vector2(0.35f, 0.15f) * k;
					((CanvasItem)core).Modulate = Fade(Colors.White, 1f);
					for (int j = 0; j < 3; j++)
					{
						((Node2D)trail[j]).GlobalPosition = from.Lerp(tgt, Mathf.Max(0f, num - 0.1f * (float)(j + 1)));
						((Node2D)trail[j]).Rotation = ang;
						((Node2D)trail[j]).Scale = new Vector2(0.6f, 0.25f) * (0.9f - 0.2f * (float)j) * k;
						((CanvasItem)trail[j]).Modulate = Fade(col, 0.6f - 0.15f * (float)j);
					}
				}
				float num2 = (u - 0.26f) / 0.35f;
				if (num2 >= 0f && num2 <= 1f)
				{
					((Node2D)burst).GlobalPosition = tgt;
					((Node2D)burst).Scale = Vector2.One * (0.6f + 1.4f * num2) * k;
					((CanvasItem)burst).Modulate = new Color(0.8f, 0.4f, 1f, 1f - num2);
				}
			}), (Variant)(0f), (Variant)(0.7f), 0.699999988079071);
		}

		private static void PrinceFx(Node2D root, Tween tw, Vector2 body, List<Vector2> at, float face, float k)
		{
			Color gold = new Color(1f, 0.82f, 0.3f, 1f);
			Sprite2D ring = Glow((Node)(object)root, (Texture2D)(object)s_ring);
			Sprite2D glow = Glow((Node)(object)root, (Texture2D)(object)s_glow);
			Sprite2D[] flash = Glows((Node)(object)root, Math.Min(at.Count, 6));
			float far = 0f;
			foreach (Vector2 item in at)
			{
				far = Mathf.Max(far, Mathf.Abs(item.X - body.X));
			}
			far += 120f * k;
			bool[] shook = new bool[flash.Length];
			tw.TweenMethod(Callable.From<float>((Action<float>)delegate(float u)
			{
				((CanvasItem)ring).Modulate = Fade(gold, 0f);
				((CanvasItem)glow).Modulate = Fade(gold, 0f);
				float num = (u - 0.12f) / 0.4f;
				if (num >= 0f && num <= 1f)
				{
					((Node2D)ring).GlobalPosition = new Vector2(body.X + face * far * num, body.Y);
					((Node2D)ring).Scale = new Vector2(0.35f, 1f) * (0.6f + 0.8f * num) * k;
					((CanvasItem)ring).Modulate = Fade(gold, 0.95f * (1f - num * 0.5f));
					((Node2D)glow).GlobalPosition = body;
					((Node2D)glow).Scale = new Vector2(1.3f, 1.7f) * k;
					((CanvasItem)glow).Modulate = new Color(1f, 0.85f, 0.35f, 0.5f * (1f - num));
				}
				for (int i = 0; i < flash.Length; i++)
				{
					((CanvasItem)flash[i]).Modulate = Fade(gold, 0f);
					float num2 = Mathf.Abs(at[i].X - body.X) / far;
					float num3 = (u - 0.12f - 0.4f * num2) / 0.3f;
					if (!(num3 < 0f) && !(num3 > 1f))
					{
						((Node2D)flash[i]).GlobalPosition = at[i];
						((Node2D)flash[i]).Scale = Vector2.One * (0.6f + 0.8f * num3) * k;
						((CanvasItem)flash[i]).Modulate = new Color(1f, 0.85f, 0.35f, 1f - num3);
						if (!shook[i])
						{
							shook[i] = true;
							Shake(false);
						}
					}
				}
			}), (Variant)(0f), (Variant)(0.9f), 0.8999999761581421);
		}

		private static void Shake(bool strong)
		{
			NGame instance = NGame.Instance;
			if (instance != null)
			{
				instance.ScreenShake((ShakeStrength)(strong ? 3 : 2), (ShakeDuration)1, 180f);
			}
		}

		private static void Make()
		{
			if (s_glow == null)
			{
				Gradient val = new Gradient();
				val.SetColor(0, new Color(1f, 1f, 1f, 1f));
				val.SetOffset(0, 0f);
				val.SetColor(1, new Color(1f, 1f, 1f, 0f));
				val.SetOffset(1, 1f);
				val.AddPoint(0.35f, new Color(1f, 1f, 1f, 0.6f));
				s_glow = new GradientTexture2D();
				s_glow.Gradient = val;
				s_glow.Fill = (GradientTexture2D.FillEnum)1;
				s_glow.FillFrom = new Vector2(0.5f, 0.5f);
				s_glow.FillTo = new Vector2(1f, 0.5f);
				s_glow.Width = 128;
				s_glow.Height = 128;
				Gradient val2 = new Gradient();
				val2.SetColor(0, new Color(1f, 1f, 1f, 0f));
				val2.SetOffset(0, 0f);
				val2.SetColor(1, new Color(1f, 1f, 1f, 0f));
				val2.SetOffset(1, 1f);
				val2.AddPoint(0.7f, new Color(1f, 1f, 1f, 0.15f));
				val2.AddPoint(0.85f, new Color(1f, 1f, 1f, 0.95f));
				s_ring = new GradientTexture2D();
				s_ring.Gradient = val2;
				s_ring.Fill = (GradientTexture2D.FillEnum)1;
				s_ring.FillFrom = new Vector2(0.5f, 0.5f);
				s_ring.FillTo = new Vector2(1f, 0.5f);
				s_ring.Width = 256;
				s_ring.Height = 256;
				s_add = new CanvasItemMaterial();
				s_add.BlendMode = (CanvasItemMaterial.BlendModeEnum)1;
			}
		}

		private static Color Fade(Color c, float a)
		{
			return new Color(c.R, c.G, c.B, a);
		}

		private static Sprite2D[] Glows(Node parent, int n)
		{
			Sprite2D[] array = (Sprite2D[])(object)new Sprite2D[n];
			for (int i = 0; i < n; i++)
			{
				array[i] = Glow(parent, (Texture2D)(object)s_glow);
			}
			return array;
		}

		private static Sprite2D Glow(Node parent, Texture2D tex)
		{
			Sprite2D val = new Sprite2D();
			val.Texture = tex;
			((CanvasItem)val).Material = (Material)(object)s_add;
			((CanvasItem)val).Modulate = new Color(1f, 1f, 1f, 0f);
			parent.AddChild((Node)(object)val, false, (Node.InternalMode)0);
			return val;
		}

		static VegetaPoseAttacks()
		{
			GalickPalm = new Vector2(0.879f, 0.293f);
			GuardPrefix = new Dictionary<string, string>(StringComparer.Ordinal)
			{
				{ "vegeta_combat_model", "" },
				{ "vegeta_combat_model_majin", "majin_" },
				{ "vegeta_combat_model_super_saiyan_1", "ssj1_" },
				{ "vegeta_combat_model_super_vegeta", "sv_" },
				{ "vegeta_combat_model_super_saiyan_2", "ssj2_" },
				{ "vegeta_combat_model_super_saiyan_3", "ssj3_" },
				{ "vegeta_combat_model_super_saiyan_god", "god_" },
				{ "vegeta_combat_model_super_saiyan_blue", "blue_" },
				{ "vegeta_combat_model_super_saiyan_blue_evolved", "evolved_" },
				{ "vegeta_combat_model_super_saiyan_4", "ssj4_" },
				{ "vegeta_combat_model_ultra_ego", "ue_" },
				{ "vegeta_combat_model_ultra_ego_destroyer", "ued_" },
				{ "vegeta_combat_model_great_ape", "ape_" }
			};
		}
	}
}
