using System;
using System.Collections;
using System.Reflection;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using VegetaMod.VegetaCode.Characters;
using VegetaMod.VegetaCode.Helpers;
using VegetaMod.VegetaCode.Powers;
using VegetaMod.VegetaCode.Cards;

namespace VegetaMod.VegetaCode.Forms
{
	public static class VegetaTransformRules
	{
		public const string CardId = "VEGETAMOD-VEGETA_SUPER_VEGETA";

		private const string Attack = "res://Vegeta/Images/Charui/vegeta_combat_model_super_vegeta_attack_pose.png";

		private static bool s_sfx;

		public static bool IsSuperVegeta(Creature c)
		{
			try
			{
				return c != null && !c.IsDead && c.HasPower<VegetaSuperVegetaPower>();
			}
			catch (Exception __caught1) { VegetaMod.VegetaCode.Characters.VegetaLog.Caught(__caught1, "VegetaTransformRules");
				return false;
			}
		}

		public static string ModelPath(Creature c)
		{
			RegisterSfx();
			string text = VegetaBlueEvolvedVisuals.ModelPath(c);
			if (text != null)
			{
				return text;
			}
			if (IsSuperVegeta(c) && ResourceLoader.Exists("res://Vegeta/Images/Charui/vegeta_combat_model_super_vegeta.png", ""))
			{
				return "res://Vegeta/Images/Charui/vegeta_combat_model_super_vegeta.png";
			}
			return null;
		}

		public static string PlaybackId(string cardEntryId)
		{
			if (!string.Equals(cardEntryId, "VEGETAMOD-VEGETA_SUPER_VEGETA", StringComparison.OrdinalIgnoreCase))
			{
				return cardEntryId;
			}
			RegisterSfx();
			return "VEGETAMOD-VEGETA_THE_LEGENDARY_SUPER_SAIYAN";
		}

		private static void RegisterSfx()
		{
			if (s_sfx)
			{
				return;
			}
			s_sfx = true;
			try
			{
				IDictionary dictionary = VegetaCombatPresentation.SpecialSkillSfxOverrides;
				if (dictionary != null && dictionary.Contains("VEGETAMOD-VEGETA_THE_LEGENDARY_SUPER_SAIYAN") && !dictionary.Contains("VEGETAMOD-VEGETA_SUPER_VEGETA"))
				{
					dictionary["VEGETAMOD-VEGETA_SUPER_VEGETA"] = dictionary["VEGETAMOD-VEGETA_THE_LEGENDARY_SUPER_SAIYAN"];
				}
			}
			catch (Exception ex)
			{
				GD.PrintErr("[Vegeta] Super Vegeta transform sound skipped: " + ex.Message);
			}
		}

		public static async Task RemoveMajinAndSuperVegeta(Creature creature)
		{
			await PowerCmd.Remove<VegetaMajinPower>(creature);
			await PowerCmd.Remove<VegetaSuperVegetaPower>(creature);
		}

		public static async Task RemoveSsjAndSuperVegeta(Creature creature)
		{
			await PowerCmd.Remove<VegetaSuperSaiyanPower>(creature);
			await PowerCmd.Remove<VegetaSuperVegetaPower>(creature);
		}

		public static Task EndTransformationPlay(CardModel card, PlayerChoiceContext choiceContext, CardPlay cardPlay)
		{
			return VegetaEndAnyForm.Play(card, choiceContext, cardPlay);
		}

		public static Task GrantSupremacy(PlayerChoiceContext choiceContext, Player player, int amount, CardModel cardSource)
		{
			return VegetaSupremacy.GrantSupremacy(choiceContext, player, amount, cardSource);
		}

		public static bool SameFollowupCard(ModelId played, ModelId legendary)
		{
			if (played == legendary)
			{
				return true;
			}
			if (played != (ModelId)null)
			{
				return string.Equals(played.Entry, "VEGETAMOD-VEGETA_SUPER_VEGETA", StringComparison.OrdinalIgnoreCase);
			}
			return false;
		}

		public static async Task ChamberApply(PlayerChoiceContext choiceContext, PowerModel power, Creature target, decimal amount, Creature applier, CardModel cardSource, bool silent)
		{
			VegetaRoomOfSpiritAndTimePower fresh = power as VegetaRoomOfSpiritAndTimePower;
			VegetaRoomOfSpiritAndTimePower old = ((fresh != null && target != null) ? target.GetPower<VegetaRoomOfSpiritAndTimePower>() : null);
			if (old != null)
			{
				decimal energy = ((PowerModel)old).DynamicVars["Energy"].BaseValue + ((PowerModel)fresh).DynamicVars["Energy"].BaseValue;
				decimal stars = ((PowerModel)old).DynamicVars["Stars"].BaseValue + ((PowerModel)fresh).DynamicVars["Stars"].BaseValue;
				decimal draw = ((PowerModel)old).DynamicVars["Draw"].BaseValue + ((PowerModel)fresh).DynamicVars["Draw"].BaseValue;
				await PowerCmd.Remove((PowerModel)(object)old);
				fresh.Configure(energy, stars, draw);
			}
			await VegetaPowerCmd.Apply(choiceContext, power, target, amount, applier, cardSource, silent);
		}
	}
}
