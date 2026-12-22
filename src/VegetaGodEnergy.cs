using System;
using VegetaMod.VegetaCode.Compatibility;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using VegetaMod.VegetaCode.Cards.Token;
using VegetaMod.VegetaCode.Characters;
using VegetaMod.VegetaCode.Helpers;
using VegetaMod.VegetaCode.Powers;
using VegetaMod.VegetaCode.Cards;

namespace VegetaMod.VegetaCode.Forms
{
	public static class VegetaGodEnergy
	{
		public static decimal GodMaxEnergy(PowerModel power, Player player, decimal amount)
		{
			Creature owner = power.Owner;
			if (owner == null || owner.IsDead || player == null || owner.Player != player)
			{
				return amount;
			}
			if (power is VegetaSuperSaiyanGodPower && owner.HasPower<VegetaSuperSaiyanBluePower>())
			{
				return amount;
			}
			return amount + 1m;
		}

		public static bool Ss4Discount(PowerModel power, CardModel card, decimal cost, out decimal newCost)
		{
			return VegetaSs4Limit.Ss4Discount(power, card, cost, out newCost);
		}

		public static async Task ArtificialMutation(CardModel card, PlayerChoiceContext ctx, CardPlay play)
		{
			Creature me = card.Owner.Creature;
			await VegetaUltraEgoTriggerHelper.RemoveAllTransformPowers(me);
			await VegetaPowerCmd.Apply(ctx, ((PowerModel)ModelDb.Power<VegetaSuperSaiyan4Power>()).ToMutable(0), me, 1m, me, card);
			await CardPileCmd.AddGeneratedCardToCombat((CardModel)(object)card.CombatState.CreateCard<VegetaFinalShineAttack>(card.Owner), (PileType)2, card.Owner, (CardPilePosition)1);
			VegetaSs4Blutz.UpgradeAll(card.Owner);
			VegetaFormVisuals.Refresh(me);
			await VegetaBetaCompat.Exhaust(ctx, card, false, false);
		}

		public static bool NoDiscount(PowerModel power, CardModel card, decimal cost, out decimal newCost)
		{
			newCost = cost;
			return false;
		}

		public static Task Upkeep(PowerModel power, PlayerChoiceContext ctx, Player player)
		{
			return VegetaBlueEvolvedRules.Upkeep(power, ctx, player);
		}

		public static void Reload(Creature me)
		{
			try
			{
				if (NCombatRoom.Instance != null)
				{
					NCreature creatureNode = NCombatRoom.Instance.GetCreatureNode(me);
					if (creatureNode != null)
					{
						ReloadIcons((Node)(object)creatureNode);
					}
				}
			}
			catch (Exception __caught1) { VegetaMod.VegetaCode.Characters.VegetaLog.Caught(__caught1, "VegetaGodEnergy");
			}
		}

		private static void ReloadIcons(Node node)
		{
			foreach (Node child in node.GetChildren(false))
			{
				NPower val = (NPower)(object)((child is NPower) ? child : null);
				if (val != null)
				{
					try
					{
						if (val.Model is VegetaSuperSaiyanGodPower || val.Model is VegetaSuperSaiyanBluePower || val.Model is VegetaSuperSaiyanBlueEvolvedPower)
						{
							((GodotObject)val).Call((StringName)("Reload"), (Variant[])(object)new Variant[0]);
						}
					}
					catch (Exception __caught2) { VegetaMod.VegetaCode.Characters.VegetaLog.Caught(__caught2, "VegetaGodEnergy");
					}
				}
				else
				{
					ReloadIcons(child);
				}
			}
		}
	}
}
