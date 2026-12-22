using Godot;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using VegetaMod.VegetaCode.Cards;
using VegetaMod.VegetaCode.Presentation;

namespace VegetaMod.VegetaCode.Characters
{
	public static class VegetaFxBlast
	{
		public static void BigBang(Player player, CardPlay cardPlay, Node visualsRoot, Sprite2D model, Color? tint)
		{
			VegetaKiArt.BigBangAttack(player, cardPlay, visualsRoot, model, tint);
		}

		public static void Trail(Node2D anchor, Vector2 from, Vector2 to)
		{
			VegetaKiArt.BigBangTrail(anchor, from, to);
		}

		public static ShaderMaterial DragonWarp(Sprite2D sprite)
		{
			return VegetaTurnEndFix.DragonWarp(sprite);
		}

		public static void FinalExplosion(Player player, Node visualsRoot, Sprite2D model)
		{
			VegetaKiArt.FinalExplosionBurst(player, visualsRoot, model);
		}
	}
}
