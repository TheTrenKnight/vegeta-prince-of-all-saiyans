using System;
using System.Threading.Tasks;
using BaseLib.Utils;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using VegetaMod.VegetaCode.Cards.Token;
using VegetaMod.VegetaCode.Characters;
using VegetaMod.VegetaCode.Powers;
using VegetaMod.VegetaCode.Forms;
using VegetaMod.VegetaCode.Patches;

namespace VegetaMod.VegetaCode.Cards
{
	public static class VegetaCardRules
	{
		private static Creature Holder(CardModel card)
		{
			Player owner = card.Owner;
			if (owner != null)
			{
				return owner.Creature;
			}
			return null;
		}

		public static bool HakaiReady(CardModel card, bool baseOk)
		{
			if (!baseOk)
			{
				return false;
			}
			Creature val = Holder(card);
			if (val == null)
			{
				return false;
			}
			if (!val.HasPower<VegetaSuperSaiyanGodPower>() && !VegetaBlueEvolvedRules.BlueOrEvolved(val) && !val.HasPower<VegetaUltraEgoPower>())
			{
				return val.HasPower<VegetaUltraEgoDestroyerPower>();
			}
			return true;
		}

		public static bool GodKiReady(CardModel card, bool baseOk)
		{
			if (!baseOk)
			{
				return false;
			}
			Creature val = Holder(card);
			if (val == null)
			{
				return false;
			}
			if (!val.HasPower<VegetaSuperSaiyanGodPower>())
			{
				return VegetaBlueEvolvedRules.BlueOrEvolved(val);
			}
			return true;
		}

		public static bool LegendaryReady(CardModel card, bool baseOk)
		{
			return VegetaSupremacy.LegendaryReady(card, baseOk);
		}

		public static bool RapidBlastReady(CardModel card, bool baseOk)
		{
			return VegetaRingsCode.Ready(card, baseOk);
		}

		public static bool PrideReady(CardModel card, bool baseOk)
		{
			return VegetaGodPride.PrideCardReady(card, baseOk);
		}

		public static bool DestroyerReady(CardModel card, bool baseOk)
		{
			if (!baseOk)
			{
				return false;
			}
			Creature val = Holder(card);
			if (val != null)
			{
				return val.GetPower<VegetaUltraEgoPower>() != null;
			}
			return false;
		}

		public static bool EndTransformReady(CardModel card, bool baseOk)
		{
			return VegetaEndAnyForm.Ready(card, baseOk);
		}

		public static bool TeamUpReady(CardModel card, bool baseOk)
		{
			if (baseOk)
			{
				return LivingTeammate(card) != null;
			}
			return false;
		}

		public static bool SideBySideReady(CardModel card, bool baseOk)
		{
			if (baseOk)
			{
				return AllyStanding(card);
			}
			return false;
		}

		public static Player LivingTeammate(CardModel card)
		{
			Creature val = Holder(card);
			ICombatState val2 = ((val == null) ? null : val.CombatState);
			if (val2 == null)
			{
				return null;
			}
			foreach (Player player in val2.Players)
			{
				if (player != null && player != card.Owner)
				{
					Creature creature = player.Creature;
					if (creature != null && creature.IsAlive)
					{
						return player;
					}
				}
			}
			return null;
		}

		public static bool AllyStanding(CardModel card)
		{
			Creature val = Holder(card);
			ICombatState val2 = ((val == null) ? null : val.CombatState);
			if (val2 == null)
			{
				return false;
			}
			foreach (Player player in val2.Players)
			{
				if (player != card.Owner && player.Creature.IsAlive && player.Creature.Side == card.Owner.Creature.Side)
				{
					return true;
				}
			}
			return false;
		}

		public static bool TrainingGoldGlow(CardModel card)
		{
			return VegetaTraining.TrainingGlow(card);
		}

		public static void UpgradeHakaiCopies(Player player)
		{
			UpgradeCopies(player, typeof(VegetaHakai));
		}

		public static void UpgradeGodKiCopies(Player player)
		{
			UpgradeCopies(player, typeof(VegetaGodKi));
		}

		private static void UpgradeCopies(Player player, Type kind)
		{
			VegetaHookWorks.UpgradeAllOfKind(player, kind);
		}

		public static async Task HakaiToHand(Player player, AbstractModel source)
		{
			PlayerCombatState piles = player.PlayerCombatState;
			ModelId hakai = ((AbstractModel)ModelDb.Card<VegetaHakai>()).Id;
			CardPile[] order = (CardPile[])(object)new CardPile[4] { piles.DrawPile, piles.DiscardPile, piles.ExhaustPile, piles.Hand };
			foreach (CardPile pile in order)
			{
				CardModel copy = FirstWithId(pile, hakai);
				if (copy == null)
				{
					continue;
				}
				if (pile != piles.Hand)
				{
					await CardPileCmd.Add(copy, (PileType)2, (CardPilePosition)2, source, false);
				}
				return;
			}
		}

		private static CardModel FirstWithId(CardPile pile, ModelId id)
		{
			foreach (CardModel card in pile.Cards)
			{
				if (((AbstractModel)card).Id == id)
				{
					return card;
				}
			}
			return null;
		}

		public static async Task KiBlastShot(CardModel card, PlayerChoiceContext choiceContext, CardPlay cardPlay, bool echo)
		{
			await CommonActions.CardAttack(card, cardPlay, 1, (string)null, (string)null, (string)null).BeforeDamage((Func<Task>)(() => KiBlastFlight(card, cardPlay, echo))).WithHitVfxNode(VegetaCombatPresentation.KiBlastHit(echo))
				.Execute(choiceContext);
		}

		private static async Task KiBlastFlight(CardModel card, CardPlay cardPlay, bool echo)
		{
			VegetaCombatPresentation.PlayKiBlastProjectile(card.Owner, cardPlay, echo);
			await Cmd.Wait(0.18f, false);
		}
	}
}
