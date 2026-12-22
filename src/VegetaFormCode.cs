using System;
using System.Collections.Generic;
using System.Reflection;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using VegetaMod.VegetaCode.Cards.Token;
using VegetaMod.VegetaCode.Characters;
using VegetaMod.VegetaCode.Powers;
using VegetaMod.VegetaCode.Cards;
using VegetaMod.VegetaCode.Patches;

namespace VegetaMod.VegetaCode.Forms
{
	public static class VegetaFormCode
	{
		private static int StrengthOf(Creature c)
		{
			StrengthPower power = c.GetPower<StrengthPower>();
			if (power == null)
			{
				return 0;
			}
			return ((PowerModel)power).Amount;
		}

		private static int DexterityOf(Creature c)
		{
			DexterityPower power = c.GetPower<DexterityPower>();
			if (power == null)
			{
				return 0;
			}
			return ((PowerModel)power).Amount;
		}

		private static async Task Stats(Creature c, int str, int dex, CardModel source)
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

		private static bool Mine(PowerModel power, Player player)
		{
			if (power.Owner != null)
			{
				return player == power.Owner.Player;
			}
			return false;
		}

		public static void SsConfigure(VegetaSuperSaiyanPower p, int tier, bool kiDone)
		{
			VegetaFormRules.SsConfigure(p, tier, kiDone);
		}

		public static async Task SsApplied(PowerModel power, Creature target, decimal amount, Creature applier, CardModel source)
		{
			VegetaSuperSaiyanPower p = (VegetaSuperSaiyanPower)(object)power;
			int before = StrengthOf(target);
			await VegetaRunAndUiHooks.Str(target, p._strengthBonus, target, source, false);
			p._appliedStrengthBonus = StrengthOf(target) - before;
			before = DexterityOf(target);
			await VegetaRunAndUiHooks.Dex(target, p._dexterityBonus, target, source, false);
			p._appliedDexterityBonus = DexterityOf(target) - before;
		}

		public static Task SsUpkeep(PowerModel power, CombatSide side, IReadOnlyList<Creature> participants, ICombatState combat)
		{
			return VegetaFormUpkeep.Ss(power, side, participants, combat);
		}

		public static async Task SsKiExhaustion(PowerModel power, PlayerChoiceContext ctx, Player player)
		{
			VegetaSuperSaiyanPower p = (VegetaSuperSaiyanPower)(object)power;
			if (Mine(power, player) && p._tier == 3)
			{
				p._ss3ExhaustionStreak++;
				int leaks = Math.Min(p._ss3ExhaustionStreak, 2);
				ICombatState fight = ((player.Creature != null) ? player.Creature.CombatState : null);
				for (int i = 0; i < leaks; i++)
				{
					CardModel leak = (CardModel)(object)((fight != null) ? fight.CreateCard<VegetaKiExhaustion>(player) : power.CombatState.CreateCard<VegetaKiExhaustion>(player));
					await CardPileCmd.AddGeneratedCardToCombat(leak, PileType.Draw, player, CardPilePosition.Random);
				}
				await CardPileCmd.Draw(ctx, 1m, player, false);
			}
		}

		public static async Task SsRemoved(PowerModel power, Creature oldOwner)
		{
			VegetaSuperSaiyanPower p = (VegetaSuperSaiyanPower)(object)power;
			await VegetaFormRetrieval.StatBack(oldOwner, p._appliedStrengthBonus, typeof(StrengthPower));
			await VegetaFormRetrieval.StatBack(oldOwner, p._appliedDexterityBonus, typeof(DexterityPower));
			VegetaFormVisuals.Refresh(oldOwner);
		}

		public static Task MajinApplied(PowerModel power, Creature target, decimal amount, Creature applier, CardModel source)
		{
			VegetaMajinPower p = (VegetaMajinPower)(object)power;
			return MajinStats(target, p, source);
		}

		private static async Task MajinStats(Creature target, VegetaMajinPower p, CardModel source)
		{
			await VegetaRunAndUiHooks.Str(target, p._strengthBonus, target, source, false);
			if (p._dexterityBonus > 0)
			{
				await VegetaRunAndUiHooks.Dex(target, p._dexterityBonus, target, source, false);
			}
		}

		public static async Task MajinRemoved(PowerModel power, Creature oldOwner)
		{
			VegetaMajinPower p = (VegetaMajinPower)(object)power;
			await VegetaRunAndUiHooks.Str(oldOwner, -p._strengthBonus, oldOwner, null, false);
			if (p._dexterityBonus > 0)
			{
				await VegetaRunAndUiHooks.Dex(oldOwner, -p._dexterityBonus, oldOwner, null, false);
			}
			VegetaFormVisuals.Refresh(oldOwner);
		}

		public static Task MajinTurnEnd(PowerModel power, PlayerChoiceContext ctx, CombatSide side, IEnumerable<Creature> participants)
		{
			return VegetaFormRules.MajinTurnEnd(power, ctx, side, participants);
		}

		public static Task GodApplied(PowerModel power, Creature target, decimal amount, Creature applier, CardModel source)
		{
			return VegetaGodPride.GodApplied(power, target, amount, applier, source);
		}

		public static Task GodRemoved(PowerModel power, Creature oldOwner)
		{
			return VegetaGodPride.GodRemoved(power, oldOwner);
		}

		public static bool GodDiscount(PowerModel power, CardModel card, decimal cost, out decimal newCost)
		{
			return VegetaGodEnergy.NoDiscount(power, card, cost, out newCost);
		}

		public static Task BlueApplied(PowerModel power, Creature target, decimal amount, Creature applier, CardModel source)
		{
			return VegetaGodPride.BlueApplied(power, target, amount, applier, source);
		}

		public static Task BlueRemoved(PowerModel power, Creature oldOwner)
		{
			return VegetaGodPride.BlueRemoved(power, oldOwner);
		}

		public static Task BlueKi(PowerModel power, PlayerChoiceContext ctx, Player player)
		{
			return VegetaGodPride.Upkeep(power, ctx, player);
		}

		public static Task Ss4Applied(PowerModel power, Creature target, decimal amount, Creature applier, CardModel source)
		{
			return Stats(target, 8, 4, source);
		}

		public static async Task Ss4Removed(PowerModel power, Creature oldOwner)
		{
			await Stats(oldOwner, -8, -4, null);
			VegetaFormVisuals.Refresh(oldOwner);
		}

		public static Task Ss4Blutz(PowerModel power, PlayerChoiceContext ctx, Player player)
		{
			return VegetaSuperSaiyan4Turn.Ss4Turn(power, ctx, player);
		}

		public static async Task ClearUltraEgo(Creature c)
		{
			await PowerCmd.Remove<VegetaUltraEgoPower>(c);
			await PowerCmd.Remove<VegetaUltraEgoDestroyerPower>(c);
		}

		public static Task ClearSaiyanForms(Creature c)
		{
			return VegetaBlueEvolvedRules.ClearSaiyanForms(c);
		}

		public static async Task ClearAllForms(Creature c)
		{
			await ClearUltraEgo(c);
			await ClearSaiyanForms(c);
		}
	}
}
