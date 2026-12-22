using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using VegetaMod.VegetaCode.Cards;

namespace VegetaMod.VegetaCode.Presentation
{
	public static class VegetaEvolvedGalickOrigin
	{
		public const string GalickPosePath = "res://Vegeta/Images/Charui/vegeta_combat_model_super_saiyan_blue_evolved_galick_gun_pose.png";

		public static bool UseEvolvedGalickOrigin(Sprite2D model, Creature caster)
		{
			return VegetaFrames.UseEvolvedGalickOrigin(model, caster);
		}

		public static Vector2 EvolvedGalickOrigin(Sprite2D model)
		{
			Rect2 rect = model.GetRect();
			float num = (model.FlipH ? 0.3107f : 0.6893f);
			return ((Node2D)model).ToGlobal(new Vector2(rect.Position.X + rect.Size.X * num, rect.Position.Y + rect.Size.Y * 0.3796f));
		}
	}
}
