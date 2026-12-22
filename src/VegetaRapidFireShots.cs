using System;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using VegetaMod.VegetaCode.Cards;

namespace VegetaMod.VegetaCode.Presentation
{
	public static class VegetaRapidFireShots
	{
		private const string Ssj3Raise = "res://Vegeta/Images/Charui/vegeta_combat_model_final_flash_raise_pose_ssj3.png";

		public static void RapidSwap(Creature creature, Sprite2D model, string posePath, float duration)
		{
			VegetaRingsCode.Pose(creature, model, posePath, duration);
		}

		public static void RapidShot(Player player, CardPlay cardPlay, bool echo)
		{
			VegetaRingsCode.Shot(player, cardPlay, echo);
		}
	}
}
