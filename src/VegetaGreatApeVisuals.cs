using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using VegetaMod.VegetaCode.Cards;
using VegetaMod.VegetaCode.Powers;
using VegetaMod.VegetaCode.Presentation;

namespace VegetaMod.VegetaCode.Characters
{
	public static class VegetaGreatApeVisuals
	{
		public const string IdlePath = "res://Vegeta/Images/Charui/vegeta_combat_model_great_ape.png";

		public const float GiantScale = 1.5f;

		private static bool IsApe(Creature creature)
		{
			if (creature != null && !creature.IsDead)
			{
				return creature.HasPower<VegetaGreatApePower>();
			}
			return false;
		}

		public static string ModelPath(Creature creature)
		{
			if (!IsApe(creature) || !ResourceLoader.Exists("res://Vegeta/Images/Charui/vegeta_combat_model_great_ape.png", ""))
			{
				return null;
			}
			return "res://Vegeta/Images/Charui/vegeta_combat_model_great_ape.png";
		}

		public static string PosePath(Creature creature, string suffix)
		{
			string text = ModelPath(creature);
			if (text == null)
			{
				return null;
			}
			string text2 = text.Substring(0, text.Length - 4) + suffix + ".png";
			if (!ResourceLoader.Exists(text2, ""))
			{
				return text;
			}
			return text2;
		}

		public static void ApplyScale(Creature creature, bool atOnce = false)
		{
			VegetaTurnEndFix.ApplyScale(creature, atOnce);
		}
	}
}
