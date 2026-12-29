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

	public static Func<Creature, Node2D> KiBlastHit(bool echo)
	{
		return VegetaFxKi.BlastHitMaker(echo);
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
