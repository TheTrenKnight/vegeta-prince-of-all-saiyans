using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using VegetaMod.VegetaCode.Powers;
using VegetaMod.VegetaCode.Cards;
using VegetaMod.VegetaCode.Forms;

namespace VegetaMod.VegetaCode.Presentation
{
	public static class VegetaRaiseThrowPoses
	{
		private const string Raise = "res://Vegeta/Images/Charui/vegeta_combat_model_final_flash_raise_pose";

		private const string Throw = "res://Vegeta/Images/Charui/vegeta_combat_model_final_flash_throw_pose";

		public static string RaisePoseFor(Sprite2D model)
		{
			return PoseFor("res://Vegeta/Images/Charui/vegeta_combat_model_final_flash_raise_pose", model);
		}

		public static string ThrowPoseFor(Sprite2D model)
		{
			return PoseFor("res://Vegeta/Images/Charui/vegeta_combat_model_final_flash_throw_pose", model);
		}

		private static string PoseFor(string stem, Sprite2D model)
		{
			return VegetaFrames.FfPoseFor(stem, model);
		}

		public static string FormSuffix(Creature c)
		{
			if (VegetaTransformRules.IsSuperVegeta(c))
			{
				return "super_vegeta";
			}
			if (c == null || c.HasPower<VegetaGreatApePower>())
			{
				return null;
			}
			if (VegetaSuperSaiyanBlueEvolvedPower.IsEvolved(c))
			{
				return "evolved";
			}
			if (c.HasPower<VegetaSuperSaiyanBluePower>())
			{
				return "blue";
			}
			if (c.HasPower<VegetaSuperSaiyanGodPower>())
			{
				return "god";
			}
			if (c.HasPower<VegetaUltraEgoDestroyerPower>() || c.HasPower<VegetaUltraEgoPower>())
			{
				return "ue";
			}
			if (c.HasPower<VegetaSuperSaiyan4Power>())
			{
				return null;
			}
			if (c.HasPower<VegetaSuperSaiyanPower>())
			{
				return "ssj";
			}
			if (c.HasPower<VegetaMajinPower>())
			{
				return "majin";
			}
			return null;
		}
	}
}
