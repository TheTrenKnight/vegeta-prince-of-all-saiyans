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

namespace VegetaMod.VegetaCode.Powers
{
	public sealed class VegetaDestroyerPower : VegetaPower
	{
		private decimal _exact;

		[SpecialName]
		public override string CustomPackedIconPath
		{
			get
			{
				return "vegeta_destroyer_power.png".PowerImagePath();
			}
		}

		[SpecialName]
		public override string CustomBigIconPath
		{
			get
			{
				return "vegeta_destroyer_power.png".BigPowerImagePath();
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
			await PowerCmd.Remove<VegetaDestroyerPower>(((PowerModel)this).Owner);
		}

		public static async Task AfterDamage(Task original, PlayerChoiceContext choiceContext, Player owner, Creature target, DamageResult result, Creature dealer, CardModel cardSource)
		{
			await original;
			if (target.HasPower<VegetaUltraEgoPower>() && !target.HasPower<VegetaUltraEgoDestroyerPower>() && !VegetaEgoPower.IsSelfInflicted(owner, dealer, cardSource))
			{
				await Gain(choiceContext, owner, (decimal)result.UnblockedDamage * VegetaEgoPower.HpLossMultiplier(target));
			}
		}

		public static async Task Gain(PlayerChoiceContext choiceContext, Player player, decimal amount)
		{
			if (player == null || amount <= 0m || !(player.Character is VegetaMod.VegetaCode.Characters.Vegeta))
			{
				return;
			}
			Creature creature = player.Creature;
			if (creature != null && creature.CombatState != null && CombatManager.Instance != null && CombatManager.Instance.IsInProgress && !IsDone(player, creature))
			{
				VegetaDestroyerPower power = creature.GetPower<VegetaDestroyerPower>();
				decimal exact = Math.Min(25m, ((power != null) ? power._exact : 0m) + amount);
				int shown = (int)Math.Floor(exact);
				int have = ((power != null) ? ((PowerModel)power).Amount : 0);
				if (shown > have)
				{
					await VegetaPowerCmd.Apply<VegetaDestroyerPower>(choiceContext, creature, (decimal)(shown - have), creature, (CardModel)null, false);
					power = creature.GetPower<VegetaDestroyerPower>();
				}
				if (power != null)
				{
					power._exact = exact;
				}
				if (exact >= 25m)
				{
					await Unleash(player, creature);
				}
			}
		}

		private static bool IsDone(Player player, Creature creature)
		{
			return VegetaFormMeters.IsDone(player, creature);
		}

		private static Task Unleash(Player player, Creature creature)
		{
			return VegetaFormMeters.Unleash(player, creature);
		}
	}
}
