using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using BaseLib.Extensions;
using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using VegetaMod.VegetaCode.Powers;
using VegetaMod.VegetaCode.Cards;
using VegetaMod.VegetaCode.Presentation;
using VegetaMod.VegetaCode.Forms;
using VegetaMod.VegetaCode.Ego;
using VegetaMod.VegetaCode.Monsters.Cell;

namespace VegetaMod.VegetaCode.Patches
{
	public static class VegetaPowerCode
	{
		private static readonly ConcurrentDictionary<string, string> Icons = new ConcurrentDictionary<string, string>();

		private static MethodInfo s_flash;

		public static void FlashPower(PowerModel power)
		{
			try
			{
				if (s_flash == null)
				{
					s_flash = VegetaGameInternals.PowerFlash;
				}
				if (s_flash != null && power != null)
				{
					s_flash.Invoke(power, null);
				}
			}
			catch (Exception __caught1) { VegetaMod.VegetaCode.Characters.VegetaLog.Caught(__caught1, "VegetaPowerCode");
			}
		}

		private static void Flash(PowerModel power)
		{
			FlashPower(power);
		}

		private static bool Mine(PowerModel power, Player player)
		{
			if (power.Owner != null)
			{
				return player == power.Owner.Player;
			}
			return false;
		}

		public static Task GoneAtMyTurnEnd(PowerModel power, PlayerChoiceContext ctx, CombatSide side, IEnumerable<Creature> participants)
		{
			return VegetaTurnEndFix.GoneAtMyTurnEnd(power, ctx, side, participants);
		}

		public static Task FadesAtMyTurnEnd(PowerModel power, PlayerChoiceContext ctx, CombatSide side, IEnumerable<Creature> participants)
		{
			return VegetaTurnEndFix.FadesAtMyTurnEnd(power, ctx, side, participants);
		}

		public static async Task GoneIfITookATurn(PowerModel power, PlayerChoiceContext ctx, CombatSide side, IEnumerable<Creature> participants)
		{
			if (side == power.Owner.Side && participants.Contains(power.Owner))
			{
				await PowerCmd.Remove(power);
			}
		}

		private static async Task MutationStrength(VegetaIAmTheHypePower p, Creature who, bool on)
		{
			if (!(p._damageBonus <= 0m))
			{
				await VegetaRunAndUiHooks.Str(who, on ? p._damageBonus : (-p._damageBonus), who, null, true);
				p._temporaryStrengthApplied = on;
			}
		}

		public static Task MutationBefore(PowerModel power, CardPlay play)
		{
			return VegetaEgoCards.MutationBefore(power, play);
		}

		public static async Task MutationAfter(PowerModel power, PlayerChoiceContext ctx, CardPlay play)
		{
			VegetaIAmTheHypePower p = (VegetaIAmTheHypePower)(object)power;
			if (p._nextAttackCard != null && play.Card == p._nextAttackCard)
			{
				Flash(power);
				if (p._temporaryStrengthApplied && p._damageBonus > 0m)
				{
					await VegetaRunAndUiHooks.StrCtx(ctx, power.Owner, -p._damageBonus, power.Owner, null, true);
					p._temporaryStrengthApplied = false;
				}
				await PowerCmd.Remove(power);
			}
		}

		public static async Task MutationRemoved(PowerModel power, Creature oldOwner)
		{
			VegetaIAmTheHypePower p = (VegetaIAmTheHypePower)(object)power;
			if (p._temporaryStrengthApplied)
			{
				await MutationStrength(p, oldOwner, false);
			}
		}

		private static int Copies(PowerModel power)
		{
			return Math.Max(1, power.Amount);
		}

		public static async Task ChamberEnergy(PowerModel power, Player player)
		{
			VegetaRoomOfSpiritAndTimePower p = (VegetaRoomOfSpiritAndTimePower)(object)power;
			if (Mine(power, player))
			{
				Flash(power);
				await PlayerCmd.GainEnergy(p._energyPerStack * (decimal)Copies(power), player);
				await PlayerCmd.GainStars(p._starsPerStack * (decimal)Copies(power), player);
			}
		}

		public static async Task ChamberDraw(PowerModel power, PlayerChoiceContext ctx, Player player)
		{
			VegetaRoomOfSpiritAndTimePower p = (VegetaRoomOfSpiritAndTimePower)(object)power;
			if (Mine(power, player))
			{
				Flash(power);
				await CardPileCmd.Draw(ctx, (decimal)(int)(p._drawPerStack * (decimal)Copies(power)), player, false);
				await PowerCmd.Remove(power);
			}
		}

		public static Task BlutzPowerCard(PowerModel power, PlayerChoiceContext ctx, CardPlay play)
		{
			return VegetaEgoPlating.EgoCardPlayed(power, ctx, play);
		}

		public static async Task BlutzPowerGone(PowerModel power, Creature oldOwner)
		{
			await PowerCmd.Remove<VegetaPowerOfEgoBonusPlatingPower>(oldOwner);
		}

		public static async Task TeammateAttack(PowerModel power, PlayerChoiceContext ctx, CardPlay play)
		{
			CardModel card = play.Card;
			Player mate = card.Owner;
			if ((int)card.Type == 1 && mate != power.Owner.Player && mate.Creature.IsAlive && power.Owner.IsAlive && mate.Creature.Side == power.Owner.Side)
			{
				Flash(power);
				await PlayerCmd.GainStars((decimal)power.Amount, power.Owner.Player);
			}
		}

		public static int ExtraSkillPlays(PowerModel power, CardModel card, Creature target, int plays)
		{
			return VegetaSkillDoubling.ExtraSkillPlays(power, card, target, plays);
		}

		public static async Task UsedUp(PowerModel power, CardModel card)
		{
			Flash(power);
			await PowerCmd.Remove(power);
		}

		public static Task MadTurn(PowerModel power, PlayerChoiceContext ctx, Player player)
		{
			return VegetaCardsHumblingZenkaiForm.HyperTurn(power, ctx, player);
		}

		public static Task AwakeningTurn(PowerModel power, PlayerChoiceContext ctx, Player player)
		{
			return VegetaCardsSadisticOverhandApe.MeVegetaTurn(power, ctx, player);
		}

		private static string Icon(PowerModel power, bool big)
		{
			string text = VegetaPoseEventAndVfxFixes.IconOverride(power, big);
			if (text != null)
			{
				return text;
			}
			string result = (big ? ImageHelper.GetImagePath("powers/strength_power.png") : ImageHelper.GetImagePath("atlases/power_atlas.sprites/strength_power.tres"));
			string id = ((AbstractModel)power).Id.Entry;
			if (string.IsNullOrEmpty(id))
			{
				return result;
			}
			string orAdd = Icons.GetOrAdd((big ? "B|" : "S|") + id, delegate
			{
				string file = BaseLib.Extensions.StringExtensions.RemovePrefix(id).ToLowerInvariant() + ".png";
				string text2 = (big ? VegetaBasics.BigPowerImagePath(file) : VegetaBasics.PowerImagePath(file));
				return (!ResourceLoader.Exists(text2, "")) ? "" : text2;
			});
			if (orAdd.Length <= 0)
			{
				return result;
			}
			return orAdd;
		}

		public static string PowerIcon(PowerModel power)
		{
			return Icon(power, false);
		}

		public static string PowerBigIcon(PowerModel power)
		{
			return Icon(power, true);
		}

		public static void SolarKamehamehaProgress(PowerModel power, int turns, int damage, int threshold)
		{
			VegetaCellBrood.SolarGauge(power, turns, damage, threshold);
		}

		public static void DiscProgress(PowerModel power, int target, int damage, int threshold)
		{
			VegetaCellBrood.BigBangGauge(power, target, damage, threshold);
		}

	}
}
