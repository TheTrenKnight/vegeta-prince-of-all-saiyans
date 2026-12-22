using System;
using System.Collections.Generic;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Combat.History;
using MegaCrit.Sts2.Core.Combat.History.Entries;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models;
using VegetaMod.VegetaCode.Cards.Ancient;
using VegetaMod.VegetaCode.Cards.Token;
using VegetaMod.VegetaCode.Cards.Uncommon;

namespace VegetaMod.VegetaCode.Cards
{
	public static class VegetaSkillDoubling
	{
		public static bool IsTransformation(CardModel card)
		{
			if (!(card is VegetaSuperSaiyanGodTransform) && !(card is VegetaTheLegendarySuperSaiyan) && !(card is VegetaArtificialMutation) && !(card is VegetaUltraEgo) && !(card is VegetaUltraEgoDestroyer) && !(card is VegetaGreatApeForm) && !(card is VegetaMajin) && !(card is VegetaSuperVegeta)
				&& !(card is VegetaMod.VegetaCode.Cards.Event.VegetaMetamoranFusion) && !(card is VegetaMod.VegetaCode.Cards.Event.VegetaPotaraEarrings))
			{
				return card is VegetaEndTransformation;
			}
			return true;
		}

		private static bool Doubles(PowerModel power, CardModel card)
		{
			Creature val = ((card.Owner != null) ? card.Owner.Creature : null);
			if (val == power.Owner && (int)card.Type == 2 && !(card is VegetaPrinceStep))
			{
				return !IsTransformation(card);
			}
			return false;
		}

		public static int ExtraSkillPlays(PowerModel power, CardModel card, Creature target, int plays)
		{
			if (!Doubles(power, card))
			{
				return plays;
			}
			return plays + power.Amount;
		}

		public static bool FollowsAttack(CardModel card)
		{
			List<CardPlayStartedEntry> list = new List<CardPlayStartedEntry>();
			foreach (CardPlayStartedEntry item in CombatManager.Instance.History.CardPlaysStarted)
			{
				if (item.CardPlay.Card.Owner == card.Owner && ((CombatHistoryEntry)item).HappenedThisTurn(card.CombatState))
				{
					list.Add(item);
				}
			}
			if (card.Pile != null && (int)card.Pile.Type == 5 && list.Count > 0 && list[list.Count - 1].CardPlay.Card == card)
			{
				list.RemoveAt(list.Count - 1);
			}
			if (list.Count > 0)
			{
				return (int)list[list.Count - 1].CardPlay.Card.Type == 1;
			}
			return false;
		}

		public static bool HitByMyAttackThisTurn(CardModel card, Creature target)
		{
			try
			{
				CombatManager instance = CombatManager.Instance;
				Creature creature = card.Owner.Creature;
				ICombatState val = ((creature == null) ? null : creature.CombatState);
				if (instance == null || instance.History == null || val == null || target == null)
				{
					return false;
				}
				foreach (CombatHistoryEntry entry in instance.History.Entries)
				{
					DamageReceivedEntry val2 = (DamageReceivedEntry)(object)((entry is DamageReceivedEntry) ? entry : null);
					if (val2 != null && val2.Receiver == target && val2.Dealer == creature && val2.CardSource != null && (int)val2.CardSource.Type == 1 && val2.Result != null && val2.Result.UnblockedDamage > 0 && entry.HappenedThisTurn(val))
					{
						return true;
					}
				}
			}
			catch (Exception __caught1) { VegetaMod.VegetaCode.Characters.VegetaLog.Caught(__caught1, "VegetaSkillDoubling");
			}
			return false;
		}
	}
}
