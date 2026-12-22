using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using VegetaMod.VegetaCode.Cards;
using VegetaMod.VegetaCode.Presentation;

namespace VegetaMod.VegetaCode.Characters
{
	public static class VegetaFxKit
	{
		public enum Paint
		{
			Glow,
			Ring,
			Crescent
		}

		private static ImageTexture _glow128;

		private static ImageTexture _ring128;

		private static ImageTexture _shard48;

		private static ImageTexture _crescent128;

		private static ImageTexture _dot32;

		private static readonly HashSet<string> Guards = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "VEGETAMOD-VEGETA_DEFEND", "VEGETAMOD-VEGETA_ELITE_TRAINING", "VEGETAMOD-VEGETA_SAIYAN_PRIDE", "VEGETAMOD-VEGETA_BIDING_RAGE", "VEGETAMOD-VEGETA_DEFENSIVE_FIGHTING", "VEGETAMOD-VEGETA_SAIYAN_SPIRIT", "VEGETAMOD-VEGETA_UNSHAKEABLE_WILLPOWER", "VEGETAMOD-VEGETA_POWER_BALL" };

		private static readonly HashSet<string> Charges = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "VEGETAMOD-VEGETA_CHARGE_KI", "VEGETAMOD-VEGETA_BORN_A_PRINCE", "VEGETAMOD-VEGETA_END_TRANSFORMATION" };

		private static readonly Dictionary<string, int> MultiHits = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
		{
			{ "VEGETAMOD-VEGETA_DIRTY_FIREWORKS", 4 },
			{ "VEGETAMOD-VEGETA_POWERFUL_OVERHAND_STRIKE", 3 },
			{ "VEGETAMOD-VEGETA_FULL_POWER_FINAL_EXPLOSION", 3 }
		};

		private static ImageTexture PaintRound(int size, Paint kind, Color inner, Color outer, float a, float b, float c)
		{
			return VegetaFxCraft.PaintRound(size, (int)kind, inner, outer, a, b, c);
		}

		public static Color Shade(Paint kind, float d, float dx, float dy, Color inner, Color outer, float a, float b, float c)
		{
			switch (kind)
			{
			case Paint.Glow:
			{
				Color result2 = inner.Lerp(outer, Mathf.Pow(d, 0.85f));
				float num3 = d / 0.17f;
				result2.A = Mathf.Min(1f, Mathf.Pow(1f - d, b) + a * Mathf.Exp(-num3 * num3));
				return result2;
			}
			case Paint.Ring:
			{
				Color result = inner.Lerp(outer, Mathf.Clamp((d - 0.5f) / 0.5f, 0f, 1f));
				result.A = Mathf.Exp(-Mathf.Pow((d - 0.78f) / a, 2f));
				return result;
			}
			default:
			{
				float num = Mathf.Exp(-Mathf.Pow((d - a) / b, 2f));
				float num2 = Mathf.Pow(Mathf.Clamp(1f - Mathf.Abs(Mathf.Atan2(dy, dx)) / c, 0f, 1f), 0.55f);
				return new Color(1f, 1f, 1f, num * num2);
			}
			}
		}

		public static ImageTexture GlowTexture(int size, Color inner, Color outer)
		{
			return VegetaTurnEndFix.GlowTexture(size, inner, outer);
		}

		public static ImageTexture SoftGlowTexture(int size, Color inner, Color outer, float coreBoost, float falloff)
		{
			return VegetaTurnEndFix.SoftGlowTexture(size, inner, outer, coreBoost, falloff);
		}

		public static ImageTexture RingTexture(int size, float width, Color inner, Color outer)
		{
			return VegetaTurnEndFix.RingTexture(size, width, inner, outer);
		}

		public static ImageTexture CrescentTexture(int size, float radius, float width, float halfArc)
		{
			return PaintRound(size, Paint.Crescent, Colors.White, Colors.White, radius, width, halfArc);
		}

		public static ImageTexture ShardTexture(int width, int height, Color inner, Color outer)
		{
			return VegetaFxCraft.ShardTexture(width, height, inner, outer);
		}

		public static ImageTexture KiGlow()
		{
			if (_glow128 == null)
			{
				_glow128 = GlowTexture(128, Colors.White, Colors.White);
			}
			return _glow128;
		}

		public static ImageTexture KiRing()
		{
			if (_ring128 == null)
			{
				_ring128 = RingTexture(128, 0.052f, Colors.White, Colors.White);
			}
			return _ring128;
		}

		public static ImageTexture KiShard()
		{
			if (_shard48 == null)
			{
				_shard48 = ShardTexture(48, 12, Colors.White, Colors.White);
			}
			return _shard48;
		}

		public static ImageTexture KiCrescent()
		{
			if (_crescent128 == null)
			{
				_crescent128 = CrescentTexture(128, 0.84f, 0.045f, 0.75f);
			}
			return _crescent128;
		}

		public static ImageTexture Dot()
		{
			if (_dot32 == null)
			{
				_dot32 = GlowTexture(32, Colors.White, Colors.White);
			}
			return _dot32;
		}

		private static Sprite2D GradientSprite(int width, int height, bool radial, Gradient gradient, bool additive)
		{
			GradientTexture2D val = new GradientTexture2D();
			val.Width = width;
			val.Height = height;
			val.Gradient = gradient;
			if (radial)
			{
				val.Fill = (GradientTexture2D.FillEnum)1;
				val.FillFrom = new Vector2(0.5f, 0.5f);
				val.FillTo = new Vector2(0.5f, 0f);
			}
			else
			{
				val.Fill = (GradientTexture2D.FillEnum)0;
				val.FillFrom = new Vector2(0f, 0.5f);
				val.FillTo = new Vector2(1f, 0.5f);
			}
			Sprite2D val2 = new Sprite2D();
			val2.Texture = (Texture2D)(object)val;
			val2.Centered = true;
			if (additive)
			{
				((CanvasItem)val2).Material = (Material)(object)Additive();
			}
			return val2;
		}

		private static Gradient TwoStops(Color from, Color to)
		{
			Gradient val = new Gradient();
			val.SetColor(0, from);
			val.SetColor(1, to);
			return val;
		}

		public static Sprite2D BlueGlowSprite(float innerAlpha, float outerAlpha)
		{
			return GradientSprite(128, 128, true, TwoStops(new Color(0.75f, 0.98f, 1f, innerAlpha), new Color(0.2f, 0.5f, 1f, outerAlpha)), true);
		}

		public static Sprite2D WhiteGlowSprite(float outerAlpha)
		{
			return GradientSprite(128, 128, true, TwoStops(new Color(1f, 1f, 0.96f, 1f), new Color(1f, 0.95f, 0.7f, outerAlpha)), true);
		}

		public static Sprite2D RingSprite(Color color)
		{
			Color val = default(Color);
			val = new Color(color.R, color.G, color.B, 0f);
			Gradient val2 = TwoStops(val, val);
			val2.AddPoint(0.74f, val);
			val2.AddPoint(0.9f, color);
			return GradientSprite(128, 128, true, val2, true);
		}

		public static GradientTexture2D StreakTexture()
		{
			Color val = default(Color);
			val = new Color(1f, 1f, 1f, 0f);
			Gradient val2 = TwoStops(val, val);
			val2.AddPoint(0.5f, new Color(1f, 1f, 1f, 0.95f));
			GradientTexture2D val3 = new GradientTexture2D();
			val3.Width = 128;
			val3.Height = 12;
			val3.Fill = (GradientTexture2D.FillEnum)0;
			val3.FillFrom = new Vector2(0f, 0.5f);
			val3.FillTo = new Vector2(1f, 0.5f);
			val3.Gradient = val2;
			return val3;
		}

		public static CanvasItemMaterial Additive()
		{
			CanvasItemMaterial val = new CanvasItemMaterial();
			val.BlendMode = (CanvasItemMaterial.BlendModeEnum)1;
			return val;
		}

		public static void FreeLater(Node node)
		{
			if (GodotObject.IsInstanceValid((GodotObject)(object)node))
			{
				node.QueueFree();
			}
		}

		public static NCreature NodeOf(Creature c)
		{
			NCombatRoom instance = NCombatRoom.Instance;
			if (instance == null || c == null)
			{
				return null;
			}
			return instance.GetCreatureNode(c);
		}

		public static Sprite2D ModelOf(NCreature node)
		{
			Node2D val = (Node2D)(object)((node != null) ? node.Visuals : null);
			if (val == null)
			{
				return null;
			}
			return ((Node)val).GetNodeOrNull<Sprite2D>((NodePath)("StaticModel"));
		}

		public static bool Alive(Creature c)
		{
			if (c != null)
			{
				return c.CurrentHp > 0;
			}
			return false;
		}

		public static List<Creature> LivingEnemies(ICombatState combat)
		{
			List<Creature> list = new List<Creature>();
			foreach (Creature hittableEnemy in combat.HittableEnemies)
			{
				if (Alive(hittableEnemy))
				{
					list.Add(hittableEnemy);
				}
			}
			return list;
		}

		public static bool IsHittable(ICombatState combat, Creature c)
		{
			foreach (Creature hittableEnemy in combat.HittableEnemies)
			{
				if (hittableEnemy == c)
				{
					return true;
				}
			}
			return false;
		}

		public static ICombatState CombatOf(Player player)
		{
			Creature val = ((player != null) ? player.Creature : null);
			if (val == null)
			{
				return null;
			}
			return val.CombatState;
		}

		public static bool ChestOf(Creature c, out Vector2 world)
		{
			world = Vector2.Zero;
			NCreature val = NodeOf(c);
			Node2D val2 = (Node2D)(object)((val != null) ? val.Visuals : null);
			if (val2 == null)
			{
				return false;
			}
			Sprite2D nodeOrNull = ((Node)val2).GetNodeOrNull<Sprite2D>((NodePath)("StaticModel"));
			if (nodeOrNull != null && nodeOrNull.Texture != null)
			{
				Rect2 rect = nodeOrNull.GetRect();
				world = ((Node2D)nodeOrNull).ToGlobal(rect.GetCenter()) + new Vector2(0f, -8f);
				return true;
			}
			world = ((nodeOrNull != null) ? ((Node2D)nodeOrNull).GlobalPosition : val2.GlobalPosition) + new Vector2(0f, -36f);
			return true;
		}

		public static Vector2 KiBlastLanding(Creature target, Vector2 from, float dir)
		{
			Sprite2D val = ModelOf(NodeOf(target));
			if (val != null && val.Texture != null)
			{
				Rect2 rect = val.GetRect();
				float num = Math.Min(rect.Size.Y * 0.18f * Math.Abs(((Node2D)val).GlobalScale.Y), 90f);
				return ((Node2D)val).ToGlobal(rect.GetCenter()) - new Vector2(0f, num);
			}
			Vector2 world;
			if (ChestOf(target, out world))
			{
				return world;
			}
			return from + new Vector2(560f * dir, 0f);
		}

		public static Creature MainTarget(Player player, CardPlay cardPlay)
		{
			return VegetaFxCraft.MainTarget(player, cardPlay);
		}

		public static List<Creature> BeamVictims(Player player, CardPlay cardPlay)
		{
			ICombatState val = CombatOf(player);
			if (val == null)
			{
				return new List<Creature>();
			}
			if ((int)cardPlay.Card.TargetType != 3 && Alive(cardPlay.Target) && IsHittable(val, cardPlay.Target))
			{
				List<Creature> list = new List<Creature>();
				list.Add(cardPlay.Target);
				return list;
			}
			return LivingEnemies(val);
		}

		public static bool FarthestEnemyX(Player player, Sprite2D model, out float x)
		{
			return VegetaFxCraft.FarthestEnemyX(player, model, out x);
		}

		public static AudioStream Sound(string path)
		{
			return VegetaFxCraft.Sound(path);
		}

		public static void Play(Node visualsRoot, string playerName, string path, float volumeDb, bool varyPitch)
		{
			VegetaVoiceLines.Play(visualsRoot, playerName, path, volumeDb, varyPitch);
		}

		public static bool IsGuardCard(CardModel card, string id)
		{
			if (!card.Tags.Contains((CardTag)2))
			{
				if (!string.IsNullOrWhiteSpace(id))
				{
					return Guards.Contains(id);
				}
				return false;
			}
			return true;
		}

		public static bool IsChargeCard(CardModel card, string id)
		{
			if (!string.IsNullOrWhiteSpace(id))
			{
				return Charges.Contains(id);
			}
			return false;
		}

		public static int PunchCount(string id)
		{
			int value;
			if (string.IsNullOrWhiteSpace(id) || !MultiHits.TryGetValue(id, out value))
			{
				return 1;
			}
			return value;
		}

		public static bool IsVegeta(Creature c)
		{
			Player val = ((c != null) ? c.Player : null);
			CharacterModel val2 = ((val != null) ? val.Character : null);
			string text = ((val2 != null) ? ((AbstractModel)val2).Id.Entry : null);
			if (!string.IsNullOrWhiteSpace(text))
			{
				return text.IndexOf("VEGETAMOD-", StringComparison.OrdinalIgnoreCase) >= 0;
			}
			return false;
		}
	}
}
