using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using VegetaMod.VegetaCode.Powers;
using VegetaMod.VegetaCode.Cards;
using VegetaMod.VegetaCode.Forms;

namespace VegetaMod.VegetaCode.Presentation
{
	public static class VegetaThrowHand
	{
		public static float ThrowHx(Player player)
		{
			return Hand((player != null) ? player.Creature : null).X - 0.5f;
		}

		public static float ThrowHy(Player player)
		{
			return Hand((player != null) ? player.Creature : null).Y;
		}

		private static readonly Vector2 Smooth = new Vector2(0.7275f, 0.3906f);

		private static Vector2 Hand(Creature c)
		{
			if (c == null)
			{
				return new Vector2(0.76f, 0.48f);
			}
			if (c.HasPower<VegetaGreatApePower>())
			{
				return new Vector2(0.63f, 0.61f);
			}
			if (VegetaSuperSaiyanBlueEvolvedPower.IsEvolved(c))
			{
				return new Vector2(0.784f, 0.502f);
			}
			if (c.HasPower<VegetaSuperSaiyanBluePower>())
			{
				return new Vector2(0.679f, 0.415f);
			}
			if (c.HasPower<VegetaSuperSaiyanGodPower>())
			{
				return new Vector2(0.542f, 0.864f);
			}
			if (c.HasPower<VegetaUltraEgoDestroyerPower>())
			{
				return new Vector2(0.5f, 0.668f);
			}
			if (c.HasPower<VegetaUltraEgoPower>())
			{
				return Smooth;
			}
			if (c.HasPower<VegetaSuperSaiyan4Power>())
			{
				return new Vector2(0.41f, 0.513f);
			}
			VegetaSuperSaiyanPower power = c.GetPower<VegetaSuperSaiyanPower>();
			if (power != null)
			{
				int amount = ((PowerModel)power).Amount;
				if (amount >= 3)
				{
					return new Vector2(0.68f, 0.397f);
				}
				if (amount == 2)
				{
					return Smooth;
				}
				return VegetaTransformRules.IsSuperVegeta(c) ? new Vector2(0.96f, 0.559f) : Smooth;
			}
			if (c.HasPower<VegetaMajinPower>())
			{
				return Smooth;
			}
			return new Vector2(0.76f, 0.48f);
		}
	}
}
