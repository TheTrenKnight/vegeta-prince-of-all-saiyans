using System;
using VegetaMod.VegetaCode.Compatibility;
using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using VegetaMod.VegetaCode.Cards.Token;

namespace VegetaMod.VegetaCode.Cards
{
    public static class VegetaRestorationRules
    {
        private static Player DeadTeammate(CardModel card)
        {
            Creature me = card.Owner.Creature;
            ICombatState fight = me == null ? null : me.CombatState;
            if (fight == null) { return null; }
            foreach (Player other in fight.Players)
            {
                if (other != null && other != card.Owner && other.Creature != null && other.Creature.IsDead) { return other; }
            }
            return null;
        }

        // replaces VegetaCardsTamagamiRestorationInterrogation.Restoration (same play, plus the deck restored after a revive)
        public static async Task Restoration(CardModel card, PlayerChoiceContext ctx, CardPlay play)
        {
            int energy = Math.Max(0, card.ResolveEnergyXValue());
            decimal heal = card.DynamicVars["HealPerEnergy"].BaseValue * energy;
            Creature me = card.Owner.Creature;
            Player fallen = DeadTeammate(card);
            if (fallen != null && card.CombatState != null)
            {
                CardModel healPick = card.CombatState.CreateCard<VegetaRestorationHeal>(card.Owner);
                healPick.DynamicVars["Heal"].BaseValue = heal;
                CardModel revivePick = card.CombatState.CreateCard<VegetaRestorationRevive>(card.Owner);
                CardModel picked = await CardSelectCmd.FromChooseACardScreen(ctx, new List<CardModel> { healPick, revivePick }, card.Owner, false);
                if (picked == revivePick)
                {
                    if (fallen.Creature == null || !fallen.Creature.IsDead) { fallen = DeadTeammate(card); }
                }
                VegetaMod.VegetaCode.Presentation.VegetaSupportPose.Restored(me, picked == revivePick && fallen != null ? fallen.Creature : null);
                if (picked == revivePick && fallen != null)
                {
                    Creature body = fallen.Creature;
                    decimal back = Math.Max(1m, Math.Floor(body.MaxHp * card.DynamicVars["RevivePercent"].BaseValue / 100m));
                    await CreatureCmd.Heal(body, back, true);
                    if (body.IsAlive) { RestoreDeck(fallen, card); }
                    return;
                }
            }
            if (heal > 0m && me != null && me.IsAlive) { await CreatureCmd.Heal(me, heal, true); }
        }

        private static void RestoreDeck(Player fallen, CardModel source)
        {
            try
            {
                PlayerCombatState pcs = fallen.PlayerCombatState;
                CombatState fight = source.CombatState as CombatState;
                if (pcs == null || fight == null || fallen.RunState == null) { return; }
                if (pcs.DrawPile.Cards.Count + pcs.Hand.Cards.Count + pcs.DiscardPile.Cards.Count > 0) { return; }   // still has cards
                VegetaBetaCompat.PopulateCombatState(fallen, fallen.RunState.Rng.Shuffle, fight);
                foreach (CardModel dealt in new List<CardModel>(pcs.DrawPile.Cards))
                {
                    if (dealt is VegetaMod.VegetaCode.Cards.Uncommon.VegetaPowerfulOverhandStrike) { VegetaCardsSadisticOverhandApe.OverhandCombatStart(dealt); }
                }
            }
            catch (Exception ex)
            {
                Godot.GD.PrintErr("[Vegeta] Restoration: deck not restored after the revive: " + ex.Message);
            }
        }
    }
}
