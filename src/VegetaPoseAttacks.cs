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
			NCreature foeNode = (foes.Count > 0) ? instance.GetCreatureNode(foes[0]) : null;
			float floor = ((foeNode != null) ? foeNode : val).GlobalPosition.Y;
			Node2D root = new Node2D();
			((CanvasItem)root).ZIndex = 30;
			val3.AddChild((Node)(object)root, false, (Node.InternalMode)0);
			Tween val4 = ((Node)root).CreateTween();
			switch (id)
			{
			case "VEGETAMOD-VEGETA_COMBO_EXTENDER":
				Strike(cardPlay, me, val2, text);
				VegetaKiHits.Combo((Node)(object)val3, val2, val, foeNode, list[0], floor);
				break;
			case "VEGETAMOD-VEGETA_DISRUPTING_STRIKE":
				Strike(cardPlay, me, val2, text);
				VegetaKiHits.Disrupt((Node)(object)val3, val2, val, list[0]);
				break;
			case "VEGETAMOD-VEGETA_INTERROGATION":
				Strike(cardPlay, me, val2, text);
				Uppercut(me, val2, text2 + "_uppercut_pose.png");
				VegetaKiHits.Interrogation((Node)(object)val3, val2, val, foeNode, list[0], floor);
				break;
			case "VEGETAMOD-VEGETA_TAMAGAMI_NUMBER_TWO":
				Strike(cardPlay, me, val2, text);
				VegetaKiHits.Tamagami((Node)(object)val3, val2, val, list[0], (foes.Count > 0) ? foes[0] : null);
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
				s_own = cardPlay;
				VegetaKiHits.Vicious((Node)(object)val3, val2, val, foeNode, list[0], floor);
				break;
			}
			case "VEGETAMOD-VEGETA_RUTHLESS_ELIMINATION":
			{
				VegetaVoiceLines.Note(player, cardPlay);
				if (val.Visuals != null) { VegetaFxKit.Play((Node)(object)val.Visuals, "AttackSfx", VegetaCombatPresentation.ResolveAttackSfx(id), -4f, false); }
				string text4 = VegetaFormVisuals.ResolveGalickGunPosePath(me);
				if (!string.IsNullOrEmpty(text4) && ResourceLoader.Exists(text4, ""))
				{
					VegetaHakaiVfx.SwapPose(me, val2, text4, 0.66f);
				}
				RuthlessFx(root, val4, VegetaChargeOrb.InFront(val2, text4, VegetaFxKi.BeamOrigin(val2, me), 12f * k), list[0], k);
				break;
			}
			case "VEGETAMOD-VEGETA_PRINCE_OF_ALL_SAIYANS":
			{
				string text3 = text2 + "_charge_pose.png";
				if (ResourceLoader.Exists(text3, ""))
				{
					VegetaHakaiVfx.SwapPose(me, val2, text3, 0.7f);
				}
				VegetaVoiceLines.Note(player, cardPlay);
				if (val.Visuals != null) { VegetaFxKit.Play((Node)(object)val.Visuals, "AttackSfx", VegetaCombatPresentation.ResolveAttackSfx(id), -4f, false); }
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

		private static CardPlay s_own;

		public static bool OwnBlow(CardPlay play)
		{
			return play != null && play == s_own;
		}

		// the attack pose stays up as long as he is at the enemy
		private static void Strike(CardPlay play, Creature me, Sprite2D model, string pose)
		{
			s_own = play;
			if (ResourceLoader.Exists(pose, ""))
			{
				VegetaHakaiVfx.SwapPose(me, model, pose, 0.55f);
			}
		}

		// Interrogation's second blow: crouch, coil and the uppercut at .50 s (the lead-in frames play by themselves, VegetaFrames.VegetaUppercut)
		private static void Uppercut(Creature me, Sprite2D model, string pose)
		{
			SceneTree tree = ((Node)model).GetTree();
			if (tree == null || !ResourceLoader.Exists(pose, ""))
			{
				return;
			}
			tree.CreateTimer(0.32, true, false, false).Timeout += delegate
			{
				if (GodotObject.IsInstanceValid((GodotObject)(object)model) && !me.IsDead)
				{
					VegetaHakaiVfx.SwapPose(me, model, pose, 0.5f);
				}
			};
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
						Melee(player, cardPlay, "VEGETAMOD-VEGETA_VICIOUS_STRIKE", me, model, visuals, VegetaFormVisuals.ResolveAttackPosePath(me), 0.5f);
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
				VegetaRunUp.Go(id, me, cardPlay, 0.17f);
				VegetaFrames.AfterTwoFrames(tree, delegate
				{
					tree.CreateTimer(0.145f, true, false, false).Timeout += delegate
					{
						try
						{
							if (GodotObject.IsInstanceValid((GodotObject)(object)model) && !me.IsDead)
							{
								MeleeMotion(player, cardPlay, id, me, model, visuals, false);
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

		public static void MeleeMotion(Player player, CardPlay cardPlay, string id, Creature me, Sprite2D model, Node visuals, bool fly = true)
		{
			ValueTuple<Vector2, Vector2> restTransform = VegetaFormVisuals.GetRestTransform(me);
			if (fly) { VegetaRunUp.Go(id, me, cardPlay); }
			VegetaFormRetrieval.Windup(model, 1, restTransform.Item1, restTransform.Item2, 1f, cardPlay);
			if (visuals != null && GodotObject.IsInstanceValid((GodotObject)(object)visuals))
			{
				VegetaFxKit.Play(visuals, "AttackSfx", VegetaCombatPresentation.ResolveAttackSfx(id), -4f, true);
			}
			VegetaHakaiVfx.ScheduleMelee(model, visuals, player, cardPlay, 1);
		}

		private static void RuthlessFx(Node2D root, Tween tw, Vector2 from, Vector2 tgt, float k)
		{
			Sprite2D tail = VegetaKiMoves.Tail(root, VegetaKiMoves.Purple), orb = VegetaKiMoves.Ball(root, VegetaKiMoves.Purple), burst = VegetaKiMoves.Ball(root, VegetaKiMoves.Purple);
			VegetaKiMoves.Sparks sparks = new VegetaKiMoves.Sparks(root, VegetaKiMoves.Purple, 16, 135f * k, 290f * k, 240f * k, 0.34f, 5);
			float unit = 12f * k;
			tw.TweenMethod(Callable.From<float>((Action<float>)delegate(float u)
			{
				VegetaKiMoves.Hide(orb);
				VegetaKiMoves.Hide(tail);
				float e = (u - 0.1f) / 0.16f;
				if (e < 0f)
				{
					VegetaKiMoves.SetBall(orb, from, unit * u / 0.1f, u);
				}
				else if (e <= 1f)
				{
					Vector2 p = from.Lerp(tgt, e);
					VegetaKiMoves.SetTail(tail, from, p, unit, u, 11f);
					VegetaKiMoves.SetBall(orb, p, unit, u);
				}
				VegetaKiMoves.SetBurst(burst, tgt, 32f * k, u - 0.26f, 0.4f, u);
				sparks.Set(tgt, u - 0.26f);
			}), (Variant)(0f), (Variant)(0.7f), 0.7);
		}

		private static void PrinceFx(Node2D root, Tween tw, Vector2 body, List<Vector2> at, float face, float k)
		{
			Sprite2D glow = Glow((Node)(object)root, (Texture2D)(object)s_glow);
			int n = Math.Min(at.Count, 6);
			Sprite2D[] flash = new Sprite2D[n];
			VegetaKiMoves.Sparks[] sparks = new VegetaKiMoves.Sparks[n];
			for (int i = 0; i < n; i++)
			{
				flash[i] = VegetaKiMoves.Ball(root, VegetaKiMoves.Gold);
				sparks[i] = new VegetaKiMoves.Sparks(root, VegetaKiMoves.Gold, 14, 115f * k, 240f * k, 240f * k, 0.3f, 8 + i);
			}
			Sprite2D ring = VegetaKiMoves.Ring(root, VegetaKiMoves.Gold);
			float far = 0f;
			foreach (Vector2 item in at)
			{
				far = Mathf.Max(far, Mathf.Abs(item.X - body.X));
			}
			far += 120f * k;
			bool[] shook = new bool[n];
			tw.TweenMethod(Callable.From<float>((Action<float>)delegate(float u)
			{
				float e = (u - 0.12f) / 0.4f;
				float size = (0.6f + 0.8f * e) * k * 128f;
				VegetaKiMoves.SetRing(ring, new Vector2(body.X + face * far * e, body.Y), new Vector2(0.35f, 1f) * Mathf.Max(size, 0f), u, (e >= 0f && e <= 1f) ? (0.98f * (1f - 0.4f * e * e)) : 0f, 1.35f);
				float light = VegetaKiMoves.Win(u, 0.04f, 0.14f) * (1f - VegetaKiMoves.Win(u, 0.3f, 0.55f));
				((Node2D)glow).GlobalPosition = body;
				((Node2D)glow).Scale = Vector2.One * 2.4f * k;
				((CanvasItem)glow).Modulate = new Color(1f, 0.72f, 0.1f, 0.3f * light);
				for (int i = 0; i < n; i++)
				{
					float hit = u - 0.12f - 0.4f * Mathf.Abs(at[i].X - body.X) / far;
					VegetaKiMoves.SetBurst(flash[i], at[i], 28f * k, hit, 0.36f, u);
					sparks[i].Set(at[i], hit);
					if (hit >= 0f && !shook[i])
					{
						shook[i] = true;
						Shake(false);
					}
				}
			}), (Variant)(0f), (Variant)(0.9f), 0.9);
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
