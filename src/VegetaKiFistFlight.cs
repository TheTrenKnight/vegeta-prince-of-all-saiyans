using Godot;
using VegetaMod.VegetaCode.Cards;

namespace VegetaMod.VegetaCode.Presentation
{
	public static class VegetaKiFistFlight
	{

		private const string Dir = "res://Vegeta/Images/Charui/vegeta_combat_model";

		public static Vector2 FistFor(string posePath)
		{
			return VegetaFrames.FistFor(posePath);
		}
	}
}
