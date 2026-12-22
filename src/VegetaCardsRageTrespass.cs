using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using VegetaMod.VegetaCode.Cards.Rare;
using VegetaMod.VegetaCode.Cards.Ancient;
using VegetaMod.VegetaCode.Cards.Basic;
using VegetaMod.VegetaCode.Cards.Common;
using VegetaMod.VegetaCode.Cards.Token;
using VegetaMod.VegetaCode.Cards.Uncommon;
using VegetaMod.VegetaCode.Helpers;
using VegetaMod.VegetaCode.Compatibility;

namespace VegetaMod.VegetaCode.Cards
{
    public static class VegetaCardsRageTrespass
    {
        public static Task Rage(CardModel card, PlayerChoiceContext ctx, CardPlay play)
        {
            Player owner = card.Owner;
            PlayerCombatState state = owner == null ? null : owner.PlayerCombatState;
            CardPile hand = state == null ? null : state.Hand;
            if (hand == null || hand.Cards == null) { return Task.CompletedTask; }
            CardModel playing = play == null ? null : play.Card;
            foreach (CardModel c in hand.Cards.ToList())
            {
                if (c == null || c == card || c == playing || c.Pile == null || c.Pile.Type != PileType.Hand || !c.IsUpgradable) { continue; }
                try
                {
                    VegetaBetaCompat.UpgradeInternal(c);
                    c.FinalizeUpgradeInternal();
                }
                catch (Exception ex)
                {
                    GD.PrintErr("[Vegeta] Power Through Rage failed to upgrade card '" + ((object)c.Id == null ? "UNKNOWN" : (c.Id.Entry ?? "UNKNOWN")) + "': " + ex.Message);
                }
            }
            return Task.CompletedTask;
        }

        // ---------------- Trespass into the Domain of the Gods!
        public static async Task Trespass(CardModel card, PlayerChoiceContext ctx, CardPlay play)
        {
            Creature me = card.Owner.Creature;
            int plating = me == null ? 0 : Math.Max(0, me.CurrentHp) / 10;
            if (plating > 0 && me.CombatState != null)
            {
                foreach (Player other in me.CombatState.Players.ToList())
                {
                    if (other == null || other == card.Owner || other.Creature == null || !other.Creature.IsAlive) { continue; }
                    await VegetaPowerCmd.Apply<PlatingPower>(ctx, other.Creature, (decimal)plating, me, card, false);
                }
            }
            await PlayerCmd.GainEnergy(card.DynamicVars.Energy.BaseValue, card.Owner);
        }
    }
}
