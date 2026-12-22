using System;
using System.Collections.Generic;
using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Vfx;
using MegaCrit.Sts2.Core.Nodes.Vfx.Utilities;
using VegetaMod.VegetaCode.Monsters.Cell;
using VegetaMod.VegetaCode.Cards;
using VegetaMod.VegetaCode.Presentation;

namespace VegetaMod.VegetaCode.Monsters.Cell
{
	public static class VegetaCellStage
	{
		private sealed class Flight
		{
			public Vector2 From;

			public Vector2 To;

			public Vector2 Bend;

			public Vector2 Last;

			public Node2D Body;

			public Line2D Tail;

			public Node Layer;

			public Color Hue;

			public float Size;

			public Vector2 At(float p)
			{
				return MathHelper.BezierCurve(From, To, Bend, p);
			}

			public void Streak(float p)
			{
				Vector2 val = At(p);
				Body.GlobalPosition = val;
				((Node2D)Tail).GlobalPosition = val;
				Tail.SetPointPosition(0, Last - val);
				Tail.SetPointPosition(1, Vector2.Zero);
				Last = val;
			}

			public void Land()
			{
				Burst(Layer, To, Hue, Size, 0f);
			}
		}

		private sealed class BeamShot
		{

		}

		private const string ModelPath = "Visuals/StaticModel";

		private const Tween.TransitionType Linear = (Tween.TransitionType)0L;

		private const Tween.TransitionType Sine = (Tween.TransitionType)1L;

		private const Tween.TransitionType Quad = (Tween.TransitionType)4L;

		private const Tween.TransitionType Back = (Tween.TransitionType)10L;

		private const Tween.EaseType In = (Tween.EaseType)0L;

		private const Tween.EaseType Out = (Tween.EaseType)1L;

		private const Tween.EaseType InOut = (Tween.EaseType)2L;

		private static Texture2D Art(string path)
		{
			return ResourceLoader.Load<Texture2D>(path, (string)null, (ResourceLoader.CacheMode)1);
		}

		private static NCreature NodeOf(Creature creature)
		{
			NCombatRoom instance = NCombatRoom.Instance;
			if (instance == null)
			{
				return null;
			}
			return instance.GetCreatureNode(creature);
		}

		private static Control VfxLayer()
		{
			NCombatRoom instance = NCombatRoom.Instance;
			if (instance == null)
			{
				return null;
			}
			return instance.CombatVfxContainer;
		}

		public static Node2D ModelRoot(Creature creature)
		{
			NCreature val = NodeOf(creature);
			if (val == null)
			{
				return null;
			}
			return ((Node)val.Visuals).GetNodeOrNull<Node2D>((NodePath)("Visuals"));
		}

		public static Sprite2D ModelSprite(Creature creature)
		{
			NCreature val = NodeOf(creature);
			if (val == null)
			{
				return null;
			}
			return ((Node)val.Visuals).GetNodeOrNull<Sprite2D>((NodePath)("Visuals/StaticModel"));
		}

		private static Creature[] Living(IEnumerable<Creature> all)
		{
			List<Creature> list = new List<Creature>();
			foreach (Creature item in all)
			{
				if (item.IsAlive)
				{
					list.Add(item);
				}
			}
			return list.ToArray();
		}

		private static string PhaseArt(int phase)
		{
			switch (phase)
			{
			case 1:
				return "res://Vegeta/Images/Cell/perfect_cell.png";
			case 2:
				return "res://Vegeta/Images/Cell/full_power_cell.png";
			case 3:
				return "res://Vegeta/Images/Cell/super_perfect_cell.png";
			default:
				return null;
			}
		}

		private static Sprite2D Dress(Sprite2D s, Texture2D tex, Vector2 scale, Color tint)
		{
			s.Texture = tex;
			((Node2D)s).Scale = scale;
			((CanvasItem)s).Modulate = tint;
			return s;
		}

		private static Sprite2D Spot(Texture2D tex, Vector2 scale, Color tint, int layer)
		{
			Sprite2D val = Dress(new Sprite2D(), tex, scale, tint);
			((CanvasItem)val).ZIndex = layer;
			return val;
		}

		private static Color Faded(Color c, float keep)
		{
			return new Color(c.R, c.G, c.B, c.A * keep);
		}

		private static PropertyTweener To(Tween t, GodotObject o, string path, Vector2 v, double secs)
		{
			return t.TweenProperty(o, (NodePath)(path), (Variant)(v), secs);
		}

		private static PropertyTweener To(Tween t, GodotObject o, string path, Color v, double secs)
		{
			return t.TweenProperty(o, (NodePath)(path), (Variant)(v), secs);
		}

		private static PropertyTweener To(Tween t, GodotObject o, string path, float v, double secs)
		{
			return t.TweenProperty(o, (NodePath)(path), (Variant)(v), secs);
		}

		private static Tween Shape(Tween t, Tween.TransitionType trans, Tween.EaseType ease)
		{
			t.SetTrans(trans).SetEase(ease);
			return t;
		}

		private unsafe static void ExpandAndVanish(Tween t, Sprite2D s, Vector2 to, double secs)
		{
			To(t, (GodotObject)(object)s, "scale", to, secs);
			To(t, (GodotObject)(object)s, "modulate:a", 0f, secs);
			t.Chain().TweenCallback(Callable.From(new Action(s.QueueFreeSafely)));
		}

		private static void Ripple(Node layer, Texture2D dot, NCreature anchor, Vector2 from, Vector2 to, Color tint, int z, double secs)
		{
			Sprite2D val = Spot(dot, from, tint, z);
			GodotTreeExtensions.AddChildSafely(layer, (Node)(object)val);
			((Node2D)val).GlobalPosition = anchor.VfxSpawnPosition;
			Tween val2 = ((Node)val).CreateTween();
			val2.SetParallel(true);
			ExpandAndVanish(val2, val, to, secs);
		}

		private static void FlashBack(Sprite2D s, Color peak, double rise, double settle)
		{
			Tween t = ((Node)s).CreateTween();
			To(t, (GodotObject)(object)s, "modulate", peak, rise);
			To(t, (GodotObject)(object)s, "modulate", Colors.White, settle);
		}

		private static void Sway(Tween t, Sprite2D s, Vector2 pos, Vector2 scale, bool swell)
		{
			To(t, (GodotObject)(object)s, "position", pos, 1.100000023841858);
			To(t.Parallel(), (GodotObject)(object)s, "scale", swell ? (scale * 1.01f) : scale, 1.100000023841858);
		}

		public static void ShowPhase(Creature creature, int phase, bool animate)
		{
			try
			{
				ShowPhaseNow(creature, phase, animate);
			}
			catch (Exception __caught1) { VegetaMod.VegetaCode.Characters.VegetaLog.Caught(__caught1, "VegetaCellStage");
			}
		}

		public static void ShowPhaseNow(Creature creature, int phase, bool animate)
		{
			VegetaPoseEventAndVfxFixes.CellAura(creature, phase >= 3, new Color(0.22f, 0.95f, 0.32f, 1f));
			Sprite2D val = ModelSprite(creature);
			string text = PhaseArt(phase);
			if (val != null && text != null)
			{
				Texture2D val2 = Art(text);
				if (val2 != null && SwapArt(val, val2) && animate)
				{
					FlashBack(val, new Color(1.8f, 1.8f, 1.8f, 1f), 0.12, 0.28);
				}
			}
		}

		private static bool SwapArt(Sprite2D model, Texture2D art)
		{
			Texture2D texture = model.Texture;
			string text = ((texture == null) ? null : ((Resource)texture).ResourcePath);
			if (text == ((Resource)art).ResourcePath)
			{
				return false;
			}
			model.Texture = art;
			((CanvasItem)model).Modulate = Colors.White;
			return true;
		}

		public static void Breathe(Creature creature, float amplitude)
		{
			try
			{
				BreatheNow(creature, amplitude);
			}
			catch (Exception __caught2) { VegetaMod.VegetaCode.Characters.VegetaLog.Caught(__caught2, "VegetaCellStage");
			}
		}

		public static void BreatheNow(Creature creature, float amplitude)
		{
			Sprite2D val = ModelSprite(creature);
			if (val != null && FirstBreath(val))
			{
				Vector2 position = ((Node2D)val).Position;
				Vector2 scale = ((Node2D)val).Scale;
				Tween t = Shape(((Node)val).CreateTween().SetLoops(0), (Tween.TransitionType)1, (Tween.EaseType)2);
				Sway(t, val, position + new Vector2(0f, -amplitude), scale, true);
				Sway(t, val, position, scale, false);
			}
		}

		private static bool FirstBreath(Sprite2D model)
		{
			if (((GodotObject)model).HasMeta((StringName)("VegetaCellBreathing")))
			{
				return false;
			}
			((GodotObject)model).SetMeta((StringName)("VegetaCellBreathing"), (Variant)(true));
			return true;
		}

		public static void LungeNow(Creature creature, float distance)
		{
			Node2D val = ModelRoot(creature);
			Sprite2D val2 = ModelSprite(creature);
			if (val != null && val2 != null)
			{
				Vector2 position = val.Position;
				StepOutAndBack(Shape(((Node)val).CreateTween(), (Tween.TransitionType)4, (Tween.EaseType)1), val, position, distance);
				FlashBack(val2, new Color(1.2f, 1.5f, 1.2f, 1f), 0.05999999865889549, 0.18000000715255737);
			}
		}

		private static void StepOutAndBack(Tween t, Node2D root, Vector2 home, float distance)
		{
			To(t, (GodotObject)(object)root, "position", home + new Vector2(-distance, -2f), 0.09000000357627869);
			To(t, (GodotObject)(object)root, "position", home, 0.1599999964237213).SetEase((Tween.EaseType)2);
		}

		public static void Charge(Creature creature, Color color)
		{
			try
			{
				ChargeNow(creature, color);
			}
			catch (Exception __caught3) { VegetaMod.VegetaCode.Characters.VegetaLog.Caught(__caught3, "VegetaCellStage");
			}
		}

		public static void ChargeNow(Creature creature, Color color)
		{
			Sprite2D val = ModelSprite(creature);
			if (val != null)
			{
				FlashBack(val, color, 0.11999999731779099, 0.2800000011920929);
				Pulse(creature, color, 0.42f, 0.22f);
			}
		}

		public static void Arrive(Creature creature)
		{
			ArriveQuietly(creature, true);
		}

		private static void ArriveQuietly(Creature creature, bool allowDeferred)
		{
			try
			{
				ArriveNow(creature, allowDeferred);
			}
			catch (Exception __caught4) { VegetaMod.VegetaCode.Characters.VegetaLog.Caught(__caught4, "VegetaCellStage");
			}
		}

		public static void ArriveNow(Creature creature, bool allowDeferred)
		{
			Node2D val = ModelRoot(creature);
			Sprite2D val2 = ModelSprite(creature);
			if (val != null && val2 != null)
			{
				Vector2 scale = val.Scale;
				val.Scale = scale * 0.84f;
				((CanvasItem)val2).Modulate = new Color(1.15f, 1.5f, 1.15f, 0.15f);
				To(Shape(((Node)val).CreateTween(), (Tween.TransitionType)10, (Tween.EaseType)1), (GodotObject)(object)val, "scale", scale, 0.3199999928474426);
				To(((Node)val2).CreateTween(), (GodotObject)(object)val2, "modulate", Colors.White, 0.2800000011920929);
				CellVfxKit.PlaySummonSwirl(creature, new Color(0.35f, 1f, 0.45f, 1f));
				CellBossVisuals.EnsureBreathing(creature);
			}
			else if (allowDeferred)
			{
				Callable val3 = Callable.From((Action)delegate
				{
					ArriveQuietly(creature, false);
				});
				val3.CallDeferred((Variant[])(object)new Variant[0]);
			}
		}

		public static void Transform(Creature creature, int phase)
		{
			try
			{
				TransformNow(creature, phase);
			}
			catch (Exception __caught5) { VegetaMod.VegetaCode.Characters.VegetaLog.Caught(__caught5, "VegetaCellStage");
			}
		}

		public static void TransformNow(Creature creature, int phase)
		{
			Color color = new Color(0.45f, 1.6f, 0.55f, 1f);
			CellVfxKit.PlayTransformFlash(creature, color);
		}

		public static void Windup(Creature creature, bool strongest)
		{
			try
			{
				LungeNow(creature, strongest ? 88f : 64f);
				NCombatRoom instance = NCombatRoom.Instance;
				if (instance != null)
				{
					instance.RadialBlur((VfxPosition)1);
				}
				NGame instance2 = NGame.Instance;
				if (instance2 != null)
				{
					instance2.ScreenShake((ShakeStrength)(strongest ? 4 : 3), (ShakeDuration)((!strongest) ? 1 : 2), 180f);
				}
			}
			catch (Exception __caught6) { VegetaMod.VegetaCode.Characters.VegetaLog.Caught(__caught6, "VegetaCellStage");
			}
		}

		public static void HitStop(bool strongest)
		{
			try
			{
				NGame instance = NGame.Instance;
				if (instance != null)
				{
					instance.DoHitStop((ShakeStrength)(strongest ? 4 : 2), (ShakeDuration)((!strongest) ? 1 : 2));
				}
			}
			catch (Exception __caught7) { VegetaMod.VegetaCode.Characters.VegetaLog.Caught(__caught7, "VegetaCellStage");
			}
		}

		public static void Pulse(Creature creature, Color color, float duration, float endScale)
		{
			Control val = VfxLayer();
			NCreature val2 = NodeOf(creature);
			Texture2D val3 = Art("res://images/vfx/dot.png");
			if (val != null && val2 != null && val3 != null)
			{
				Ripple((Node)(object)val, val3, val2, new Vector2(0.06f, 0.06f), new Vector2(endScale, endScale), color, 18, duration);
			}
		}

		public static void Burst(Node container, Vector2 position, Color color, float sizeMultiplier, float delay)
		{
			Texture2D val = Art("res://images/vfx/dot.png");
			if (val != null)
			{
				Sprite2D val2 = Spot(val, new Vector2(0.035f, 0.035f) * sizeMultiplier, new Color(color.R, color.G, color.B, 0f), 38);
				GodotTreeExtensions.AddChildSafely(container, (Node)(object)val2);
				((Node2D)val2).GlobalPosition = position;
				BlinkThenBloom(val2, delay, color.A, new Vector2(0.16f, 0.16f) * sizeMultiplier);
			}
		}

		private static void BlinkThenBloom(Sprite2D s, float delay, float alpha, Vector2 to)
		{
			Tween val = ((Node)s).CreateTween();
			val.TweenInterval((double)delay);
			To(val, (GodotObject)(object)s, "modulate:a", alpha, 0.02500000037252903);
			VegetaFinalExplosionVfx.ImpactParallel(val, true);
			ExpandAndVanish(val, s, to, 0.23999999463558197);
		}

		public static void Bolts(Creature source, IEnumerable<Creature> targets, Color primary, Color secondary, int hits, float sizeMultiplier, float arcHeight)
		{
			try
			{
				BoltsNow(source, Living(targets), primary, secondary, hits, sizeMultiplier, arcHeight);
			}
			catch (Exception __caught9) { VegetaMod.VegetaCode.Characters.VegetaLog.Caught(__caught9, "VegetaCellStage");
			}
		}

		public static void BoltsNow(Creature source, Creature[] targets, Color primary, Color secondary, int hits, float sizeMultiplier, float arcHeight)
		{
			Node val = (Node)(object)VfxLayer();
			NCreature val2 = NodeOf(source);
			Texture2D val3 = Art("res://images/vfx/dot.png");
			if (val == null || val2 == null || val3 == null)
			{
				return;
			}
			int count = Math.Clamp(hits, 1, 5);
			for (int i = 0; i < targets.Length; i++)
			{
				NCreature val4 = NodeOf(targets[i]);
				if (val4 != null)
				{
					Volley(val, val3, val2.VfxSpawnPosition, val4.VfxSpawnPosition, count, primary, secondary, sizeMultiplier, arcHeight);
				}
			}
		}

		private static void Volley(Node layer, Texture2D dot, Vector2 from, Vector2 to, int count, Color primary, Color secondary, float size, float arc)
		{
			Vector2 val = to - from;
			Vector2 val2 = val.Normalized();
			Vector2 val3 = default(Vector2);
			val3 = new Vector2(-val2.Y, val2.X);
			Vector2 launch = from + val2 * 46f + new Vector2(0f, -28f);
			Vector2 land = to - val2 * 16f;
			float num = (float)(count - 1) * 0.5f;
			for (int i = 0; i < count; i++)
			{
				bool flag = i % 2 == 0;
				Lane(layer, dot, launch, land, val3 * (((float)i - num) * 18f), flag ? (-arc) : (arc * 0.45f), flag ? primary : secondary, size, (float)i * 0.065f);
			}
		}

		private static void Lane(Node layer, Texture2D dot, Vector2 launch, Vector2 land, Vector2 shift, float lift, Color hue, float size, float delay)
		{
			Vector2 val = launch + shift;
			Vector2 val2 = land + shift * 0.35f;
			Vector2 control = (val + val2) * 0.5f + new Vector2(0f, lift);
			Bolt(layer, dot, val, control, val2, hue, size, delay);
		}

		public unsafe static void Bolt(Node container, Texture2D texture, Vector2 origin, Vector2 control, Vector2 end, Color color, float sizeMultiplier, float delay)
		{
			Flight flight = new Flight();
			flight.From = origin;
			flight.To = end;
			flight.Bend = control;
			flight.Layer = container;
			flight.Hue = color;
			flight.Size = 1.2f * sizeMultiplier;
			flight.Last = origin;
			Node2D val = new Node2D();
			((CanvasItem)val).ZIndex = 36;
			Sprite2D val2 = Dress(new Sprite2D(), texture, new Vector2(0.045f, 0.045f) * sizeMultiplier, Faded(color, 0.82f));
			Sprite2D val3 = Spot(texture, new Vector2(0.017f, 0.017f) * sizeMultiplier, new Color(1.5f, 1.5f, 1.5f, 1f), 1);
			Line2D val4 = new Line2D();
			val4.Width = 9f * sizeMultiplier;
			val4.DefaultColor = Faded(color, 0.58f);
			val4.Antialiased = true;
			((CanvasItem)val4).ZIndex = 35;
			val4.AddPoint(Vector2.Zero, -1);
			val4.AddPoint(Vector2.Zero, -1);
			flight.Body = val;
			flight.Tail = val4;
			GodotTreeExtensions.AddChildSafely(container, (Node)(object)val4);
			GodotTreeExtensions.AddChildSafely(container, (Node)(object)val);
			val.GlobalPosition = origin;
			GodotTreeExtensions.AddChildSafely((Node)(object)val, (Node)(object)val2);
			GodotTreeExtensions.AddChildSafely((Node)(object)val, (Node)(object)val3);
			Tween val5 = ((Node)val).CreateTween();
			val5.TweenInterval((double)delay);
			val5.TweenMethod(Callable.From<float>((Action<float>)flight.Streak), (Variant)(0f), (Variant)(1f), 0.23999999463558197).SetTrans((Tween.TransitionType)1).SetEase((Tween.EaseType)0);
			val5.TweenCallback(Callable.From((Action)flight.Land));
			To(val5, (GodotObject)(object)val, "modulate:a", 0f, 0.054999999701976776);
			To(val5.Parallel(), (GodotObject)(object)val4, "modulate:a", 0f, 0.07999999821186066);
			val5.TweenCallback(Callable.From(new Action(val.QueueFreeSafely)));
			val5.TweenCallback(Callable.From(new Action(val4.QueueFreeSafely)));
		}

		public static void MarkBigBangTarget(CellBoss boss)
		{
			try
			{
				MarkBigBangTargetNow(boss);
			}
			catch (Exception __caught10) { VegetaMod.VegetaCode.Characters.VegetaLog.Caught(__caught10, "VegetaCellStage");
			}
		}

		public static void MarkBigBangTargetNow(CellBoss boss)
		{
			NCombatRoom instance = NCombatRoom.Instance;
			if (instance == null)
			{
				return;
			}
			Creature val = LivingPlayer(boss, true);
			if (val == null)
			{
				val = LivingPlayer(boss, false);
			}
			NCreature val2 = ((boss.IsBigBangPending && val != null) ? instance.GetCreatureNode(val) : null);
			SweepMarkers(instance, val2);
			if (val2 != null && ((Node)val2).GetNodeOrNull((NodePath)("VegetaCellBigBangTarget")) == null)
			{
				Texture2D val3 = Art("res://Vegeta/Images/Cell/big_bang_target.png");
				if (val3 != null)
				{
					PlantMarker(val2, val3);
				}
			}
		}

		public static void UnmarkAll()
		{
			try
			{
				UnmarkAllNow();
			}
			catch (Exception __caught11) { VegetaMod.VegetaCode.Characters.VegetaLog.Caught(__caught11, "VegetaCellStage");
			}
		}

		public static void UnmarkAllNow()
		{
			NCombatRoom instance = NCombatRoom.Instance;
			if (instance != null)
			{
				SweepMarkers(instance, null);
			}
		}

		private static Creature LivingPlayer(CellBoss boss, bool chosenOnly)
		{
			ICombatState combatState = ((MonsterModel)boss).Creature.CombatState;
			if (combatState == null)
			{
				return null;
			}
			foreach (Player player in combatState.Players)
			{
				if ((!chosenOnly || player.NetId == boss.BigBangTargetNetId) && player.Creature.IsAlive)
				{
					return player.Creature;
				}
			}
			return null;
		}

		private static void SweepMarkers(NCombatRoom room, NCreature keep)
		{
			IEnumerable<NCreature> creatureNodes = room.CreatureNodes;
			IEnumerable<NCreature> removingCreatureNodes = room.RemovingCreatureNodes;
			List<NCreature> list = new List<NCreature>(creatureNodes);
			list.AddRange(removingCreatureNodes);
			for (int i = 0; i < list.Count; i++)
			{
				NCreature val = list[i];
				Node nodeOrNull = ((Node)val).GetNodeOrNull((NodePath)("VegetaCellBigBangTarget"));
				if (nodeOrNull != null && val != keep)
				{
					GodotTreeExtensions.QueueFreeSafely(nodeOrNull);
				}
			}
		}

		private static void PlantMarker(NCreature host, Texture2D art)
		{
			Sprite2D val = new Sprite2D();
			((Node)val).Name = (StringName)("VegetaCellBigBangTarget");
			Dress(val, art, new Vector2(0.14f, 0.14f), new Color(1f, 1f, 1f, 0.9f));
			((CanvasItem)val).ZIndex = 40;
			GodotTreeExtensions.AddChildSafely((Node)(object)host, (Node)(object)val);
			((Node2D)val).GlobalPosition = host.VfxSpawnPosition + new Vector2(0f, -35f);
			VegetaFinalExplosionVfx.SpinFromZero(((Node)val).CreateTween().SetLoops(0), (GodotObject)(object)val, (NodePath)("rotation"), (Variant)((float)Math.PI * 2f), 1.2000000476837158).SetTrans((Tween.TransitionType)0);
			Tween t = ((Node)val).CreateTween().SetLoops(0);
			To(t, (GodotObject)(object)val, "modulate:a", 0.55f, 0.44999998807907104);
			To(t, (GodotObject)(object)val, "modulate:a", 0.9f, 0.44999998807907104);
		}
	}
}
