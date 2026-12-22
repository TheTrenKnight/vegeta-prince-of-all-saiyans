using System;
using System.Collections.Concurrent;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using BaseLib.Extensions;
using Godot;
using MegaCrit.Sts2.Core.Assets;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.ValueProps;
using VegetaMod.VegetaCode.Cards.Ancient;
using VegetaMod.VegetaCode.Cards.Token;
using VegetaMod.VegetaCode.Characters;
using VegetaMod.VegetaCode.Ego;
using VegetaMod.VegetaCode.Powers;
using VegetaMod.VegetaCode.Relics;
using VegetaMod.VegetaCode.Cards;
using VegetaMod.VegetaCode.Presentation;
using VegetaMod.VegetaCode.Patches;

namespace VegetaMod.VegetaCode.Relics
{
	public static class VegetaRelicCode
	{
		private const string KiIcon = "res://images/packed/sprite_fonts/vegeta_star_icon.png";

		private static readonly ConcurrentDictionary<string, string> Icons = new ConcurrentDictionary<string, string>();

		private static void Flash(RelicModel relic)
		{
			try
			{
				if (relic != null) { relic.Flash(); }
			}
			catch (Exception __caught1) { VegetaMod.VegetaCode.Characters.VegetaLog.Caught(__caught1, "VegetaRelicCode");
			}
		}

		private static bool IsVegeta(Player p)
		{
			if (p != null)
			{
				return p.Character is VegetaMod.VegetaCode.Characters.Vegeta;
			}
			return false;
		}

		public static object KiTip()
		{
			Texture2D val = (ResourceLoader.Exists("res://images/packed/sprite_fonts/vegeta_star_icon.png", "") ? PreloadManager.Cache.GetTexture2D("res://images/packed/sprite_fonts/vegeta_star_icon.png") : null);
			return (object)new HoverTip(new LocString("static_hover_tips", "VEGETA_RELIC_KI_KEYWORD.title"), new LocString("static_hover_tips", "VEGETA_RELIC_KI_KEYWORD.description"), val);
		}

		public static async Task Hurt(RelicModel relic, PlayerChoiceContext ctx, Creature target, DamageResult result, ValueProp props, Creature dealer, CardModel source)
		{
			VegetaSaiyanScouter s = (VegetaSaiyanScouter)(object)relic;
			Creature me = ((relic.Owner != null) ? relic.Owner.Creature : null);
			if (me != null && target == me && CombatManager.Instance.IsInProgress && target.CombatState != null && result != null && result.UnblockedDamage > 0 && dealer != null && dealer.Side != target.Side)
			{
				Flash(relic);
				await PlayerCmd.GainStars(s.KiOnEnemyDamage, relic.Owner);
			}
		}

		public static async Task CardPlayed(RelicModel relic, PlayerChoiceContext ctx, CardPlay play)
		{
			VegetaSaiyanScouter s = (VegetaSaiyanScouter)(object)relic;
			CardModel card = play.Card;
			Player owner = card.Owner;
			// The Legendary Super Saiyan follow-up and Blutz Wave Energy from Ego cards moved to VegetaCoreHooks; the Scouter keeps
			// its own effect: +1 Ki per Strike
			if (IsVegeta(owner) && VegetaSaiyanScouter.ResolveScouter(owner) == s)
			{
				if (card.Tags.Contains((CardTag)1))
				{
					Flash(relic);
					await PlayerCmd.GainStars(1m, owner);
				}
			}
		}

		public static Task RoomEntered(RelicModel relic, AbstractRoom room)
		{
			VegetaSaiyanScouter vegetaSaiyanScouter = (VegetaSaiyanScouter)(object)relic;
			if (room is CombatRoom)
			{
				if (IsVegeta(relic.Owner))
				{
					vegetaSaiyanScouter._pendingOpeningCombatKi = true;
				}
			}
			return Task.CompletedTask;
		}

		public static async Task TurnStart(RelicModel relic, PlayerChoiceContext ctx, Player player)
		{
			VegetaSaiyanScouter s = (VegetaSaiyanScouter)(object)relic;
			if (!IsVegeta(player) || VegetaSaiyanScouter.ResolveScouter(player) != s)
			{
				return;
			}
			// turn 1's transformation-card retrieval and the Ultra Ego turn tracking moved to VegetaCoreHooks; the Scouter keeps its
			// opening Ki
			if (s._pendingOpeningCombatKi)
			{
				s._pendingOpeningCombatKi = false;
				if (s.OpeningCombatKiBonus > 0m)
				{
					await PlayerCmd.GainStars(s.OpeningCombatKiBonus, player);
				}
			}
		}

		public static async Task CombatEnd(RelicModel relic, CombatRoom room)
		{
			VegetaSaiyanScouter s = (VegetaSaiyanScouter)(object)relic;
			await AfterFightHeal(relic);
			s._pendingOpeningCombatKi = false;
			relic.Status = (RelicStatus)0;
		}

		public static Task AfterFightHeal(RelicModel relic)
		{
			return VegetaSaiyanGrowth.AfterFightHeal(relic);
		}

		public static async Task PedigreeObtained(RelicModel relic)
		{
			RelicModel old = relic.Owner.GetRelicById(((AbstractModel)ModelDb.Relic<VegetaSaiyanScouter>()).Id);
			if (old != null && old != relic)
			{
				VegetaMod.VegetaCode.Gravity.VegetaGravityRoom.CarryOver(old, relic);
				await RelicCmd.Remove(old);
			}
		}

		public static async Task PedigreeCardPlayed(Task scouterPart, RelicModel relic, CardPlay play)
		{
			await scouterPart;
			CardModel card = play.Card;
			if (card.Owner == relic.Owner && card.Tags.Contains((CardTag)1))
			{
				Flash(relic);
				await PlayerCmd.GainStars(1m, relic.Owner);
			}
		}

		public static async Task MedicalMachine(RelicModel relic, AbstractRoom room)
		{
			Creature me = ((relic.Owner != null) ? relic.Owner.Creature : null);
			if (room is RestSiteRoom && me != null && me.CurrentHp < me.MaxHp)
			{
				Flash(relic);
				await VegetaHealingPodVfx.PodHeal(me, 6m, true);
			}
		}

		public static async Task AttackBall(RelicModel relic, PlayerChoiceContext ctx, CardPlay play)
		{
			VegetaAttackBall ball = (VegetaAttackBall)(object)relic;
			CardModel card = play.Card;
			if (!ball._triggeredThisCombat && card.Owner == relic.Owner && (int)card.Type == 1)
			{
				ball._triggeredThisCombat = true;
				relic.Status = (RelicStatus)1;
				Flash(relic);
				await CardPileCmd.Draw(ctx, 2m, relic.Owner, false);
			}
		}

		private static string Icon(RelicModel relic, string suffix, bool big)
		{
			string imagePath = ImageHelper.GetImagePath("relics/burning_blood.png");
			string id = ((AbstractModel)relic).Id.Entry;
			if (string.IsNullOrEmpty(id))
			{
				return imagePath;
			}
			string orAdd = Icons.GetOrAdd((big ? "B|" : "S|") + suffix + "|" + id, delegate
			{
				string file = BaseLib.Extensions.StringExtensions.RemovePrefix(id).ToLowerInvariant() + suffix;
				string text = (big ? VegetaBasics.BigRelicImagePath(file) : VegetaBasics.RelicImagePath(file));
				return (!ResourceLoader.Exists(text, "")) ? "" : text;
			});
			if (orAdd.Length <= 0)
			{
				return imagePath;
			}
			return orAdd;
		}

		public static string RelicIcon(RelicModel relic)
		{
			return Icon(relic, ".png", false);
		}

		public static string RelicOutline(RelicModel relic)
		{
			return Icon(relic, "_outline.png", false);
		}

		public static string RelicBigIcon(RelicModel relic)
		{
			return Icon(relic, ".png", true);
		}
	}
}
