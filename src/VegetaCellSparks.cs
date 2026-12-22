using System;
using System.Collections.Generic;
using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using VegetaMod.VegetaCode.Characters;
using VegetaMod.VegetaCode.Cards;

namespace VegetaMod.VegetaCode.Monsters.Cell
{
	public static class VegetaCellSparks
	{
		private const Tween.TransitionType Sine = (Tween.TransitionType)1L;

		private const Tween.TransitionType Quad = (Tween.TransitionType)4L;

		private const Tween.TransitionType Expo = (Tween.TransitionType)5L;

		private const Tween.EaseType EaseIn = (Tween.EaseType)0L;

		private const Tween.EaseType EaseOut = (Tween.EaseType)1L;

		public static void Run(Action action)
		{
			try
			{
				action();
			}
			catch (Exception ex)
			{
				GD.PrintErr("[Vegeta][Cell] vfx failed: " + ex);
			}
		}

		public static bool TryAnchor(Creature creature, out Node container, out Vector2 world)
		{
			container = null;
			world = Vector2.Zero;
			NCombatRoom instance = NCombatRoom.Instance;
			Node val = null;
			NCreature val2 = null;
			if (instance != null)
			{
				val = (Node)(object)instance.CombatVfxContainer;
				val2 = instance.GetCreatureNode(creature);
			}
			bool flag = val != null && val2 != null;
			if (flag)
			{
				container = val;
				world = val2.VfxSpawnPosition;
			}
			return flag;
		}

		public static Node2D NewHolder(Node container, Vector2 world, string name, int z)
		{
			Node2D val = new Node2D();
			((Node)val).Name = (StringName)(name);
			((CanvasItem)val).ZIndex = z;
			GodotTreeExtensions.AddChildSafely(container, (Node)(object)val);
			val.GlobalPosition = world;
			val.GlobalScale = Vector2.One;
			return val;
		}

		public static void FreeAfter(Node2D holder, float seconds)
		{
			SceneTree tree = ((Node)holder).GetTree();
			if (tree != null)
			{
				SceneTreeTimer val = tree.CreateTimer((double)seconds, true, false, false);
				val.Timeout += Dropper((Node)(object)holder);
			}
		}

		public static Color Lighten(Color c, float t)
		{
			Color result = c.Lerp(new Color(1f, 1f, 1f, 1f), t);
			result.A = 1f;
			return result;
		}

		private static Node2D Stage(Creature creature, string name, int z)
		{
			Node container;
			Vector2 world;
			if (!TryAnchor(creature, out container, out world))
			{
				return null;
			}
			return NewHolder(container, world, name, z);
		}

		private static Action Dropper(Node node)
		{
			return delegate
			{
				VegetaCombatPresentation.FreeIfValid(node);
			};
		}

		private static Callable Freer(Node node)
		{
			return Callable.From(Dropper(node));
		}

		private static void Hang(Node parent, Node child)
		{
			parent.AddChild(child, false, (Node.InternalMode)0);
		}

		private static Sprite2D Lit(Sprite2D sprite, Texture2D tex)
		{
			sprite.Texture = tex;
			sprite.Centered = true;
			((CanvasItem)sprite).Material = (Material)(object)VegetaCombatPresentation.CreateAdditiveMaterial();
			return sprite;
		}

		private static Color Hidden()
		{
			return new Color(1f, 1f, 1f, 0f);
		}

		private static Tween Together(Node node)
		{
			Tween val = node.CreateTween();
			val.SetParallel(true);
			return val;
		}

		private static PropertyTweener Ease(Tween tw, GodotObject target, NodePath property, Variant goal, double seconds, Tween.TransitionType curve, Tween.EaseType ease)
		{
			return tw.TweenProperty(target, property, goal, seconds).SetTrans(curve).SetEase(ease);
		}

		private static void Embers(Node2D holder, Texture2D dot, int amount, Color core, Color edge, float life, float speedLo, float speedHi, float sizeLo, float sizeHi, float heading, float spread, float fall)
		{
			Hang((Node)(object)holder, (Node)(object)VegetaCombatPresentation.CreateBurst(dot, core, edge, amount, life, speedLo, speedHi, sizeLo, sizeHi, heading, spread, new Vector2(0f, fall), 0f));
		}

		private static void Inflow(Node2D holder, Texture2D dot, int amount, Color core, Color edge, float a, float b, float c, float d, float e, float f)
		{
			Hang((Node)(object)holder, (Node)(object)VegetaCombatPresentation.CreateStream(dot, core, edge, amount, a, b, c, d, e, f, Vector2.Zero));
		}

		public static void SpawnRing(Node2D holder, Color core, Color edge, float peak, float squash, float delay, float life)
		{
			float num = 0.16f * peak;
			Vector2 scale = default(Vector2);
			scale = new Vector2(num, squash * num);
			Vector2 val = default(Vector2);
			val = new Vector2(peak, squash * peak);
			float num2 = 0.68f * life;
			Sprite2D val2 = Lit(new Sprite2D(), (Texture2D)(object)VegetaCombatPresentation.CreateRingTexture(160, 0.042f, core, edge));
			((CanvasItem)val2).Modulate = new Color(1f, 1f, 1f, 0.68f);
			((Node2D)val2).Scale = scale;
			((CanvasItem)val2).ZIndex = 1;
			Hang((Node)(object)holder, (Node)(object)val2);
			Tween val3 = Together((Node)(object)val2);
			PropertyTweener val4 = Ease(val3, (GodotObject)(object)val2, (NodePath)("scale"), (Variant)(val), num2, (Tween.TransitionType)5, (Tween.EaseType)1);
			val4.SetDelay((double)delay);
			PropertyTweener val5 = Ease(val3, (GodotObject)(object)val2, (NodePath)("modulate:a"), (Variant)(0f), num2, (Tween.TransitionType)4, (Tween.EaseType)0);
			val5.SetDelay((double)delay);
			val3.Chain().TweenCallback(Freer((Node)(object)val2));
		}

		public static void SpawnBoltImpact(Node2D holder, Color core, Color edge, float size)
		{
			float peak = size * 1.3f;
			float sizeLo = size * 0.5f;
			float sizeHi = size * 1.2f;
			SpawnRing(holder, core, edge, peak, 0.62f, 0f, 0.16f);
			Embers(holder, (Texture2D)(object)VegetaCombatPresentation.GetParticleDotTexture(), 22, core, edge, 0.34f, 120f, 380f, sizeLo, sizeHi, 0f, (float)Math.PI, 300f);
		}

		public static void PlayBolts(Creature source, IEnumerable<Creature> targets, Color color, int hits, float size, float arcHeight)
		{
			Run(delegate
			{
				Volley(source, targets, color, hits, size, arcHeight);
			});
		}

		private static void Volley(Creature source, IEnumerable<Creature> targets, Color color, int hits, float size, float arcHeight)
		{
			int shots = Math.Clamp(hits, 1, 6);
			Color core = Lighten(color, 0.7f);
			Vector2 val = default(Vector2);
			val = new Vector2(-46f, -26f);
			Node container;
			Vector2 world;
			if (!TryAnchor(source, out container, out world))
			{
				return;
			}
			Vector2 muzzle = world + val;
			foreach (Creature target in targets)
			{
				Pelt(container, muzzle, target, core, color, size, arcHeight, shots);
			}
		}

		private static void Pelt(Node container, Vector2 muzzle, Creature target, Color core, Color color, float size, float arcHeight, int shots)
		{
			Node container2;
			Vector2 world;
			if (target != null && target.IsAlive && TryAnchor(target, out container2, out world))
			{
				for (int i = 0; i < shots; i++)
				{
					SpawnBolt(container, muzzle, world, core, color, size, arcHeight, (float)i * 0.075f, i);
				}
			}
		}

		public static void SpawnBolt(Node container, Vector2 from, Vector2 to, Color core, Color edge, float size, float arcHeight, float delay, int index)
		{
			Node2D val = NewHolder(container, from, "CellBolt", 33);
			Sprite2D val2 = Lit(new Sprite2D(), (Texture2D)(object)VegetaCombatPresentation.CreateShardTexture(72, 18, core, edge));
			((Node2D)val2).Scale = new Vector2(2.3f * size, 1.25f * size);
			((CanvasItem)val2).Modulate = Hidden();
			Hang((Node)(object)val, (Node)(object)val2);
			Sprite2D val3 = Lit(new Sprite2D(), (Texture2D)(object)VegetaCombatPresentation.CreateRadialGlowTexture(64, core, edge));
			float num = 1.05f * size;
			((Node2D)val3).Scale = new Vector2(num, num);
			((CanvasItem)val3).Modulate = Hidden();
			Hang((Node)(object)val, (Node)(object)val3);
			float num2 = ((index % 2 == 0) ? 1f : (-0.55f));
			float num3 = arcHeight * num2 * Mathf.Lerp(0.7f, 1.15f, GD.Randf());
			Vector2 val4 = (from + to) * 0.5f + new Vector2(0f, 0f - num3);
			float num4 = 0.24f;
			double seconds = (double)num4 * 0.5;
			Vector2 val5 = to - from;
			float num5 = (((Node2D)val2).Rotation = val5.Angle());
			((Node2D)val2).Position = new Vector2(Mathf.Cos(num5), Mathf.Sin(num5)) * (34f * size);
			Tween val6 = ((Node)val).CreateTween();
			val6.TweenInterval((double)delay);
			val6.TweenCallback(Callable.From(Ignite(val3, val2)));
			Ease(val6, (GodotObject)(object)val, (NodePath)("global_position"), (Variant)(val4), seconds, (Tween.TransitionType)1, (Tween.EaseType)1);
			Ease(val6, (GodotObject)(object)val, (NodePath)("global_position"), (Variant)(to), seconds, (Tween.TransitionType)1, (Tween.EaseType)0);
			val6.TweenCallback(Callable.From(Land(val, val2, core, edge, size)));
			Ease(val6, (GodotObject)(object)val3, (NodePath)("scale"), (Variant)(new Vector2(2.4f * size, 2.4f * size)), 0.1, (Tween.TransitionType)5, (Tween.EaseType)1);
			val6.Parallel().TweenProperty((GodotObject)(object)val3, (NodePath)("modulate:a"), (Variant)(0f), 0.16);
			val6.TweenCallback(Freer((Node)(object)val));
		}

		private static Action Ignite(Sprite2D head, Sprite2D tail)
		{
			return delegate
			{
				if (GodotObject.IsInstanceValid((GodotObject)(object)head))
				{
					((CanvasItem)head).Modulate = new Color(1f, 1f, 1f, 1f);
					((CanvasItem)tail).Modulate = new Color(1f, 1f, 1f, 0.9f);
				}
			};
		}

		private static Action Land(Node2D holder, Sprite2D tail, Color core, Color edge, float size)
		{
			return delegate
			{
				if (GodotObject.IsInstanceValid((GodotObject)(object)holder))
				{
					VegetaCombatPresentation.FreeIfValid((Node)(object)tail);
					SpawnBoltImpact(holder, core, edge, size);
				}
			};
		}

		public static void PlayTransformFlash(Creature creature, Color color)
		{
			Run(delegate
			{
				TransformFlash(creature, color);
			});
		}

		private static void TransformFlash(Creature creature, Color color)
		{
			Node2D val = Stage(creature, "CellTransformFlash", 24);
			if (val != null)
			{
				Color val2 = Lighten(color, 0.74f);
				SpawnRing(val, val2, color, 3f, 0.34f, 0f, 0.32f);
				SpawnRing(val, val2, color, 2f, 0.3f, 0.1f, 0.28f);
				Sprite2D val3 = Lit(new Sprite2D(), (Texture2D)(object)VegetaCombatPresentation.CreateRadialGlowTexture(128, val2, color));
				((Node2D)val3).Scale = new Vector2(0.3f, 0.3f);
				((CanvasItem)val3).Modulate = Hidden();
				((CanvasItem)val3).ZIndex = 2;
				Hang((Node)(object)val, (Node)(object)val3);
				Tween val4 = Together((Node)(object)val3);
				val4.TweenProperty((GodotObject)(object)val3, (NodePath)("modulate:a"), (Variant)(0.78f), 0.1);
				Ease(val4, (GodotObject)(object)val3, (NodePath)("scale"), (Variant)(new Vector2(2.2f, 2.8f)), 0.3, (Tween.TransitionType)5, (Tween.EaseType)1);
				Ease(val4.Chain(), (GodotObject)(object)val3, (NodePath)("modulate:a"), (Variant)(0f), 0.34, (Tween.TransitionType)1, (Tween.EaseType)0);
				val4.Chain().TweenCallback(Freer((Node)(object)val3));
				Embers(val, (Texture2D)(object)VegetaCombatPresentation.GetParticleDotTexture(), 110, val2, color, 0.95f, 240f, 620f, 0.6f, 1.9f, -(float)Math.PI / 2f, Mathf.DegToRad(20f), -140f);
				FreeAfter(val, 1.6f);
			}
		}

		public static void PlaySummonSwirl(Creature creature, Color color)
		{
			Run(delegate
			{
				SummonSwirl(creature, color);
			});
		}

		private static void SummonSwirl(Creature creature, Color color)
		{
			Node2D val = Stage(creature, "CellSummonSwirl", 23);
			if (val != null)
			{
				Color core = Lighten(color, 0.68f);
				Inflow(val, (Texture2D)(object)VegetaCombatPresentation.GetParticleDotTexture(), 90, core, color, 0.55f, 0.55f, -420f, 200f, 0.5f, 1.4f);
				SpawnRing(val, core, color, 2f, 0.4f, 0.42f, 0.26f);
				FreeAfter(val, 1.5f);
			}
		}

		public static void EnsureDarkAura(Creature creature, bool on, Color color)
		{
			Run(delegate
			{
				DarkAura(creature, on, color);
			});
		}

		private static void DarkAura(Creature creature, bool on, Color color)
		{
			NCombatRoom instance = NCombatRoom.Instance;
			NCreature val = ((instance == null) ? null : instance.GetCreatureNode(creature));
			Node2D val2 = (Node2D)(object)((val == null) ? null : val.Visuals);
			if (val2 == null)
			{
				return;
			}
			Node2D nodeOrNull = ((Node)val2).GetNodeOrNull<Node2D>((NodePath)("CellDarkAura"));
			if (!on)
			{
				VegetaCombatPresentation.FreeIfValid((Node)(object)nodeOrNull);
			}
			else if (nodeOrNull == null)
			{
				nodeOrNull = new Node2D();
				((Node)nodeOrNull).Name = (StringName)("CellDarkAura");
				((CanvasItem)nodeOrNull).ZIndex = -1;
				Hang((Node)(object)val2, (Node)(object)nodeOrNull);
				nodeOrNull.GlobalScale = Vector2.One;
				Sprite2D nodeOrNull2 = ((Node)val2).GetNodeOrNull<Sprite2D>((NodePath)("Visuals/StaticModel"));
				bool flag = nodeOrNull2 != null && nodeOrNull2.Texture != null;
				Node2D obj = nodeOrNull;
				Vector2 globalPosition;
				if (!flag)
				{
					globalPosition = val2.GlobalPosition;
				}
				else
				{
					Rect2 rect = nodeOrNull2.GetRect();
					globalPosition = ((Node2D)nodeOrNull2).ToGlobal(rect.GetCenter());
				}
				obj.GlobalPosition = globalPosition;
				Hang((Node)(object)nodeOrNull, (Node)(object)VegetaCombatPresentation.CreateAmbientStream((Texture2D)(object)VegetaCombatPresentation.GetParticleDotTexture(), Lighten(color, 0.42f), color, 34, 1.5f, new Vector2(58f, 96f), new Vector2(0f, -26f), 0.35f, 1.1f));
			}
		}

	}
}
