using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;
using VegetaMod.VegetaCode.Cards.Ancient;
using VegetaMod.VegetaCode.Cards.Uncommon;
using VegetaMod.VegetaCode.Characters;
using VegetaMod.VegetaCode.Patches;
using VegetaMod.VegetaCode.Cards.Basic;
using VegetaMod.VegetaCode.Cards;
using VegetaMod.VegetaCode.Presentation;
using VegetaMod.VegetaCode.Compatibility;

namespace VegetaMod.VegetaCode.Forms
{
	public static class VegetaFormRetrieval
	{
		private const string MapHiddenMeta = "vegeta_map_hidden";

		private const string DirtyFireworksId = "VEGETAMOD-VEGETA_DIRTY_FIREWORKS";

		public static void HideCombatBodyForMap(Node root)
		{
			VegetaLookCraft.HideCombatBodyForMap(root);
		}

		public static void MapClosed(NMapScreen screen, bool wasOpen)
		{
			try
			{
				if (!wasOpen || screen == null || screen.IsTraveling)
				{
					return;
				}
				SceneTree tree = ((Node)screen).GetTree();
				Node val = (Node)(object)((tree != null) ? tree.Root : null);
				VegetaStaticModelVisibility.ShowRoomModelsOnly(val);
				if (val == null)
				{
					return;
				}
				Stack<Node> stack = new Stack<Node>();
				stack.Push(val);
				while (stack.Count > 0)
				{
					foreach (Node child in stack.Pop().GetChildren(false))
					{
						CanvasItem val2 = (CanvasItem)(object)((child is CanvasItem) ? child : null);
						if (val2 != null && ((GodotObject)val2).HasMeta((StringName)("vegeta_map_hidden")))
						{
							((GodotObject)val2).RemoveMeta((StringName)("vegeta_map_hidden"));
							val2.Visible = true;
						}
						stack.Push(child);
					}
				}
			}
			catch (Exception __caught1) { VegetaMod.VegetaCode.Characters.VegetaLog.Caught(__caught1, "VegetaFormRetrieval");
			}
		}

		public static async Task StatBack(Creature owner, int amount, Type stat)
		{
			if (amount == 0 || owner == null)
			{
				return;
			}
			bool strength = stat == typeof(StrengthPower);
			if (strength)
			{
				await VegetaRunAndUiHooks.Str(owner, -amount, owner, null, false);
			}
			else
			{
				await VegetaRunAndUiHooks.Dex(owner, -amount, owner, null, false);
			}
		}

		public static void Windup(Sprite2D model, int punches, Vector2 rest, Vector2 restScale, float sizeUp, CardPlay cardPlay)
		{
			if (sizeUp > 1f && VegetaSsj4ShineBeams.ShineReady(model, cardPlay))
			{
				sizeUp = 1f;
			}
			VegetaHakaiVfx.Windup(model, punches, rest, restScale, sizeUp);
		}

		public static Task AddGodFinalFlash(Creature creature)
		{
			return VegetaGodPride.AddGodFinalFlash(creature);
		}

		private static bool IsCard(CardModel c, ModelId id)
		{
			if (c != null && ((AbstractModel)c).Id != (ModelId)null)
			{
				if (!(((AbstractModel)c).Id == id))
				{
					if (((AbstractModel)c).Id.Entry != null)
					{
						return ((AbstractModel)c).Id.Entry == id.Entry;
					}
					return false;
				}
				return true;
			}
			return false;
		}

		private static CardModel FirstIn(CardPile pile, ModelId id)
		{
			if (pile == null)
			{
				return null;
			}
			foreach (CardModel card in pile.Cards)
			{
				if (IsCard(card, id))
				{
					return card;
				}
			}
			return null;
		}

		private static async Task CopyFromDeck(Player player, ModelId id, CardModel canonical)
		{
			CardModel inDeck = FirstIn(player.Deck, id);
			ICombatState combat = ((player.Creature != null) ? player.Creature.CombatState : null);
			if (inDeck != null && combat != null)
			{
				CardModel copy = combat.CreateCard(canonical, player);
				if (inDeck.IsUpgraded && copy.IsUpgradable)
				{
					VegetaBetaCompat.UpgradeInternal(copy);
					copy.FinalizeUpgradeInternal();
				}
				await CardPileCmd.AddGeneratedCardToCombat(copy, (PileType)2, player, (CardPilePosition)2);
			}
		}

		// Born a Prince is Charge Ki after the Archaic Tooth, so it counts as Charge Ki here
		public static async Task RetrieveChargeKi(Player player, AbstractModel source)
		{
			PlayerCombatState cs = player.PlayerCombatState;
			CardModel[] canonicals = new CardModel[2]
			{
				(CardModel)(object)ModelDb.Card<VegetaChargeKi>(),
				(CardModel)(object)ModelDb.Card<VegetaBornAPrince>()
			};
			CardPile[] piles = (CardPile[])(object)new CardPile[4] { cs.DrawPile, cs.DiscardPile, cs.ExhaustPile, cs.Hand };
			foreach (CardPile pile in piles)
			{
				foreach (CardModel canonical in canonicals)
				{
					CardModel found = FirstIn(pile, ((AbstractModel)canonical).Id);
					if (found != null)
					{
						if (pile != cs.Hand)
						{
							await CardPileCmd.Add(found, (PileType)2, (CardPilePosition)2, source, false);
						}
						return;
					}
				}
			}
			foreach (CardModel canonical in canonicals)
			{
				ModelId id = ((AbstractModel)canonical).Id;
				if (!cs.AllCards.Any((CardModel c) => IsCard(c, id)) && FirstIn(player.Deck, id) != null)
				{
					await CopyFromDeck(player, id, canonical);
					return;
				}
			}
		}

		public static async Task RetrieveTransform(Player player, AbstractModel source)
		{
			if (!CombatManager.Instance.IsInProgress)
			{
				return;
			}
			PlayerCombatState cs = ((player != null) ? player.PlayerCombatState : null);
			if (cs == null)
			{
				return;
			}
			CardModel canonical = (CardModel)(object)ModelDb.Card<VegetaTheLegendarySuperSaiyan>();
			ModelId id = ((AbstractModel)canonical).Id;
			if (FirstIn(cs.Hand, id) != null)
			{
				return;
			}
			CardPile[] piles = (CardPile[])(object)new CardPile[3] { cs.DrawPile, cs.DiscardPile, cs.ExhaustPile };
			foreach (CardPile pile in piles)
			{
				CardModel found = FirstIn(pile, id);
				if (found != null)
				{
					await CardPileCmd.Add(found, (PileType)2, (CardPilePosition)2, source, false);
					return;
				}
			}
			// in the fight but outside the usual piles (e.g. the play area)
			CardModel elsewhere = ((cs.AllCards != null) ? cs.AllCards.FirstOrDefault((CardModel c) => IsCard(c, id) && !cs.Hand.Cards.Contains(c) && !cs.DrawPile.Cards.Contains(c) && !cs.DiscardPile.Cards.Contains(c)) : null);
			if (elsewhere != null)
			{
				await CardPileCmd.Add(elsewhere, (PileType)2, (CardPilePosition)2, source, false);
				return;
			}
			await CopyFromDeck(player, id, canonical);
		}

		public static void ScheduleMelee(Sprite2D staticModel, Node visualsRoot, Player player, CardPlay cardPlay, int repeatCount)
		{
			try
			{
				CardModel val = ((cardPlay != null) ? cardPlay.Card : null);
				VegetaPoseEventAndVfxFixes.s_dfUntilMs = ((val != null && ((AbstractModel)val).Id != (ModelId)null && string.Equals(((AbstractModel)val).Id.Entry, "VEGETAMOD-VEGETA_DIRTY_FIREWORKS", StringComparison.OrdinalIgnoreCase)) ? (Time.GetTicksMsec() + 1600) : 0);
			}
			catch (Exception __caught2) { VegetaMod.VegetaCode.Characters.VegetaLog.Caught(__caught2, "VegetaFormRetrieval");
			}
			VegetaCombatPresentation.ScheduleMeleeImpactFx(staticModel, visualsRoot, player, cardPlay, repeatCount);
		}
	}
}
