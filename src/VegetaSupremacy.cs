using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using VegetaMod.VegetaCode.Characters;
using VegetaMod.VegetaCode.Helpers;
using VegetaMod.VegetaCode.Powers;
using VegetaMod.VegetaCode.Cards;

namespace VegetaMod.VegetaCode.Forms
{
	public static class VegetaSupremacy
	{
		public const int SuperVegetaCost = 2;

		private const string Icons = "res://Vegeta/Images/Powers/";

		public static int Stacks(Creature c)
		{
			VegetaSaiyanSupremacyPower vegetaSaiyanSupremacyPower = ((c == null) ? null : c.GetPower<VegetaSaiyanSupremacyPower>());
			if (vegetaSaiyanSupremacyPower != null)
			{
				return vegetaSaiyanSupremacyPower.SupremacyCount;
			}
			return 0;
		}

		public static int NeededFor(int stage)
		{
			return stage + 1;
		}

		public static bool Mastered(Creature c, int stage)
		{
			if (stage >= 1 && stage <= 3)
			{
				return Stacks(c) >= NeededFor(stage) + 1;
			}
			return false;
		}

		public static int Upkeep(Creature c, int stage)
		{
			int num;
			switch (stage)
			{
			default:
				num = 0;
				break;
			case 3:
				num = 4;
				break;
			case 2:
				num = 2;
				break;
			case 1:
				num = 1;
				break;
			}
			int num2 = num;
			if (num2 > 0 && Mastered(c, stage))
			{
				num2--;
			}
			return num2;
		}

		public static Task GrantSupremacy(PlayerChoiceContext choiceContext, Player player, int amount, CardModel cardSource)
		{
			return VegetaSupremacyPeaks.GrantSupremacy(choiceContext, player, amount, cardSource);
		}

		public static async Task Rebuild(PlayerChoiceContext choiceContext, Creature me, int count, CardModel cardSource)
		{
			VegetaSaiyanSupremacyPower have = me.GetPower<VegetaSaiyanSupremacyPower>();
			if (have != null && count > 0)
			{
				decimal offset = (decimal)count - ((PowerModel)have).Amount;
				if (offset != 0m)
				{
					await PowerCmd.ModifyAmount(choiceContext, (PowerModel)(object)have, offset, me, cardSource, false);
				}
				have.Configure(count);
				return;
			}
			await PowerCmd.Remove<VegetaSaiyanSupremacyPower>(me);
			if (count > 0)
			{
				VegetaSaiyanSupremacyPower power = (VegetaSaiyanSupremacyPower)(object)((PowerModel)ModelDb.Power<VegetaSaiyanSupremacyPower>()).ToMutable(0);
				power.Configure(count);
				await VegetaPowerCmd.Apply(choiceContext, (PowerModel)(object)power, me, count, me, cardSource);
			}
		}

		public static bool LegendaryReady(CardModel card, bool baseOk)
		{
			if (!baseOk)
			{
				return false;
			}
			Creature val = ((card.Owner == null) ? null : card.Owner.Creature);
			if (val == null)
			{
				return true;
			}
			int powerAmount = val.GetPowerAmount<VegetaSuperSaiyanPower>();
			if (powerAmount < 3)
			{
				return Stacks(val) >= NeededFor(powerAmount + 1);
			}
			return false;
		}

		public static async Task SsUpkeep(PowerModel power, CombatSide side, IReadOnlyList<Creature> participants, ICombatState combat)
		{
			VegetaSuperSaiyanPower p = (VegetaSuperSaiyanPower)(object)power;
			Creature owner = power.Owner;
			if (side != owner.Side || owner.Player == null)
			{
				return;
			}
			int cost = Upkeep(owner, p._tier);
			if (cost <= 0)
			{
				return;
			}
			((VegetaPower)(object)power).FlashNow();
			if (owner.Player.PlayerCombatState.Stars >= cost)
			{
				await PlayerCmd.LoseStars((decimal)cost, owner.Player);
				return;
			}
			int lower = p._tier - 1;
			bool kiDone = p._firstAttackBonusKiGrantedThisTurn;
			await PowerCmd.Remove<VegetaSuperSaiyanPower>(owner);
			if (lower > 0)
			{
				VegetaSuperSaiyanPower next = (VegetaSuperSaiyanPower)(object)((PowerModel)ModelDb.Power<VegetaSuperSaiyanPower>()).ToMutable(0);
				next.ConfigureTier(lower, kiDone);
				await VegetaPowerCmd.Apply((PowerModel)(object)next, owner, lower, owner, null);
				VegetaFormVisuals.Refresh(owner);
			}
		}

		public static string SsTextKey(PowerModel power, string defaultKey)
		{
			int tier = ((VegetaSuperSaiyanPower)(object)power)._tier;
			if (tier < 1 || tier > 3)
			{
				return defaultKey;
			}
			return "VEGETAMOD-VEGETA_SUPER_SAIYAN_POWER.smart_t" + tier + (Mastered(power.Owner, tier) ? "_m" : "");
		}

		public static string IconOverride(PowerModel power, bool big)
		{
			try
			{
				VegetaSuperSaiyanPower vegetaSuperSaiyanPower = power as VegetaSuperSaiyanPower;
				if (vegetaSuperSaiyanPower == null)
				{
					return null;
				}
				if (!power.IsMutable)
				{
					return null;   // template power: no owner to read (the game throws on it), so the default icon, as before
				}
				int num = power.Amount;
				try
				{
					int num2 = (int)power.DynamicVars["Tier"].BaseValue;
					if (num2 > num)
					{
						num = num2;
					}
				}
				catch (Exception __caught1) { VegetaMod.VegetaCode.Characters.VegetaLog.Caught(__caught1, "VegetaSupremacy");
				}
				bool flag = Mastered(power.Owner, num);
				if (num != 2 && num != 3 && !flag)
				{
					return null;
				}
				string text = "vegeta_super_saiyan_power" + ((num == 2 || num == 3) ? ("_" + num) : "") + (flag ? "_m" : "") + ".png";
				string text2 = "res://Vegeta/Images/Powers/" + (big ? "Big/" : "") + text;
				if (ResourceLoader.Exists(text2, ""))
				{
					return text2;
				}
				if (!flag)
				{
					return null;
				}
				string text3 = "res://Vegeta/Images/Powers/" + (big ? "Big/" : "") + "vegeta_super_saiyan_power" + ((num == 2 || num == 3) ? ("_" + num) : "") + ".png";
				return (num != 1 && ResourceLoader.Exists(text3, "")) ? text3 : null;
			}
			catch (Exception __caught2) { VegetaMod.VegetaCode.Characters.VegetaLog.Caught(__caught2, "VegetaSupremacy");
				return null;
			}
		}

		public static void MasteryIcon(Creature me)
		{
			try
			{
				if (me != null && NCombatRoom.Instance != null && me.HasPower<VegetaSuperSaiyanPower>())
				{
					NCreature creatureNode = NCombatRoom.Instance.GetCreatureNode(me);
					if (creatureNode != null)
					{
						ReloadIcons((Node)(object)creatureNode);
					}
				}
			}
			catch (Exception __caught3) { VegetaMod.VegetaCode.Characters.VegetaLog.Caught(__caught3, "VegetaSupremacy");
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
						if (val.Model is VegetaSuperSaiyanPower)
						{
							((GodotObject)val).Call((StringName)("Reload"), (Variant[])(object)new Variant[0]);
						}
					}
					catch (Exception __caught4) { VegetaMod.VegetaCode.Characters.VegetaLog.Caught(__caught4, "VegetaSupremacy");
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
