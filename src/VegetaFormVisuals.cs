// VegetaFormVisuals: Which picture Vegeta shows for his current form: Galick Gun, attack and hurt poses, the defeated look, and
// refreshing his look (VegetaSpriteChooser).

using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using VegetaMod.VegetaCode.Cards;
using VegetaMod.VegetaCode.Presentation;

namespace VegetaMod.VegetaCode.Characters;

public static class VegetaFormVisuals
{
	public static string ResolveGalickGunPosePath(Creature creature)
	{
		return VegetaSpriteChooser.GalickPose(creature);
	}

	public static string ResolveAttackPosePath(Creature creature)
	{
		return VegetaSpriteChooser.AttackPose(creature);
	}

	public static string ResolveHurtPosePath(Creature creature)
	{
		return VegetaSpriteChooser.HurtPose(creature);
	}

	public static (Vector2 Pos, Vector2 Scale) GetRestTransform(Creature creature)
	{
		return VegetaSpriteChooser.RestTransform(creature);
	}

	public static void ApplyDeadVisual(Sprite2D staticModel)
	{
		VegetaSpriteChooser.LayDown(staticModel);
	}

	public static void ApplyDeadVisual(Sprite2D staticModel, Vector2 position, Vector2 scale)
	{
		VegetaSpriteChooser.LayDown(staticModel, position, scale);
	}

	public static void Refresh(Creature creature)
	{
		VegetaFrames.RefreshLook(creature);
	}

	public static void RefreshFacing(Creature creature)
	{
		VegetaSpriteChooser.FaceNearestFoe(creature);
	}

	public static void RefreshFacingToTarget(Creature creature, Creature target)
	{
		VegetaSpriteChooser.FaceTarget(creature, target);
	}
}
