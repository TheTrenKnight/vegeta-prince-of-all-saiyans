using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using VegetaMod.VegetaCode.Cards;

namespace VegetaMod.VegetaCode.Presentation
{
	public static class VegetaSsj4GalickOrigin
	{
		public const string GalickPosePath = "res://Vegeta/Images/Charui/vegeta_combat_model_super_saiyan_4_galick_gun_pose.png";

		public static bool UseSsj4GalickOrigin(Sprite2D model, Creature caster)
		{
			return VegetaFrames.UseSsj4GalickOrigin(model, caster);
		}

		public static Vector2 Ssj4GalickOrigin(Sprite2D model)
		{
			Rect2 rect = model.GetRect();
			float num = (model.FlipH ? 0.2665f : 0.7335f);
			return ((Node2D)model).ToGlobal(new Vector2(rect.Position.X + rect.Size.X * num, rect.Position.Y + rect.Size.Y * 0.4549f));
		}
	}
}
