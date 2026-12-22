using MegaCrit.Sts2.Core.Entities.Creatures;

namespace VegetaMod.VegetaCode.Characters
{
	public static class VegetaBlueEvolvedVisuals
	{
		public const string IdlePath = "res://Vegeta/Images/Charui/vegeta_combat_model_super_saiyan_blue_evolved.png";

		public static string ModelPath(Creature creature)
		{
			return VegetaGogetaVisuals.ModelPath(creature);
		}

		public static string PosePath(Creature creature, string suffix)
		{
			return VegetaGogetaVisuals.PosePath(creature, suffix);
		}
	}
}
