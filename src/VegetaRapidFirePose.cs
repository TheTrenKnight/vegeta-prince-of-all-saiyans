using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models;
using VegetaMod.VegetaCode.Characters;
using VegetaMod.VegetaCode.Powers;
using VegetaMod.VegetaCode.Cards;

namespace VegetaMod.VegetaCode.Presentation
{
	public static class VegetaRapidFirePose
	{
		private const string Ssj3Raise = "res://Vegeta/Images/Charui/vegeta_combat_model_final_flash_raise_pose_ssj3.png";

		private static readonly Vector2 FrontBall;

		private static readonly Vector2 BackBall;

		private static bool s_back;

		public static string RapidPose(Creature creature)
		{
			if (IsSsj3(creature) && ResourceLoader.Exists("res://Vegeta/Images/Charui/vegeta_combat_model_final_flash_raise_pose_ssj3.png", ""))
			{
				s_back = false;
				return "res://Vegeta/Images/Charui/vegeta_combat_model_final_flash_raise_pose_ssj3.png";
			}
			return VegetaFormVisuals.ResolveAttackPosePath(creature);
		}

		public static bool UseOrbOrigin(Sprite2D model, Creature caster)
		{
			return VegetaFrames.UseOrbOrigin(model, caster);
		}

		public static Vector2 OrbOrigin(Sprite2D model)
		{
			Vector2 val = (s_back ? BackBall : FrontBall);
			s_back = !s_back;
			float num = (model.FlipH ? (-1f) : 1f);
			return ((Node2D)model).ToGlobal(new Vector2((val.X - 1024f) * num, val.Y - 1024f));
		}

		private static bool IsSsj3(Creature c)
		{
			if (c == null || c.IsDead || c.HasPower<VegetaGreatApePower>() || c.HasPower<VegetaSuperSaiyanGodPower>() || c.HasPower<VegetaSuperSaiyanBluePower>() || c.HasPower<VegetaUltraEgoPower>() || c.HasPower<VegetaUltraEgoDestroyerPower>() || c.HasPower<VegetaSuperSaiyan4Power>() || c.HasPower<VegetaMajinPower>())
			{
				return false;
			}
			VegetaSuperSaiyanPower power = c.GetPower<VegetaSuperSaiyanPower>();
			if (power != null)
			{
				return ((PowerModel)power).Amount >= 3;
			}
			return false;
		}

		static VegetaRapidFirePose()
		{
			FrontBall = new Vector2(1571f, 836f);
			BackBall = new Vector2(480f, 727f);
		}
	}
}
