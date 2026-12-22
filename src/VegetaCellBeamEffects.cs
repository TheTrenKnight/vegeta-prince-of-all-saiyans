using System;
using System.Collections.Generic;
using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using VegetaMod.VegetaCode.Characters;
using VegetaMod.VegetaCode.Cards;
using VegetaMod.VegetaCode.Presentation;

namespace VegetaMod.VegetaCode.Monsters.Cell
{
	public static class VegetaCellBeamEffects
	{
		private const string Dir = "res://Vegeta/Images/Cell/";

		private const string BigBeam = "res://Vegeta/Images/Cell/solar_kamehameha_beam.png";

		private static readonly Vector2 BallAt;

		private static readonly Color Ki;

		private static readonly Dictionary<string, Texture2D> s_art;

		private static Texture2D Art(string path)
		{
			Texture2D value;
			if (s_art.TryGetValue(path, out value) && value != null && GodotObject.IsInstanceValid((GodotObject)(object)value))
			{
				return value;
			}
			value = (ResourceLoader.Exists(path, "") ? ResourceLoader.Load<Texture2D>(path, (string)null, (ResourceLoader.CacheMode)1) : null);
			if (value != null)
			{
				s_art[path] = value;
			}
			return value;
		}

		private static Node Layer()
		{
			NCombatRoom instance = NCombatRoom.Instance;
			if (instance != null)
			{
				return (Node)(object)instance.CombatVfxContainer;
			}
			return null;
		}

		private static Vector2 OnPose(Sprite2D s, Vector2 p)
		{
			Vector2 val = new Vector2(s.FlipH ? (-p.X) : p.X, p.Y) + s.Offset;
			return ((Node2D)s).ToGlobal(val);
		}

		public static void Pose(Sprite2D s, Texture2D pose, float secs)
		{
			if (s == null || pose == null)
			{
				return;
			}
			Texture2D before = s.Texture;
			if (before == Art("res://Vegeta/Images/Cell/cell_kame_charge.png") || before == Art("res://Vegeta/Images/Cell/cell_kame_fire.png"))
			{
				before = (Texture2D)(GodotObject)((GodotObject)s).GetMeta((StringName)("vegeta_cell_stand"), (Variant)((GodotObject)(object)before));
			}
			else
			{
				((GodotObject)s).SetMeta((StringName)("vegeta_cell_stand"), (Variant)((GodotObject)(object)before));
			}
			s.Texture = pose;
			SceneTree tree = ((Node)s).GetTree();
			if (tree == null)
			{
				return;
			}
			tree.CreateTimer((double)secs, false, false, false).Timeout += delegate
			{
				if (GodotObject.IsInstanceValid((GodotObject)(object)s) && s.Texture == pose && before != null)
				{
					s.Texture = before;
				}
			};
		}

		private static Sprite2D Glow(Node layer, Vector2 at, Color col, float radius, int z, bool additive)
		{
			Sprite2D val = new Sprite2D();
			val.Texture = (Texture2D)(object)VegetaFxKit.KiGlow();
			val.Centered = true;
			if (additive)
			{
				((CanvasItem)val).Material = (Material)(object)VegetaFxKit.Additive();
			}
			((CanvasItem)val).Modulate = new Color(col.R, col.G, col.B, 0f);
			float num = radius * 2f / (float)Math.Max(1, val.Texture.GetWidth());
			((Node2D)val).Scale = new Vector2(num, num);
			((CanvasItem)val).ZIndex = z;
			GodotTreeExtensions.AddChildSafely(layer, (Node)(object)val);
			((Node2D)val).GlobalPosition = at;
			return val;
		}

		public unsafe static void PlayCharge(Creature creature, int level)
		{
			try
			{
				Node val = Layer();
				Sprite2D val2 = VegetaCellStage.ModelSprite(creature);
				Texture2D val3 = Art("res://Vegeta/Images/Cell/cell_kame_charge.png");
				if (val != null && val2 != null && val3 != null)
				{
					Pose(val2, val3, 1.7f);
					float num = ((level >= 2) ? 1.35f : 1f);
					Sprite2D val4 = Glow(val, OnPose(val2, BallAt), Ki, 30f, 30, true);
					Tween val5 = ((Node)val4).CreateTween();
					val5.SetParallel(true);
					val5.TweenProperty((GodotObject)(object)val4, (NodePath)("modulate:a"), (Variant)(1f), 0.3);
					val5.TweenProperty((GodotObject)(object)val4, (NodePath)("scale"), (Variant)(((Node2D)val4).Scale * 2.6f * num), 1.1).SetTrans((Tween.TransitionType)1).SetEase((Tween.EaseType)1);
					val5.Chain().TweenProperty((GodotObject)(object)val4, (NodePath)("scale"), (Variant)(((Node2D)val4).Scale * 2.2f * num), 0.2);
					val5.Chain().TweenProperty((GodotObject)(object)val4, (NodePath)("scale"), (Variant)(((Node2D)val4).Scale * 2.8f * num), 0.2);
					val5.Chain().TweenProperty((GodotObject)(object)val4, (NodePath)("modulate:a"), (Variant)(0f), 0.2);
					val5.Chain().TweenCallback(Callable.From(new Action(val4.QueueFreeSafely)));
				}
			}
			catch (Exception ex)
			{
				GD.PrintErr("[Vegeta][Cell] Solar Kamehameha charge failed: " + ex.Message);
			}
		}

		public static void Release(Creature boss, Color color, float size)
		{
			List<Creature> s_pending = VegetaCellSolarKamehamehaBeam.s_pending;
			VegetaCellSolarKamehamehaBeam.s_pending = new List<Creature>();
			VegetaCellSolarKamehamehaBeam.s_dueUsec = Time.GetTicksUsec() + 1099999;
			try
			{
				Fire(boss, s_pending);
			}
			catch (Exception ex)
			{
				GD.PrintErr("[Vegeta][Cell] Solar Kamehameha release failed: " + ex.Message);
			}
		}

		private unsafe static void Fire(Creature boss, List<Creature> targets)
		{
			Node layer = Layer();
			NCombatRoom instance = NCombatRoom.Instance;
			Sprite2D s = VegetaCellStage.ModelSprite(boss);
			Texture2D val = Art("res://Vegeta/Images/Cell/cell_kame_charge.png");
			Texture2D fire = Art("res://Vegeta/Images/Cell/cell_kame_fire.png");
			Texture2D beamArt = Art("res://Vegeta/Images/Cell/solar_kamehameha_beam.png");
			if (layer == null || instance == null || s == null || val == null || fire == null || beamArt == null)
			{
				return;
			}
			NCreature creatureNode = instance.GetCreatureNode(boss);
			SceneTree tree = ((Node)s).GetTree();
			if (creatureNode == null || tree == null)
			{
				return;
			}
			Pose(s, val, 0.37f);
			Sprite2D val2 = Glow(layer, OnPose(s, BallAt), Ki, 40f, 30, true);
			Tween val3 = ((Node)val2).CreateTween();
			val3.TweenProperty((GodotObject)(object)val2, (NodePath)("modulate:a"), (Variant)(1f), 0.21000000476837144);
			val3.TweenProperty((GodotObject)(object)val2, (NodePath)("modulate:a"), (Variant)(0f), 0.15);
			val3.TweenCallback(Callable.From(new Action(val2.QueueFreeSafely)));
			List<Vector2> hits = new List<Vector2>();
			foreach (Creature target in targets)
			{
				NCreature creatureNode2 = instance.GetCreatureNode(target);
				if (creatureNode2 != null)
				{
					hits.Add(creatureNode2.VfxSpawnPosition);
				}
			}
			float ground = ((Control)creatureNode).GlobalPosition.Y - 8f;
			tree.CreateTimer(0.3499999940395355, false, false, false).Timeout += delegate
			{
				try
				{
					Beam(layer, s, fire, beamArt, ground, hits);
				}
				catch (Exception ex)
				{
					GD.PrintErr("[Vegeta][Cell] Solar Kamehameha beam failed: " + ex.Message);
				}
			};
		}

		private static void Beam(Node layer, Sprite2D s, Texture2D fire, Texture2D beamArt, float ground, List<Vector2> hits)
		{
			VegetaStripBeams.SolarBeam(layer, s, fire, beamArt, ground, hits);
		}

		static VegetaCellBeamEffects()
		{
			BallAt = new Vector2(-62f, -181f);
			Ki = new Color(0.45f, 0.95f, 1.2f, 1f);
			s_art = new Dictionary<string, Texture2D>();
		}
	}
}
