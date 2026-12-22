using System;
using Godot;
using VegetaMod.VegetaCode.Cards;
using VegetaMod.VegetaCode.Presentation;

namespace VegetaMod.VegetaCode.Characters
{
	public static class VegetaFxBursts
	{
		public enum Life
		{
			Burst,
			Stream,
			Ambient
		}

		private const Tween.TransitionType Sine = (Tween.TransitionType)1L;

		private const Tween.TransitionType Quad = (Tween.TransitionType)4L;

		private const Tween.TransitionType Expo = (Tween.TransitionType)5L;

		private const Tween.TransitionType Back = (Tween.TransitionType)10L;

		private const Tween.EaseType In = (Tween.EaseType)0L;

		private const Tween.EaseType Out = (Tween.EaseType)1L;

		public static float SizeAt(Life kind, float t)
		{
			switch (kind)
			{
			case Life.Burst:
				return Mathf.Lerp(1f, 0.18f, Mathf.Pow(t, 1.4f));
			case Life.Stream:
				return Mathf.Lerp(0.35f, 1f, Mathf.Min(1f, t * 4f)) * Mathf.Lerp(1f, 0.5f, t);
			default:
				return Mathf.Lerp(0.5f, 1f, Mathf.Min(1f, t * 3f)) * Mathf.Lerp(1f, 0.35f, t);
			}
		}

		public static float AlphaAt(Life kind, float t)
		{
			switch (kind)
			{
			case Life.Burst:
				return Mathf.Pow(1f - t, 1.6f);
			case Life.Stream:
				return Mathf.Min(1f, t * 5f) * Mathf.Pow(1f - t, 1.2f) * 2.2f;
			default:
				return Mathf.Min(1f, t * 6f) * Mathf.Pow(1f - t, 1.1f) * 2f;
			}
		}

		private static ImageTexture SizeCurve(Life kind)
		{
			return VegetaFxCraft.SizeCurve((int)kind);
		}

		private static ImageTexture ColourCurve(Life kind, Color from, Color to)
		{
			return VegetaFxCraft.ColourCurve((int)kind, from, to);
		}

		private static GpuParticles2D Emitter(Texture2D texture, ParticleProcessMaterial pm, int amount, float lifetime, bool oneShot, int fps, int z, Rect2 visible)
		{
			GpuParticles2D val = new GpuParticles2D();
			val.Texture = texture;
			((CanvasItem)val).Material = (Material)(object)VegetaFxKit.Additive();
			val.ProcessMaterial = (Material)(object)pm;
			val.Amount = amount;
			val.Lifetime = lifetime;
			val.OneShot = oneShot;
			val.Explosiveness = (oneShot ? 0.95f : 0f);
			val.FixedFps = fps;
			val.LocalCoords = true;
			val.Emitting = true;
			((CanvasItem)val).ZIndex = z;
			val.VisibilityRect = visible;
			return val;
		}

		public static GpuParticles2D Burst(Texture2D texture, Color startColor, Color endColor, int amount, float lifetime, float speedMin, float speedMax, float scaleMin, float scaleMax, float baseAngle, float halfSpread, Vector2 gravity, float damping)
		{
			ParticleProcessMaterial val = new ParticleProcessMaterial();
			val.ParticleFlagDisableZ = true;
			val.ParticleFlagDampingAsFriction = true;
			val.EmissionShape = (ParticleProcessMaterial.EmissionShapeEnum)1;
			val.EmissionSphereRadius = 6f;
			val.Direction = new Vector3(Mathf.Cos(baseAngle), Mathf.Sin(baseAngle), 0f);
			val.Spread = Mathf.RadToDeg(halfSpread);
			val.InitialVelocityMin = speedMin;
			val.InitialVelocityMax = speedMax;
			val.Gravity = new Vector3(gravity.X, gravity.Y, 0f);
			val.Damping = new Vector2(damping * 0.65f, damping);
			val.ScaleMin = scaleMin;
			val.ScaleMax = scaleMax;
			val.ScaleCurve = (Texture2D)(object)SizeCurve(Life.Burst);
			val.ColorRamp = (Texture2D)(object)ColourCurve(Life.Burst, startColor, endColor);
			val.LifetimeRandomness = 0.30000001192092896;
			GpuParticles2D p = Emitter(texture, val, amount, lifetime, true, 60, 31, new Rect2(-800f, -800f, 1600f, 1600f));
			((Node)p).TreeEntered += delegate
			{
				if (GodotObject.IsInstanceValid((GodotObject)(object)p))
				{
					p.Restart();
					SceneTree tree = ((Node)p).GetTree();
					if (tree != null)
					{
						tree.CreateTimer((double)(lifetime * 1.8f + 0.2f), true, false, false).Timeout += delegate
						{
							VegetaFxKit.FreeLater((Node)(object)p);
						};
					}
				}
			};
			return p;
		}

		public static GpuParticles2D Stream(Texture2D texture, Color startColor, Color endColor, int amount, float lifetime, float duration, float radialVelocity, float emissionRadius, float scaleMin, float scaleMax, Vector2 gravity)
		{
			ParticleProcessMaterial val = new ParticleProcessMaterial();
			val.ParticleFlagDisableZ = true;
			val.EmissionShape = (ParticleProcessMaterial.EmissionShapeEnum)6;
			val.EmissionRingAxis = new Vector3(0f, 0f, 1f);
			val.EmissionRingHeight = 1f;
			val.EmissionRingRadius = emissionRadius;
			val.EmissionRingInnerRadius = emissionRadius * 0.72f;
			val.RadialVelocityMin = radialVelocity * 0.7f;
			val.RadialVelocityMax = radialVelocity;
			val.InitialVelocityMin = 0f;
			val.InitialVelocityMax = 0f;
			val.Gravity = new Vector3(gravity.X, gravity.Y, 0f);
			val.ScaleMin = scaleMin;
			val.ScaleMax = scaleMax;
			val.ScaleCurve = (Texture2D)(object)SizeCurve(Life.Stream);
			val.ColorRamp = (Texture2D)(object)ColourCurve(Life.Stream, startColor, endColor);
			val.LifetimeRandomness = 0.3499999940395355;
			GpuParticles2D p = Emitter(texture, val, amount, lifetime, false, 60, 21, new Rect2(-900f, -900f, 1800f, 1800f));
			((Node)p).TreeEntered += delegate
			{
				if (GodotObject.IsInstanceValid((GodotObject)(object)p))
				{
					p.Restart();
					SceneTree tree = ((Node)p).GetTree();
					if (tree != null)
					{
						tree.CreateTimer((double)duration, true, false, false).Timeout += delegate
						{
							if (GodotObject.IsInstanceValid((GodotObject)(object)p))
							{
								p.Emitting = false;
							}
						};
						tree.CreateTimer((double)(duration + lifetime * 1.4f), true, false, false).Timeout += delegate
						{
							VegetaFxKit.FreeLater((Node)(object)p);
						};
					}
				}
			};
			return p;
		}

		public static GpuParticles2D AmbientStream(Texture2D texture, Color startColor, Color endColor, int amount, float lifetime, Vector2 areaExtents, Vector2 drift, float scaleMin, float scaleMax)
		{
			ParticleProcessMaterial val = new ParticleProcessMaterial();
			val.ParticleFlagDisableZ = true;
			val.EmissionShape = (ParticleProcessMaterial.EmissionShapeEnum)3;
			val.EmissionBoxExtents = new Vector3(areaExtents.X, areaExtents.Y, 1f);
			val.Direction = new Vector3(0f, -1f, 0f);
			val.Spread = 32f;
			val.InitialVelocityMin = 12f;
			val.InitialVelocityMax = 46f;
			val.Gravity = new Vector3(drift.X, drift.Y, 0f);
			val.ScaleMin = scaleMin;
			val.ScaleMax = scaleMax;
			val.ScaleCurve = (Texture2D)(object)SizeCurve(Life.Ambient);
			val.ColorRamp = (Texture2D)(object)ColourCurve(Life.Ambient, startColor, endColor);
			val.LifetimeRandomness = 0.44999998807907104;
			return Emitter(texture, val, amount, lifetime, false, 30, -1, new Rect2(-500f, -700f, 1000f, 1200f));
		}

		public static Sprite2D Glowing(Texture2D texture, Color modulate, Vector2 scale, int z, float rotation)
		{
			Sprite2D val = new Sprite2D();
			val.Texture = texture;
			val.Centered = true;
			((CanvasItem)val).Material = (Material)(object)VegetaFxKit.Additive();
			((CanvasItem)val).Modulate = modulate;
			((Node2D)val).Scale = scale;
			((Node2D)val).Rotation = rotation;
			((CanvasItem)val).ZIndex = z;
			return val;
		}

		private static void GrowAndFade(Sprite2D s, Vector2 toScale, float growTime, Tween.TransitionType growTrans, float fadeTime, Tween.TransitionType fadeTrans, float delay)
		{
			Tween val = ((Node)s).CreateTween();
			val.SetParallel(true);
			val.TweenProperty((GodotObject)(object)s, (NodePath)("scale"), (Variant)(toScale), (double)growTime).SetTrans(growTrans).SetEase((Tween.EaseType)1)
				.SetDelay((double)delay);
			val.TweenProperty((GodotObject)(object)s, (NodePath)("modulate:a"), (Variant)(0f), (double)fadeTime).SetTrans(fadeTrans).SetEase((Tween.EaseType)0)
				.SetDelay((double)delay);
			val.Chain().TweenCallback(Callable.From((Action)delegate
			{
				VegetaFxKit.FreeLater((Node)(object)s);
			}));
		}

		public static void FlyAndFade(Sprite2D s, Vector2 offset, float life)
		{
			Tween val = ((Node)s).CreateTween();
			val.SetParallel(true);
			val.TweenProperty((GodotObject)(object)s, (NodePath)("position"), (Variant)(offset), (double)life).SetTrans((Tween.TransitionType)4).SetEase((Tween.EaseType)1);
			val.TweenProperty((GodotObject)(object)s, (NodePath)("modulate:a"), (Variant)(0f), (double)life).SetTrans((Tween.TransitionType)1).SetEase((Tween.EaseType)0);
			val.Chain().TweenCallback(Callable.From((Action)delegate
			{
				VegetaFxKit.FreeLater((Node)(object)s);
			}));
		}

		public static void Flash(Node2D holder, float peak, Color core, float life, float stretch)
		{
			Sprite2D val = Glowing((Texture2D)(object)VegetaFxKit.KiGlow(), new Color(core.R, core.G, core.B, 1f), new Vector2(peak * 0.3f * stretch, peak * 0.3f), 2, 0f);
			((Node)holder).AddChild((Node)(object)val, false, (Node.InternalMode)0);
			GrowAndFade(val, new Vector2(peak * stretch, peak), life * 0.45f, (Tween.TransitionType)5, life, (Tween.TransitionType)4, 0f);
		}

		public static void KiRing(Node2D holder, float peak, float squash, Color ki, float life, float delay)
		{
			Sprite2D val = Glowing((Texture2D)(object)VegetaFxKit.KiRing(), new Color(ki.R, ki.G, ki.B, 0.95f), new Vector2(peak * 0.22f, peak * 0.22f * squash), 0, 0f);
			((Node)holder).AddChild((Node)(object)val, false, (Node.InternalMode)0);
			GrowAndFade(val, new Vector2(peak, peak * squash), life, (Tween.TransitionType)4, life, (Tween.TransitionType)1, delay);
		}

		public static void KiSparks(Node2D holder, int count, float scale, Color core, float baseAngle, float halfSpread, float minSpeed, float maxSpeed, float life)
		{
			VegetaFxCraft.KiSparks(holder, count, scale, core, baseAngle, halfSpread, minSpeed, maxSpeed, life);
		}

		public static void KiMotes(Node2D holder, int amount, float size, Color core, Color ki, float baseAngle, float halfSpread, float speedMin, float speedMax, float life, float gravityY)
		{
			VegetaFxCraft.KiMotes(holder, amount, size, core, ki, baseAngle, halfSpread, speedMin, speedMax, life, gravityY);
		}

		public static void RadialBurst(Node2D anchor, Vector2 world, float maxScale, float duration)
		{
			VegetaFxCraft.RadialBurst(anchor, world, maxScale, duration);
		}

		public static void BlastRing(Node2D holder, Color core, Color edge, float peak, float squash, float life)
		{
			Sprite2D val = Glowing((Texture2D)(object)VegetaFxKit.RingTexture(160, 0.045f, core, edge), new Color(1f, 1f, 1f, 0.72f), new Vector2(peak * 0.16f, peak * 0.16f * squash), 3, 0f);
			((Node)holder).AddChild((Node)(object)val, false, (Node.InternalMode)0);
			GrowAndFade(val, new Vector2(peak, peak * squash), life, (Tween.TransitionType)5, life, (Tween.TransitionType)4, 0f);
		}

		public static void BlastShards(Node2D holder, int count, Color core, Color edge, float size, float speedMin, float speedMax, float life)
		{
			ImageTexture texture = VegetaFxKit.ShardTexture(64, 16, core, edge);
			for (int i = 0; i < count; i++)
			{
				float num = (float)Math.PI * 2f * ((float)i / (float)count) + GD.Randf() * 0.28f;
				float num2 = Mathf.Lerp(speedMin, speedMax, GD.Randf());
				float num3 = size * Mathf.Lerp(0.6f, 1.4f, GD.Randf());
				Sprite2D val = Glowing((Texture2D)(object)texture, Colors.White, new Vector2(num3 * 1.2f, num3 * 0.9f), 3, num);
				((Node)holder).AddChild((Node)(object)val, false, (Node.InternalMode)0);
				FlyAndFade(val, new Vector2(Mathf.Cos(num), Mathf.Sin(num) * 0.78f) * num2, life);
			}
		}
	}
}
