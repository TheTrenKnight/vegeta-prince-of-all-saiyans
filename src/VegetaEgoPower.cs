using System;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using VegetaMod.VegetaCode.Cards;
using VegetaMod.VegetaCode.Characters;
using VegetaMod.VegetaCode.Extensions;
using VegetaMod.VegetaCode.Helpers;
using VegetaMod.VegetaCode.Forms;
using VegetaMod.VegetaCode.Ego;

namespace VegetaMod.VegetaCode.Powers
{
	public sealed class VegetaEgoPower : VegetaPower
	{
		private decimal _exact;

		[SpecialName]
		public override string CustomPackedIconPath
		{
			get
			{
				return "vegeta_ego_power.png".PowerImagePath();
			}
		}

		[SpecialName]
		public override string CustomBigIconPath
		{
			get
			{
				return "vegeta_ego_power.png".BigPowerImagePath();
			}
		}

		[SpecialName]
		public override PowerType Type
		{
			get
			{
				return (PowerType)1;
			}
		}

		[SpecialName]
		public override PowerStackType StackType
		{
			get
			{
				return (PowerStackType)1;
			}
		}

		public override async Task AfterCombatEnd(CombatRoom room)
		{
			await PowerCmd.Remove<VegetaEgoPower>(((PowerModel)this).Owner);
		}

		public static async Task AfterDamage(Task original, PlayerChoiceContext choiceContext, Player owner, Creature target, DamageResult result, Creature dealer, CardModel cardSource)
		{
			await original;
			if (!IsSelfInflicted(owner, dealer, cardSource))
			{
				await GainEgo(choiceContext, owner, (decimal)result.UnblockedDamage * VegetaEgoMultiplier.EgoMultiplier(target), null);
			}
		}

		public static bool IsSelfInflicted(Player owner, Creature dealer, CardModel cardSource)
		{
			if (dealer != null && dealer == owner.Creature)
			{
				return true;
			}
			if (cardSource != null && cardSource.Owner == owner && (int)cardSource.Type != 4)
			{
				return (int)cardSource.Type != 5;
			}
			return false;
		}

		public static decimal HpLossMultiplier(Creature creature)
		{
			decimal result = 1m;
			if (creature.HasPower<VegetaSuperSaiyanGodPower>())
			{
				result += 0.25m;
			}
			if (VegetaBlueEvolvedRules.BlueOrEvolved(creature))
			{
				result += 0.5m;
			}
			VegetaInsightUltraEgoPower power = creature.GetPower<VegetaInsightUltraEgoPower>();
			if (power != null)
			{
				result += (decimal)power.TotalBonus / 100m;
			}
			return result;
		}

		public static async Task FromCard(PlayerChoiceContext choiceContext, Player player, decimal amount, CardModel cardSource)
		{
			Creature creature = player == null ? null : player.Creature;
			if (creature != null && creature.HasPower<VegetaUltraEgoPower>() && !creature.HasPower<VegetaUltraEgoDestroyerPower>())
			{
				await VegetaDestroyerPower.Gain(choiceContext, player, amount);
				return;
			}
			await GainEgo(choiceContext, player, amount, cardSource);
		}

		public static async Task GainEgo(PlayerChoiceContext choiceContext, Player player, decimal amount, CardModel cardSource)
		{
			if (player == null || amount <= 0m || !(player.Character is VegetaMod.VegetaCode.Characters.Vegeta))
			{
				return;
			}
			Creature creature = player.Creature;
			if (creature != null && creature.CombatState != null && CombatManager.Instance != null && CombatManager.Instance.IsInProgress && !IsMeterDone(player, creature))
			{
				VegetaEgoPower power = creature.GetPower<VegetaEgoPower>();
				decimal exact = Math.Min(100m, ((power != null) ? power._exact : 0m) + amount);
				int shown = (int)Math.Floor(exact);
				int have = ((power != null) ? ((PowerModel)power).Amount : 0);
				if (shown > have)
				{
					await VegetaPowerCmd.Apply<VegetaEgoPower>(choiceContext, creature, (decimal)(shown - have), creature, cardSource, false);
					power = creature.GetPower<VegetaEgoPower>();
				}
				if (power != null)
				{
					power._exact = exact;
				}
				if (exact >= 100m)
				{
					await Awaken(player, creature);
				}
			}
		}

		private static bool IsMeterDone(Player player, Creature creature)
		{
			return VegetaFormMeters.IsMeterDone(player, creature);
		}

		private static Task Awaken(Player player, Creature creature)
		{
			return VegetaFormMeters.Awaken(player, creature);
		}
	}
}
