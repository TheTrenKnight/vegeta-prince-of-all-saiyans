using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Exceptions;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using VegetaMod.VegetaCode.Cards.Token;
using VegetaMod.VegetaCode.Characters;
using VegetaMod.VegetaCode.Helpers;
using VegetaMod.VegetaCode.Powers;
using VegetaMod.VegetaCode.Cards;
using VegetaMod.VegetaCode.Patches;
using VegetaMod.VegetaCode.Compatibility;

namespace VegetaMod.VegetaCode.Forms
{
	public static class VegetaGodPride
	{

		private const string Icons = "res://Vegeta/Images/Powers/";

		public static int Stacks(Creature c)
		{
			VegetaSaiyanPridePower vegetaSaiyanPridePower = ((c == null) ? null : c.GetPower<VegetaSaiyanPridePower>());
			if (vegetaSaiyanPridePower != null)
			{
				return Math.Max(0, ((PowerModel)vegetaSaiyanPridePower).Amount);
			}
			return 0;
		}

		public static int Stage(Creature c)
		{
			return VegetaBlueEvolvedRules.Stage(c);
		}

		public static int NeededFor(int stage)
		{
			switch (stage)
			{
			default:
				return 0;
			case 3:
				return 7;
			case 2:
				return 5;
			case 1:
				return 3;
			}
		}

		public static bool Mastered(Creature c, int stage)
		{
			if (stage >= 1 && stage <= 3)
			{
				return Stacks(c) >= NeededFor(stage) + 1;
			}
			return false;
		}

		public static int UpkeepCost(Creature c, int stage)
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
				num = 3;
				break;
			case 1:
				num = 2;
				break;
			}
			int num2 = num;
			if (num2 > 0 && Mastered(c, stage))
			{
				num2--;
			}
			return num2;
		}

		public static int Progress(VegetaSaiyanPridePower power)
		{
			return Math.Max(0, Math.Min(((PowerModel)power).Amount, 99));
		}

		public static Task Gain(PlayerChoiceContext ctx, Player owner, CardModel sourceCard, int amount)
		{
			return VegetaFormMeters.Gain(ctx, owner, sourceCard, amount);
		}

		public static bool PrideCardReady(CardModel card, bool baseOk)
		{
			return baseOk;
		}

		public static bool StepReady(CardModel card, bool baseOk)
		{
			if (!baseOk)
			{
				return false;
			}
			Creature val;
			try
			{
				val = ((card.Owner != null) ? card.Owner.Creature : null);
			}
			catch (CanonicalModelException)
			{
				return true;
			}
			catch (MutableModelException)
			{
				return true;
			}
			if (val == null)
			{
				return true;
			}
			int num = Stage(val);
			if (num < 3)
			{
				return Stacks(val) >= NeededFor(num + 1);
			}
			return false;
		}

		public static async Task Step(CardModel card, PlayerChoiceContext ctx, CardPlay play)
		{
			Player owner = card.Owner;
			Creature me = ((owner != null) ? owner.Creature : null);
			if (me == null)
			{
				return;
			}
			int from = Stage(me);
			if (from >= 3 || (!VegetaFormRules.FreePlay(play) && Stacks(me) < NeededFor(from + 1)))
			{
				return;
			}
			switch (from)
			{
			case 0:
			{
				await VegetaFormMeters.GodCardsBack(owner);
				await VegetaCardMoves.EnterGod(ctx, owner, card, false);
				await AddGodKi(owner);
				break;
			}
			case 1:
				await VegetaUltraEgoTriggerHelper.RemoveAllTransformPowers(me);
				await VegetaPowerCmd.Apply(ctx, ((PowerModel)ModelDb.Power<VegetaSuperSaiyanBluePower>()).ToMutable(0), me, 1m, me, card);
				VegetaFormVisuals.Refresh(me);
				UpgradeAll(owner, card);
				await AddGodKi(owner);
				VegetaGodKi.UpgradeAllInstancesInCombat(owner);
				VegetaHakai.UpgradeAllInstancesInCombat(owner);
				break;
			case 2:
				UpgradeAll(owner, card);
				await PowerCmd.Remove<VegetaSuperSaiyanBluePower>(me);
				await VegetaPowerCmd.Apply<VegetaSuperSaiyanBlueEvolvedPower>(ctx, me, 1m, me, card, false);
				VegetaFormVisuals.Refresh(me);
				VegetaGodKi.UpgradeAllInstancesInCombat(owner);
				VegetaHakai.UpgradeAllInstancesInCombat(owner);
				await VegetaGodFormApplied.AddGodFinalFlash(me);
				break;
			}
			MasteryIcons(me);
		}

		private static void UpgradeAll(Player owner, CardModel except)
		{
			PlayerCombatState playerCombatState = owner.PlayerCombatState;
			if (playerCombatState == null || playerCombatState.AllCards == null)
			{
				return;
			}
			foreach (CardModel item in new List<CardModel>(playerCombatState.AllCards))
			{
				if (item != except && item.IsUpgradable)
				{
					CardCmd.Upgrade(item, (CardPreviewStyle)1);
				}
			}
		}

		public static bool HasGodKi(Player owner)
		{
			PlayerCombatState val = ((owner != null) ? owner.PlayerCombatState : null);
			if (val == null || val.AllCards == null)
			{
				return false;
			}
			foreach (CardModel allCard in val.AllCards)
			{
				if (allCard is VegetaGodKi && allCard.Pile != null && ((int)allCard.Pile.Type == 2 || (int)allCard.Pile.Type == 1 || (int)allCard.Pile.Type == 3 || (int)allCard.Pile.Type == 5))
				{
					return true;
				}
			}
			return false;
		}

		private static async Task AddGodKi(Player owner)
		{
			Creature me = owner.Creature;
			if (me != null && me.CombatState != null && !HasGodKi(owner))
			{
				await CardPileCmd.AddGeneratedCardToCombat((CardModel)(object)me.CombatState.CreateCard<VegetaGodKi>(owner), (PileType)2, owner, (CardPilePosition)1);
			}
		}

		public static bool HasGodFinalFlash(Player owner)
		{
			PlayerCombatState val = ((owner != null) ? owner.PlayerCombatState : null);
			if (val == null || val.AllCards == null)
			{
				return false;
			}
			foreach (CardModel allCard in val.AllCards)
			{
				if (allCard is VegetaGodFinalFlash && allCard.Pile != null && ((int)allCard.Pile.Type == 2 || (int)allCard.Pile.Type == 1 || (int)allCard.Pile.Type == 3 || (int)allCard.Pile.Type == 5))
				{
					return true;
				}
			}
			return false;
		}

		public static async Task AddGodFinalFlash(Creature creature)
		{
			try
			{
				Player player = ((creature != null) ? creature.Player : null);
				if (player == null || player.PlayerCombatState == null || creature.IsDead || creature.CombatState == null || HasGodFinalFlash(player))
				{
					return;
				}
				CardModel card = (CardModel)(object)creature.CombatState.CreateCard<VegetaGodFinalFlash>(player);
				if (VegetaBlueEvolvedRules.BlueOrEvolved(creature) && card.IsUpgradable)
				{
					VegetaBetaCompat.UpgradeInternal(card);
					card.FinalizeUpgradeInternal();
				}
				await CardPileCmd.AddGeneratedCardToCombat(card, (PileType)2, player, (CardPilePosition)1);
			}
			catch (Exception ex)
			{
				GD.PrintErr("[Vegeta] God Final Flash not added: " + ex.Message);
			}
		}

		public static async Task GodKiPlay(VegetaGodKi card, PlayerChoiceContext ctx, CardPlay cardPlay)
		{
			Player owner = ((CardModel)card).Owner;
			await Gain(ctx, owner, (CardModel)(object)card, 1);
			await VegetaEgoPower.FromCard(ctx, owner, ((CardModel)card).DynamicVars["Ego"].BaseValue, (CardModel)(object)card);
		}

		public static Task Upkeep(PowerModel power, PlayerChoiceContext ctx, Player player)
		{
			return VegetaGodEnergy.Upkeep(power, ctx, player);
		}

		public static IEnumerable<DynamicVar> EvolvedVars(PowerModel power)
		{
			VegetaSuperSaiyanBlueEvolvedPower vegetaSuperSaiyanBlueEvolvedPower = (VegetaSuperSaiyanBlueEvolvedPower)(object)power;
			return (IEnumerable<DynamicVar>)(object)new DynamicVar[3]
			{
				new DynamicVar("Strength", 12m),
				new DynamicVar("Dexterity", 6m),
				new DynamicVar("Upkeep", 4m)
			};
		}

		private static async Task Stats(Creature c, int str, int dex, CardModel source)
		{
			if (c != null)
			{
				if (str != 0)
				{
					await VegetaRunAndUiHooks.Str(c, str, c, source, false);
				}
				if (dex != 0)
				{
					await VegetaRunAndUiHooks.Dex(c, dex, c, source, false);
				}
			}
		}

		public static Task GodApplied(PowerModel power, Creature target, decimal amount, Creature applier, CardModel source)
		{
			return Stats(target, 8, 4, source);
		}

		public static async Task GodRemoved(PowerModel power, Creature oldOwner)
		{
			await Stats(oldOwner, -8, -4, null);
			VegetaFormVisuals.Refresh(oldOwner);
		}

		public static Task BlueApplied(PowerModel power, Creature target, decimal amount, Creature applier, CardModel source)
		{
			return Stats(target, 10, 5, source);
		}

		public static async Task BlueRemoved(PowerModel power, Creature oldOwner)
		{
			await Stats(oldOwner, -10, -5, null);
			VegetaFormVisuals.Refresh(oldOwner);
		}

		public static Task EvolvedApplied(PowerModel power, Creature target, decimal amount, Creature applier, CardModel cardSource)
		{
			VegetaSuperSaiyanBlueEvolvedPower vegetaSuperSaiyanBlueEvolvedPower = (VegetaSuperSaiyanBlueEvolvedPower)(object)power;
			return Stats(target, 12, 6, cardSource);
		}

		public static async Task EvolvedRemoved(PowerModel power, Creature oldOwner)
		{
			VegetaSuperSaiyanBlueEvolvedPower evolved = (VegetaSuperSaiyanBlueEvolvedPower)(object)power;
			await Stats(oldOwner, -12, -6, null);
			VegetaFormVisuals.Refresh(oldOwner);
		}

		public static string IconOverride(PowerModel power, bool big)
		{
			try
			{
				Creature owner = power.IsMutable ? power.Owner : null;
				int num = Stage(owner);
				if (power is VegetaSuperSaiyanGodPower && num == 1 && Mastered(owner, 1))
				{
					return M("vegeta_super_saiyan_god_power", big);
				}
				if (power is VegetaSuperSaiyanBluePower && num == 2 && Mastered(owner, 2))
				{
					return M("vegeta_super_saiyan_blue_power", big);
				}
			}
			catch (Exception __caught1) { VegetaMod.VegetaCode.Characters.VegetaLog.Caught(__caught1, "VegetaGodPride");
			}
			return VegetaSupremacy.IconOverride(power, big);
		}

		public static string EvolvedIcon(PowerModel power)
		{
			VegetaSuperSaiyanBlueEvolvedPower power2 = (VegetaSuperSaiyanBlueEvolvedPower)(object)power;
			return EvolvedPath((PowerModel)(object)power2, false);
		}

		public static string EvolvedBigIcon(PowerModel power)
		{
			VegetaSuperSaiyanBlueEvolvedPower power2 = (VegetaSuperSaiyanBlueEvolvedPower)(object)power;
			return EvolvedPath((PowerModel)(object)power2, true);
		}

		private static string EvolvedPath(PowerModel power, bool big)
		{
			string text = "res://Vegeta/Images/Powers/" + (big ? "Big/" : "");
			try
			{
				if (power.IsMutable && power.Owner != null && Stage(power.Owner) == 3 && Mastered(power.Owner, 3))
				{
					string text2 = M("vegeta_super_saiyan_blue_evolved_power", big);
					if (text2 != null)
					{
						return text2;
					}
				}
			}
			catch (Exception __caught2) { VegetaMod.VegetaCode.Characters.VegetaLog.Caught(__caught2, "VegetaGodPride");
			}
			if (ResourceLoader.Exists(text + "vegeta_super_saiyan_blue_evolved_power.png", ""))
			{
				return text + "vegeta_super_saiyan_blue_evolved_power.png";
			}
			return text + "vegeta_super_saiyan_blue_power.png";
		}

		private static string M(string name, bool big)
		{
			string text = "res://Vegeta/Images/Powers/" + (big ? "Big/" : "") + name + "_m.png";
			if (!ResourceLoader.Exists(text, ""))
			{
				return null;
			}
			return text;
		}

		public static void MasteryIcons(Creature me)
		{
			try
			{
				if (me != null && NCombatRoom.Instance != null && Stage(me) != 0)
				{
					NCreature creatureNode = NCombatRoom.Instance.GetCreatureNode(me);
					if (creatureNode != null)
					{
						ReloadIcons((Node)(object)creatureNode);
					}
				}
			}
			catch (Exception __caught3) { VegetaMod.VegetaCode.Characters.VegetaLog.Caught(__caught3, "VegetaGodPride");
			}
		}

		private static readonly System.Reflection.FieldInfo s_powerModel = HarmonyLib.AccessTools.Field(typeof(NPower), "_model");

		private static void ReloadIcons(Node node)
		{
			foreach (Node child in node.GetChildren(false))
			{
				NPower val = (NPower)(object)((child is NPower) ? child : null);
				if (val != null)
				{
					try
					{
						PowerModel shown = s_powerModel == null ? null : s_powerModel.GetValue(val) as PowerModel;
						if (shown is VegetaSuperSaiyanGodPower || shown is VegetaSuperSaiyanBluePower || shown is VegetaSuperSaiyanBlueEvolvedPower)
						{
							((GodotObject)val).Call((StringName)("Reload"), (Variant[])(object)new Variant[0]);
						}
					}
					catch (Exception __caught4) { VegetaMod.VegetaCode.Characters.VegetaLog.Caught(__caught4, "VegetaGodPride");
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
