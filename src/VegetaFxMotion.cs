using System;
using System.Collections.Generic;
using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using VegetaMod.VegetaCode.Cards;
using VegetaMod.VegetaCode.Presentation;

namespace VegetaMod.VegetaCode.Characters
{
	public static class VegetaFxMotion
	{
		private const string FadeNodeName = "VegetaPoseCrossfade";

		public static readonly Dictionary<ulong, Tween> Acting = new Dictionary<ulong, Tween>();

		public static readonly Dictionary<ulong, Tween> Idling = new Dictionary<ulong, Tween>();

		// the game resets the fight: the old fight's sprites are let go
		public static void ForgetSprites() { Acting.Clear(); Idling.Clear(); }

		private static float Facing(Sprite2D s)
		{
			if (!s.FlipH)
			{
				return 1f;
			}
			return -1f;
		}

		public static void Kill(Dictionary<ulong, Tween> table, ulong id)
		{
			Tween value;
			if (table.TryGetValue(id, out value) && GodotObject.IsInstanceValid((GodotObject)(object)value))
			{
				value.Kill();
			}
		}

		private static Tween BeginAction(Sprite2D s, Vector2 pos, Vector2 scale)
		{
			StopBreathing(s);
			Kill(Acting, ((GodotObject)s).GetInstanceId());
			((Node2D)s).Position = pos;
			((Node2D)s).Scale = scale;
			Tween val = ((Node)s).CreateTween();
			val.SetParallel(false);
			val.SetPauseMode((Tween.TweenPauseMode)2);
			return val;
		}

		private static void EndAction(Sprite2D s, Tween t, Vector2 pos, Vector2 scale)
		{
			ulong id = ((GodotObject)s).GetInstanceId();
			t.Finished += delegate
			{
				((Node2D)s).Position = pos;
				((Node2D)s).Scale = scale;
				Acting.Remove(id);
				Breathe(s, pos, scale, 1.013f, 2f, 1.5f);
			};
			Acting[id] = t;
		}

		private static void Step(Tween t, Sprite2D s, Vector2 pos, Tween.TransitionType posTrans, Tween.EaseType posEase, Vector2 scale, Tween.TransitionType scaleTrans, Tween.EaseType scaleEase, float seconds)
		{
			t.TweenProperty((GodotObject)(object)s, (NodePath)("position"), (Variant)(pos), (double)seconds).SetTrans(posTrans).SetEase(posEase);
			t.Parallel().TweenProperty((GodotObject)(object)s, (NodePath)("scale"), (Variant)(scale), (double)seconds).SetTrans(scaleTrans)
				.SetEase(scaleEase);
		}

		public static void Windup(Sprite2D s, int punches, Vector2 rest, Vector2 restScale, float sizeUp)
		{
			Vector2 scale = restScale * sizeUp;
			Tween t = BeginAction(s, rest, scale);
			float num = Facing(s);
			Vector2 pos = rest - new Vector2(12f * num, 0f);
			Vector2 pos2 = rest + new Vector2(46f * num, 0f);
			Vector2 scale2 = default(Vector2);
			scale2 = new Vector2(scale.X * 1.04f, scale.Y * 0.95f);
			Vector2 scale3 = default(Vector2);
			scale3 = new Vector2(scale.X * 1.06f, scale.Y * 0.97f);
			int num2 = Math.Max(1, Math.Min(5, punches));
			for (int i = 0; i < num2; i++)
			{
				Step(t, s, pos, (Tween.TransitionType)4, (Tween.EaseType)1, scale2, (Tween.TransitionType)4, (Tween.EaseType)1, 0.06f);
				Step(t, s, pos2, (Tween.TransitionType)7, (Tween.EaseType)1, scale3, (Tween.TransitionType)7, (Tween.EaseType)1, 0.05f);
				Step(t, s, rest, (Tween.TransitionType)10, (Tween.EaseType)1, scale, (Tween.TransitionType)4, (Tween.EaseType)2, 0.1f);
			}
			EndAction(s, t, rest, scale);
		}

		public static void Flinch(Sprite2D s, Vector2 rest, Vector2 restScale)
		{
			Tween t = BeginAction(s, rest, restScale);
			Step(t, s, rest + new Vector2(-18f * Facing(s), 0f), (Tween.TransitionType)4, (Tween.EaseType)1, restScale * 0.975f, (Tween.TransitionType)4, (Tween.EaseType)1, 0.06f);
			Step(t, s, rest, (Tween.TransitionType)4, (Tween.EaseType)2, restScale, (Tween.TransitionType)4, (Tween.EaseType)2, 0.095f);
			EndAction(s, t, rest, restScale);
		}

		public static void Breathe(Sprite2D s, Vector2 rest, Vector2 restScale, float grow, float lift, float half)
		{
			VegetaFxCraft.Breathe(s, rest, restScale, grow, lift, half);
		}

		public static void StopBreathing(Sprite2D s)
		{
			if (s != null && GodotObject.IsInstanceValid((GodotObject)(object)s))
			{
				ulong instanceId = ((GodotObject)s).GetInstanceId();
				Kill(Idling, instanceId);
				Idling.Remove(instanceId);
			}
		}

		public static void Freeze(Sprite2D s, Vector2 rest, Vector2 restScale)
		{
			VegetaFxCraft.Freeze(s, rest, restScale);
		}

		public static void Crossfade(Sprite2D s, Texture2D tex, float seconds)
		{
			VegetaFrames.Crossfade(s, tex, seconds);
		}

		private static void RememberTexture(Sprite2D s)
		{
			ulong instanceId = ((GodotObject)s).GetInstanceId();
			if (!VegetaCombatPresentation.GalickGunPoseOriginalTextures.ContainsKey(instanceId))
			{
				VegetaCombatPresentation.GalickGunPoseOriginalTextures[instanceId] = s.Texture;
			}
		}

		public static void SwapPose(Creature creature, Sprite2D s, string posePath, float seconds)
		{
			VegetaPoseHold.SwapPose(creature, s, posePath, seconds);
		}

		public static void SwapToGalick(Creature creature, Sprite2D s)
		{
			try
			{
				if (creature == null || s == null)
				{
					return;
				}
				string text = VegetaFormVisuals.ResolveGalickGunPosePath(creature);
				Texture2D val = (string.IsNullOrEmpty(text) ? null : ResourceLoader.Load<Texture2D>(text, (string)null, (ResourceLoader.CacheMode)1));
				if (val == null)
				{
					return;
				}
				ulong instanceId = ((GodotObject)s).GetInstanceId();
				RememberTexture(s);
				if (!VegetaCombatPresentation.GalickGunPoseOriginalScales.ContainsKey(instanceId))
				{
					ValueTuple<Vector2, Vector2> restTransform = VegetaFormVisuals.GetRestTransform(creature);
					VegetaCombatPresentation.GalickGunPoseOriginalPositions[instanceId] = restTransform.Item1;
					VegetaCombatPresentation.GalickGunPoseOriginalScales[instanceId] = restTransform.Item2;
				}
				((Node2D)s).Scale = VegetaCombatPresentation.GalickGunPoseOriginalScales[instanceId] * VegetaChargeAndGalickPoses.PoseZoom;
				VegetaPoseHold.Bump(s, null, 0.55f);
				Crossfade(s, val, 0.1f);
				SceneTree tree = ((Node)s).GetTree();
				if (tree != null)
				{
					tree.CreateTimer(0.55, true, false, false).Timeout += delegate
					{
						VegetaPoseHold.RestoreIfLatest(s, false);
					};
				}
				else
				{
					Restore(s);
				}
			}
			catch (Exception __caught1) { VegetaMod.VegetaCode.Characters.VegetaLog.Caught(__caught1, "VegetaFxMotion");
			}
		}

		public static void Restore(Sprite2D s)
		{
			Restore(s, false);
		}

		public static void Restore(Sprite2D s, bool crossfade)
		{
			VegetaFrames.Restore(s, crossfade);
		}

		public static void ThrowMotion(Creature creature, Sprite2D s)
		{
			VegetaFxCraft.ThrowMotion(creature, s);
		}
	}
}
