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

		internal const float Lead = 3f;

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
				before = VegetaCellSemiMoves.Standing(s);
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

		internal static void ChargeBall(Node layer, Sprite2D s, Texture2D pose, float r0, float r1, float grow, float secs)
		{
			VegetaKiBall.Alone(layer, VegetaKiBall.Blue, secs, 30,
				delegate (float t) { return GodotObject.IsInstanceValid(s) && s.IsInsideTree() ? OnPose(s, BallAt) : Vector2.Zero; },
				delegate (float t) { return GodotObject.IsInstanceValid(s) && s.IsInsideTree() && s.Texture == pose ? Mathf.Lerp(r0, r1, VegetaKiBall.Rise(t, 0f, grow)) * Math.Abs(s.GlobalScale.Y) : 0f; });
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
					float num = ((level >= 2) ? 1.15f : 1f);
					ChargeBall(val, val2, val3, 40f, 108f * num, 1.1f, 1.7f);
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
			VegetaCellSolarKamehamehaBeam.s_dueUsec = Time.GetTicksUsec() + (ulong)((Lead + 0.75f) * 1000000f);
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
			Pose(s, val, Lead + 0.02f);
			ChargeBall(layer, s, val, 30f, 150f, Lead - 0.1f, Lead + 0.02f);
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
			tree.CreateTimer(Lead, false, false, false).Timeout += delegate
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
			BallAt = new Vector2(-44f, -169f);
			s_art = new Dictionary<string, Texture2D>();
		}
	}
}
