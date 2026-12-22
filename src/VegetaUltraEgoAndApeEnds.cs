using System;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using VegetaMod.VegetaCode.Cards.Token;
using VegetaMod.VegetaCode.Powers;
using VegetaMod.VegetaCode.Cards;
using VegetaMod.VegetaCode.Presentation;

namespace VegetaMod.VegetaCode.Forms
{
	public static class VegetaUltraEgoAndApeEnds
	{
		public static async Task<CardPileAddResult> UltraEgoEndEgoAddHakai(CardModel unused, PileType pile, Player player, CardPilePosition position)
		{
			Creature creature = player.Creature;
			await PowerCmd.Remove<VegetaEgoPower>(creature);
			await PowerCmd.Remove<VegetaInsightUltraEgoPower>(creature);
			return await CardPileCmd.AddGeneratedCardToCombat((CardModel)(object)creature.CombatState.CreateCard<VegetaHakai>(player), (PileType)2, player, (CardPilePosition)1);
		}

		public static Vector2 GreatApeBeamEnd(Vector2 flatEnd, Player player, Creature primaryTarget, Vector2 origin)
		{
			try
			{
				Creature val = ((player != null) ? player.Creature : null);
				if (val == null || val.IsDead || !val.HasPower<VegetaGreatApePower>())
				{
					return flatEnd;
				}
				float num = flatEnd.X - origin.X;
				if (Math.Abs(num) < 1f)
				{
					return flatEnd;
				}
				float val2 = 22f;
				Vector2 world;
				if (TryChest(primaryTarget, out world))
				{
					float num2 = world.X - origin.X;
					float num3 = world.Y - origin.Y;
					if (num2 * num > 0f && Math.Abs(num2) > 1f)
					{
						val2 = (float)(Math.Atan(num3 / Math.Abs(num2)) * 180.0 / Math.PI);
					}
				}
				val2 = Math.Max(10f, Math.Min(35f, val2));
				return new Vector2(flatEnd.X, origin.Y + Math.Abs(num) * (float)Math.Tan((double)val2 * Math.PI / 180.0));
			}
			catch (Exception ex)
			{
				GD.PrintErr("[Vegeta] Great Ape beam aim skipped: " + ex.Message);
				return flatEnd;
			}
		}

		private static bool TryChest(Creature creature, out Vector2 world)
		{
			return VegetaLookCraft.TryChest(creature, out world);
		}
	}
}
