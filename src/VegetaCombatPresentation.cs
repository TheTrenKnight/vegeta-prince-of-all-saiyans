// VegetaCombatPresentation: Vegeta's combat presentation: ki blasts, beams, wind-ups, hit reactions, pose swaps and their sounds.
// Most methods hand off to the VegetaFx* and VegetaFrames classes; the shared settings (colours, card id sets, timings) are here.

using System;
using System.Collections.Generic;
using Godot;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Nodes.Vfx.Utilities;
using VegetaMod.VegetaCode.Cards;
using VegetaMod.VegetaCode.Presentation;
using VegetaMod.VegetaCode.Patches;

namespace VegetaMod.VegetaCode.Characters;

public static class VegetaCombatPresentation
{

	public static Dictionary<string, (string Path, string NodeName, float VolumeDb)> SpecialAttackSfxOverrides;

	public static Dictionary<string, (string Path, string NodeName)> SpecialSkillSfxOverrides;

	public static Color DragonTint;

	public static Dictionary<ulong, Texture2D> GalickGunPoseOriginalTextures;

	public static Dictionary<ulong, Vector2> GalickGunPoseOriginalPositions;

	public static Dictionary<ulong, Vector2> GalickGunPoseOriginalScales;

	public static HashSet<string> GalickGunPoseCardIds;

	public static Color KiDefaultColor;

	public static int _full_power_final_explosionHitIndex;

	public static Creature _full_power_final_explosionCaster;

	public static Sprite2D _full_power_final_explosionCasterModel;

	public static int _dirtyFireworksHitIndex;

	public static Color FinalExplosionCore;

	public static Color FinalExplosionEdge;

	private static int _powerfulOverhandStrikeHitIndex;

	public static void PlayKiBlastProjectile(Player player, CardPlay cardPlay, bool echo)
	{
		VegetaFxKi.Shot(player, cardPlay, echo);
	}

	public static Vector2 ResolveKiBlastImpactWorld(Creature target, Vector2 originWorld, float dir)
	{
		return VegetaFxKit.KiBlastLanding(target, originWorld, dir);
	}

	public static ImageTexture CreateSoftGlowTexture(int size, Color inner, Color outer, float coreK, float falloff)
	{
		return VegetaFxKit.SoftGlowTexture(size, inner, outer, coreK, falloff);
	}

	public static void TryPlayAttackWindup(Player player, CardPlay cardPlay)
	{
		VegetaPrideAndMutation.CardPlayed(player, cardPlay);
	}

	public static void TryPlayHitReaction(Creature creature)
	{
		VegetaFxDirector.GotHit(creature);
	}

	public static void PlayWindupTween(Sprite2D staticModel, int repeatCount, Vector2 basePos, Vector2 baseScale, float scaleMultiplier = 1f)
	{
		VegetaFxMotion.Windup(staticModel, repeatCount, basePos, baseScale, scaleMultiplier);
	}

	public static int ResolveAttackRepeatCount(string cardEntryId)
	{
		return VegetaFxKit.PunchCount(cardEntryId);
	}

	public static void PlaySfx(Node visualsRoot, string playerNodeName, string sfxPath, float volumeDb, bool randomPitch)
	{
		VegetaFxKit.Play(visualsRoot, playerNodeName, sfxPath, volumeDb, randomPitch);
	}

	public static void StartIdleBreathing(Sprite2D staticModel, Vector2 restPos, Vector2 restScale, float scaleMultiplier = 1.013f, float verticalOffset = 2f, float halfCycleSeconds = 1.5f)
	{
		VegetaFxMotion.Breathe(staticModel, restPos, restScale, scaleMultiplier, verticalOffset, halfCycleSeconds);
	}

	public static void StopAllMotion(Sprite2D staticModel, Vector2 restPos, Vector2 restScale)
	{
		VegetaFxMotion.Freeze(staticModel, restPos, restScale);
	}

	public static void CrossfadeTexture(Sprite2D staticModel, Texture2D newTex, float duration)
	{
		VegetaFxMotion.Crossfade(staticModel, newTex, duration);
	}

	public static void TrySwapToPose(Creature creature, Sprite2D staticModel, string posePath, float durationSeconds)
	{
		VegetaFxMotion.SwapPose(creature, staticModel, posePath, durationSeconds);
	}

	public static void TrySwapToGalickGunPose(Creature creature, Sprite2D staticModel)
	{
		VegetaFxMotion.SwapToGalick(creature, staticModel);
	}

	public static void TryRestoreFromGalickGunPose(Sprite2D staticModel)
	{
		VegetaFxMotion.Restore(staticModel);
	}

	public static void TryRestoreFromGalickGunPose(Sprite2D staticModel, bool crossfade)
	{
		VegetaFxMotion.Restore(staticModel, crossfade);
	}

	public static void TryPlayGalickGunBeamVfx(Player player, CardPlay cardPlay, Node visualsRoot, Sprite2D staticModel)
	{
		VegetaFxBeam.Galick(player, cardPlay, visualsRoot, staticModel);
	}

	public static bool TryGetCreatureChestWorld(Creature creature, out Vector2 world)
	{
		return VegetaFxKit.ChestOf(creature, out world);
	}

	public static Creature ResolvePrimaryBeamTarget(Player player, CardPlay cardPlay)
	{
		return VegetaFxKit.MainTarget(player, cardPlay);
	}

	public static Func<Creature, Node2D> KiHit(KiHitStyle style, float size = 1f, Color? ki = null, float facing = 1f)
	{
		return VegetaFxKi.HitMaker(style, size, ki, facing);
	}

	public static void SpawnKiSparks(Node2D holder, int count, float scale, Color core, float baseAngle, float halfSpread, float minSpeed, float maxSpeed, float life)
	{
		VegetaFxBursts.KiSparks(holder, count, scale, core, baseAngle, halfSpread, minSpeed, maxSpeed, life);
	}

	public static void FreeIfValid(Node node)
	{
		VegetaFxKit.FreeLater(node);
	}

	public static ImageTexture GetKiGlowTexture()
	{
		return VegetaFxKit.KiGlow();
	}

	public static void PlayImpactFeedback(ShakeStrength strength, ShakeDuration duration, bool hitStop)
	{
		VegetaFxPunch.Feedback(strength, duration, hitStop);
	}

	public static void SpawnRadialBurst(Node2D anchor, Vector2 world, float maxScale, float duration)
	{
		VegetaFxBursts.RadialBurst(anchor, world, maxScale, duration);
	}

	public static void ScheduleMeleeImpactFx(Sprite2D staticModel, Node visualsRoot, Player player, CardPlay cardPlay, int repeatCount)
	{
		VegetaFxPunch.Schedule(staticModel, visualsRoot, player, cardPlay, repeatCount);
	}

	public static void SpawnMeleeImpactFx(Creature enemy)
	{
		VegetaFxPunch.Impact(enemy);
	}

	public static GpuParticles2D CreateBurst(Texture2D texture, Color startColor, Color endColor, int amount, float lifetime, float speedMin, float speedMax, float scaleMin, float scaleMax, float baseAngle, float halfSpread, Vector2 gravity, float damping)
	{
		return VegetaFxBursts.Burst(texture, startColor, endColor, amount, lifetime, speedMin, speedMax, scaleMin, scaleMax, baseAngle, halfSpread, gravity, damping);
	}

	public static GpuParticles2D CreateStream(Texture2D texture, Color startColor, Color endColor, int amount, float lifetime, float duration, float radialVelocity, float emissionRadius, float scaleMin, float scaleMax, Vector2 gravity)
	{
		return VegetaFxBursts.Stream(texture, startColor, endColor, amount, lifetime, duration, radialVelocity, emissionRadius, scaleMin, scaleMax, gravity);
	}

	public static GpuParticles2D CreateAmbientStream(Texture2D texture, Color startColor, Color endColor, int amount, float lifetime, Vector2 areaExtents, Vector2 drift, float scaleMin, float scaleMax)
	{
		return VegetaFxBursts.AmbientStream(texture, startColor, endColor, amount, lifetime, areaExtents, drift, scaleMin, scaleMax);
	}

	public static ImageTexture GetParticleDotTexture()
	{
		return VegetaFxKit.Dot();
	}

	public static void TryPlayFinalExplosionVfx(Player player, Node visualsRoot, Sprite2D staticModel)
	{
		VegetaFxBlast.FinalExplosion(player, visualsRoot, staticModel);
	}

	public static Node2D CreateAllOutAttackHitVfx(Creature enemy)
	{
		Node2D node2D;
		try
		{
			Node2D holder = new Node2D
			{
				Name = "VegetaAllOutAttackFx",
				ZIndex = 31
			};
			if (TryGetCreatureChestWorld(enemy, out var chest))
			{
				holder.TreeEntered += delegate
				{
					if (GodotObject.IsInstanceValid(holder))
					{
						holder.GlobalPosition = chest;
					}
				};
			}
			Color color = KiDefaultColor.Lerp(new Color(1f, 1f, 1f), 0.74f);
			Sprite2D pillar = new Sprite2D
			{
				Texture = CreateRadialGlowTexture(128, color, KiDefaultColor),
				Centered = true,
				Material = CreateAdditiveMaterial(),
				Modulate = new Color(1f, 1f, 1f, 0f),
				Scale = new Vector2(0.55f, 0.4f),
				Position = new Vector2(0f, 30f),
				ZIndex = 1
			};
			holder.AddChild(pillar, forceReadableName: false, Node.InternalMode.Disabled);
			Tween tween = pillar.CreateTween();
			tween.SetParallel();
			tween.TweenProperty(pillar, "modulate:a", 1f, 0.05);
			tween.TweenProperty(pillar, "scale", new Vector2(0.62f, 4.4f), 0.2).SetTrans(Tween.TransitionType.Expo).SetEase(Tween.EaseType.Out);
			tween.TweenProperty(pillar, "position", new Vector2(0f, -190f), 0.2).SetTrans(Tween.TransitionType.Expo).SetEase(Tween.EaseType.Out);
			tween.Chain().TweenProperty(pillar, "modulate:a", 0f, 0.16).SetTrans(Tween.TransitionType.Sine)
				.SetEase(Tween.EaseType.In);
			tween.Chain().TweenCallback(Callable.From(delegate
			{
				FreeIfValid(pillar);
			}));
			SpawnBlastRing(holder, color, KiDefaultColor, 1.5f, 0.34f, 0.22f);
			SpawnKiSparks(holder, 6, 0.62f, color, -(float)Math.PI / 2f, Mathf.DegToRad(24f), 200f, 430f, 0.24f);
			holder.AddChild(CreateBurst(GetParticleDotTexture(), color, KiDefaultColor, 40, 0.5f, 280f, 640f, 0.6f, 1.6f, -(float)Math.PI / 2f, Mathf.DegToRad(20f), new Vector2(0f, 260f), 0f), forceReadableName: false, Node.InternalMode.Disabled);
			node2D = holder;
		}
		catch (Exception value)
		{
			GD.PrintErr($"[Vegeta][Vfx] Heaven piercing failed: {value}");
			node2D = null;
		}
		Node2D node2D2 = node2D;
		VegetaRunAndUiHooks.AutoFree(node2D2);
		return node2D2;
	}

	public static Node2D CreatePowerfulOverhandStrikeHitVfx(Creature enemy)
	{
		Node2D node2D;
		try
		{
			int num = _powerfulOverhandStrikeHitIndex++;
			Node2D holder = new Node2D
			{
				Name = "VegetaPowerfulOverhandStrikeFx",
				ZIndex = 31
			};
			if (TryGetCreatureChestWorld(enemy, out var chest))
			{
				holder.TreeEntered += delegate
				{
					if (GodotObject.IsInstanceValid(holder))
					{
						holder.GlobalPosition = chest;
					}
				};
			}
			Color color = KiDefaultColor.Lerp(new Color(1f, 1f, 1f), 0.72f);
			float num2 = ((num % 2 == 0) ? 1f : (-1f));
			for (int num3 = 0; num3 < 3; num3++)
			{
				float weight = (float)num3 / 2f;
				float num4 = Mathf.Lerp(-56f, 56f, weight) * num2;
				Vector2 position = new Vector2(Mathf.Cos(Mathf.DegToRad(num4)) * 52f - 34f, Mathf.Sin(Mathf.DegToRad(num4)) * 66f);
				Sprite2D hit = new Sprite2D
				{
					Texture = GetKiGlowTexture(),
					Centered = true,
					Material = CreateAdditiveMaterial(),
					Modulate = new Color(color.R, color.G, color.B),
					Scale = new Vector2(0.16f, 0.16f),
					Position = position,
					ZIndex = 2
				};
				holder.AddChild(hit, forceReadableName: false, Node.InternalMode.Disabled);
				float num5 = (float)num3 * 0.028f;
				Tween tween = hit.CreateTween();
				tween.TweenInterval(num5);
				tween.TweenProperty(hit, "scale", new Vector2(0.95f, 0.95f), 0.07).SetTrans(Tween.TransitionType.Expo).SetEase(Tween.EaseType.Out);
				tween.Parallel().TweenProperty(hit, "modulate:a", 0f, 0.16).SetTrans(Tween.TransitionType.Quad)
					.SetEase(Tween.EaseType.In);
				tween.TweenCallback(Callable.From(delegate
				{
					FreeIfValid(hit);
				}));
				SpawnKiSparks(holder, 3, 0.42f, color, Mathf.DegToRad(num4 * 0.5f), Mathf.DegToRad(30f), 90f, 190f, 0.18f);
			}
			holder.AddChild(CreateBurst(GetParticleDotTexture(), color, KiDefaultColor, 26, 0.32f, 130f, 400f, 0.5f, 1.3f, 0f, Mathf.DegToRad(90f), new Vector2(0f, 300f), 0f), forceReadableName: false, Node.InternalMode.Disabled);
			node2D = holder;
		}
		catch (Exception value)
		{
			GD.PrintErr($"[Vegeta][Vfx] Eight armed failed: {value}");
			node2D = null;
		}
		Node2D node2D2 = node2D;
		VegetaRunAndUiHooks.AutoFree(node2D2);
		return node2D2;
	}

	public static Func<Creature, Node2D> KiBlastHit(bool echo)
	{
		return VegetaFxKi.BlastHitMaker(echo);
	}

	public static void SpawnBlastRing(Node2D holder, Color core, Color edge, float peak, float squash, float life)
	{
		VegetaFxBursts.BlastRing(holder, core, edge, peak, squash, life);
	}

	public static void SpawnBlastShards(Node2D holder, int count, Color core, Color edge, float size, float speedMin, float speedMax, float life)
	{
		VegetaFxBursts.BlastShards(holder, count, core, edge, size, speedMin, speedMax, life);
	}

	public static void PlayFinalFlashVfx(Player player, CardPlay cardPlay, Node visualsRoot, Sprite2D staticModel)
	{
		VegetaFinalFlashLook.FinalFlashVfx(player, cardPlay, visualsRoot, staticModel);
	}

	public static void PlayFinalFlashThrowMotion(Creature creature, Sprite2D staticModel)
	{
		VegetaFxMotion.ThrowMotion(creature, staticModel);
	}

	public static CanvasItemMaterial CreateAdditiveMaterial()
	{
		return VegetaFxKit.Additive();
	}

	public static Sprite2D CreateWhiteGlow(float outerAlpha)
	{
		return VegetaFxKit.WhiteGlowSprite(outerAlpha);
	}

	public static ImageTexture CreateRingTexture(int size, float thickness, Color inner, Color outer)
	{
		return VegetaFxKit.RingTexture(size, thickness, inner, outer);
	}

	public static ImageTexture CreateShardTexture(int width, int height, Color inner, Color outer)
	{
		return VegetaFxKit.ShardTexture(width, height, inner, outer);
	}

	public static ImageTexture CreateRadialGlowTexture(int size, Color inner, Color outer)
	{
		return VegetaFxKit.GlowTexture(size, inner, outer);
	}

	public static GradientTexture2D CreateStreakTexture()
	{
		return VegetaFxKit.StreakTexture();
	}

	static VegetaCombatPresentation()
	{
		VegetaFxSetup.Fill();
	}

	public static string ResolveAttackSfx(string cardId)
	{
		if (string.Equals(cardId, "VEGETAMOD-VEGETA_FINAL_FLASH", StringComparison.OrdinalIgnoreCase))
		{
			return "res://Vegeta/Audio/sfx/combat/attack_windup/sfx_final_flash_a.wav";
		}
		if (string.Equals(cardId, "VEGETAMOD-VEGETA_FINAL_EXPLOSION", StringComparison.OrdinalIgnoreCase))
		{
			return "res://Vegeta/Audio/sfx/combat/attack_windup/sfx_final_explosion_a.wav";
		}
		return "res://Vegeta/Audio/sfx/combat/attack_windup/sfx_attack_windup_a.wav";
	}
}
