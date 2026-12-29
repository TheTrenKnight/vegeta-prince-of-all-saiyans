using System;
using System.Reflection;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Combat.History.Entries;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using VegetaMod.VegetaCode.Characters;
using VegetaMod.VegetaCode.Powers;
using VegetaMod.VegetaCode.Cards;
using VegetaMod.VegetaCode.Forms;
using VegetaMod.VegetaCode.Patches;

namespace VegetaMod.VegetaCode.Presentation
{
	public static class VegetaPrideAndMutation
	{

		private const string FinalExplosionId = "VEGETAMOD-VEGETA_FINAL_EXPLOSION";

		private static void Flash(PowerModel power)
		{
			VegetaPowerCode.FlashPower(power);
		}

		private static Sprite2D ModelOf(Creature c, out NCreatureVisuals visuals)
		{
			NCombatRoom instance = NCombatRoom.Instance;
			NCreature val = ((instance != null) ? instance.GetCreatureNode(c) : null);
			visuals = ((val != null) ? val.Visuals : null);
			if (visuals == null)
			{
				return null;
			}
			return ((Node)visuals).GetNodeOrNull<Sprite2D>((NodePath)("StaticModel"));
		}

		public static void CardPlayed(Player player, CardPlay cardPlay)
		{
			VegetaVoiceLines.Note(player, cardPlay);
			VegetaTransformScene.CardPlayed(player, cardPlay);
			CardModel val = null;
			string text = null;
			try
			{
				val = ((cardPlay != null) ? cardPlay.Card : null);
				text = ((val != null && ((AbstractModel)val).Id != (ModelId)null) ? ((AbstractModel)val).Id.Entry : null);
			}
			catch (Exception __caught1) { VegetaMod.VegetaCode.Characters.VegetaLog.Caught(__caught1, "VegetaPrideAndMutation");
			}
			bool flag = string.Equals(text, "VEGETAMOD-VEGETA_FINAL_EXPLOSION", StringComparison.OrdinalIgnoreCase);
			bool flag2 = string.Equals(text, "VEGETAMOD-VEGETA_FINAL_FLASH", StringComparison.OrdinalIgnoreCase) || string.Equals(text, "VEGETAMOD-VEGETA_GOD_FINAL_FLASH", StringComparison.OrdinalIgnoreCase);
			if (!flag)
			{
				VegetaFxDirector.CardPlayed(player, cardPlay);
			}
			if (!flag && !flag2)
			{
				return;
			}
			try
			{
				if (player == null || player.Creature == null || val == null || val.Owner != player || !VegetaFxKit.IsVegeta(player.Creature))
				{
					return;
				}
				NCreatureVisuals visuals;
				Sprite2D val2 = ModelOf(player.Creature, out visuals);
				if (val2 != null)
				{
					if (flag)
					{
						VegetaFinalExplosionVfx.AuraTryPlay(val2, player.Creature, text);
					}
					VegetaFxKit.Play((Node)(object)visuals, "AttackSfx", VegetaCombatPresentation.ResolveAttackSfx(flag2 ? "VEGETAMOD-VEGETA_FINAL_FLASH" : text), -4f, true);
				}
			}
			catch (Exception __caught2) { VegetaMod.VegetaCode.Characters.VegetaLog.Caught(__caught2, "VegetaPrideAndMutation");
			}
		}

		public static Task PrideProgress(PlayerChoiceContext ctx, Player owner, CardModel sourceCard, int progressToAdd)
		{
			return VegetaGodPride.Gain(ctx, owner, sourceCard, progressToAdd);
		}

		public static Task<CardPileAddResult> AddArtificialMutation(CardModel card, PileType pile, Player player, CardPilePosition position)
		{
			return CardPileCmd.AddGeneratedCardToCombat(card, pile, player, (CardPilePosition)(((int)pile == 1) ? 2 : ((int)position)));
		}

		public static async Task BeerusTurnStart(PowerModel power, PlayerChoiceContext ctx, Player player)
		{
			if (power.Owner != null && player == power.Owner.Player)
			{
				VegetaBeerusWisdomPower wisdom = power as VegetaBeerusWisdomPower;
				int copies = ((wisdom == null) ? 1 : wisdom.PrideProgressAtTurnStart);
				Flash(power);
				await VegetaSaiyanPrideHandler.AddProgressAndResolve(ctx, player, null, copies);
				await CardPileCmd.Draw(ctx, (decimal)copies, player, false);
				await PowerCmd.Remove(power);
			}
		}
	}
}
