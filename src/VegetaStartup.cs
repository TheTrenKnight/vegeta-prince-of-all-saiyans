using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Exceptions;
using VegetaMod.VegetaCode.Cards.Ancient;
using VegetaMod.VegetaCode.Encounters;
using VegetaMod.VegetaCode.Events;
using VegetaMod.VegetaCode.Monsters.Cell;
using VegetaMod.VegetaCode.Relics;
using VegetaMod.VegetaCode.Cards;
using VegetaMod.VegetaCode.Ego;

namespace VegetaMod.VegetaCode.Patches
{
	public static class VegetaStartup
	{

		public static readonly string[] KeyArt = new string[16]
		{
			"res://Vegeta/Images/Charui/vegeta_combat_model.png", "res://Vegeta/Images/Charui/vegeta_combat_model_dead.png", "res://Vegeta/Images/Charui/vegeta_rest_site_model.png", "res://Vegeta/Images/Charui/vegeta_merchant_model.png", "res://images/ui/hands/multiplayer_hand_vegeta_point.png", "res://images/ui/hands/multiplayer_hand_vegeta_rock.png", "res://images/ui/hands/multiplayer_hand_vegeta_paper.png", "res://images/ui/hands/multiplayer_hand_vegeta_scissors.png", "res://images/ui/combat/energy_counters/vegeta/vegeta_orb_layer_1.png", "res://images/ui/combat/energy_counters/vegeta/vegeta_orb_layer_2.png",
			"res://images/ui/combat/energy_counters/vegeta/vegeta_orb_layer_3.png", "res://images/ui/combat/energy_counters/vegeta/vegeta_orb_layer_4.png", "res://images/ui/combat/energy_counters/vegeta/vegeta_orb_layer_5.png", "res://images/ui/combat/vegeta_energy_star.png", "res://images/ui/combat/vegeta_energy_star_layer_2.png", "res://images/ui/combat/vegeta_energy_star_layer_3.png"
		};

		public static void Start()
		{
			VegetaHookWorks.ModStart();
		}

		public static void ReportCell()
		{
			try
			{
				GD.Print("[Vegeta] Cell registration: event=" + ModelDb.GetId<CellGames>().Entry + ":" + ModelDb.Contains(typeof(CellGames)) + ", encounter=" + ModelDb.GetId<CellBossEncounter>().Entry + ":" + ModelDb.Contains(typeof(CellBossEncounter)) + ", boss=" + ModelDb.GetId<CellBoss>().Entry + ":" + ModelDb.Contains(typeof(CellBoss)));
			}
			catch (Exception ex)
			{
				GD.PrintErr("[Vegeta] Cell registration check failed: " + ex);
			}
		}

		public static Task BlutzProgress(PlayerChoiceContext ctx, Player player, CardModel source, int add)
		{
			return VegetaEgoCards.WaveProgress(ctx, player, source, add);
		}

		public static bool ArtificialMutationWaiting(Player player)
		{
			if (player == null || player.PlayerCombatState == null || player.PlayerCombatState.AllCards == null)
			{
				return false;
			}
			foreach (CardModel allCard in player.PlayerCombatState.AllCards)
			{
				if (allCard is VegetaArtificialMutation && allCard.Pile != null && ((int)allCard.Pile.Type == 1 || (int)allCard.Pile.Type == 2 || (int)allCard.Pile.Type == 3))
				{
					return true;
				}
			}
			return false;
		}

		private static bool HasBlutz(CardModel card)
		{
			if (card != null && card.Keywords != null)
			{
				return card.Keywords.Contains(VegetaEgoKeyword.Ego);
			}
			return false;
		}

		public static IEnumerable<CardKeyword> ShowBlutz(CardModel card, IEnumerable<CardKeyword> keywords)
		{
			try
			{
				if (HasBlutz(card) && !keywords.Contains(VegetaEgoKeyword.Ego))
				{
					List<CardKeyword> list = new List<CardKeyword>(keywords);
					list.Add(VegetaEgoKeyword.Ego);
					return list;
				}
			}
			catch (CanonicalModelException)
			{
			}
			catch (MutableModelException)
			{
			}
			return keywords;
		}

	}
}
