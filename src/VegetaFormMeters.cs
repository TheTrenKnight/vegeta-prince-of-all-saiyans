using System;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using VegetaMod.VegetaCode.Cards.Ancient;
using VegetaMod.VegetaCode.Cards.Basic;
using VegetaMod.VegetaCode.Cards.Common;
using VegetaMod.VegetaCode.Cards.Rare;
using VegetaMod.VegetaCode.Cards.Token;
using VegetaMod.VegetaCode.Cards.Uncommon;
using VegetaMod.VegetaCode.Characters;
using VegetaMod.VegetaCode.Helpers;
using VegetaMod.VegetaCode.Powers;
using VegetaMod.VegetaCode.Cards;
using VegetaMod.VegetaCode.Patches;

namespace VegetaMod.VegetaCode.Forms
{
    // Transformation cards come back at every breakpoint.
    public static class VegetaFormMeters
    {
        public const int BlutzNeeded = 5;

        // ------------------------------------------------------------ the fetch
        private static CardModel In(CardPile pile, Func<CardModel, bool> isIt)
        {
            return pile == null || pile.Cards == null ? null : pile.Cards.FirstOrDefault(isIt);
        }

        // in hand / being played: true and nothing moves; in a pile: moved to your hand; else addNew (if any). While Vegeta is Gogeta
        // nothing comes: his cards are set aside and Gogeta's deck is Gogeta's only.
        private static async Task<bool> Fetch(Player player, Func<CardModel, bool> isIt, Func<Task> addNew)
        {
            PlayerCombatState pcs = player == null ? null : player.PlayerCombatState;
            if (pcs == null) { return false; }
            if (player.Creature != null && player.Creature.Powers.Any(p => (p is VegetaGogetaPower || p is VegetaVegitoPower))) { return true; }
            if (In(pcs.Hand, isIt) != null || In(pcs.PlayPile, isIt) != null) { return true; }
            CardModel found = In(pcs.DiscardPile, isIt) ?? In(pcs.DrawPile, isIt) ?? In(pcs.ExhaustPile, isIt);
            if (found != null)
            {
                bool full = pcs.Hand != null && pcs.Hand.Cards != null && pcs.Hand.Cards.Count >= CardPile.MaxCardsInHand;
                await CardPileCmd.Add(found, full ? PileType.Draw : PileType.Hand, full ? CardPilePosition.Top : CardPilePosition.Bottom, null, false);
                return true;
            }
            if (addNew == null) { return false; }
            await addNew();
            return true;
        }

        // the card waits in your hand, draw or discard pile (or is being played); the exhaust pile doesn't count
        private static bool Waiting(Player player, Func<CardModel, bool> isIt)
        {
            PlayerCombatState pcs = player == null ? null : player.PlayerCombatState;
            if (pcs == null) { return false; }
            return In(pcs.Hand, isIt) != null || In(pcs.PlayPile, isIt) != null || In(pcs.DrawPile, isIt) != null || In(pcs.DiscardPile, isIt) != null;
        }

        private static bool Crossed(int before, int after, int gate) { return before < gate && after >= gate; }

        private static Task NewForm(Player player, CardModel card)
        {
            PlayerCombatState pcs = player.PlayerCombatState;
            bool full = pcs != null && pcs.Hand != null && pcs.Hand.Cards != null && pcs.Hand.Cards.Count >= CardPile.MaxCardsInHand;
            return CardPileCmd.AddGeneratedCardToCombat(card, full ? PileType.Draw : PileType.Hand, player, full ? CardPilePosition.Top : CardPilePosition.Bottom);
        }

        private static bool IsLegendary(CardModel c) { return c is VegetaTheLegendarySuperSaiyan; }
        private static bool IsSuperVegeta(CardModel c) { return c is VegetaSuperVegeta; }
        private static bool IsGodCard(CardModel c) { return c is VegetaSuperSaiyanGodTransform; }
        private static bool IsMutation(CardModel c) { return c is VegetaArtificialMutation; }
        private static bool IsUltraEgo(CardModel c) { return c is VegetaUltraEgo; }
        private static bool IsDestroyer(CardModel c) { return c is VegetaUltraEgoDestroyer; }

        // ------------------------------------------------------------ Saiyan Supremacy (replaces VegetaSupremacyPeaks.GrantSupremacy)
        public static async Task GrantSupremacy(PlayerChoiceContext choiceContext, Player player, int amount, CardModel cardSource)
        {
            if (player == null || amount <= 0 || !CombatManager.Instance.IsInProgress) { return; }
            Creature me = player.Creature;
            if (me == null) { return; }
            int now = VegetaSupremacy.Stacks(me);
            int next = now + amount;
            await VegetaSupremacy.Rebuild(choiceContext, me, next, cardSource);
            if (me.CombatState != null)
            {
                int stage = me.GetPowerAmount<VegetaSuperSaiyanPower>();
                bool legendary = false;
                for (int gate = 2; gate <= 4; gate++)
                {
                    if (Crossed(now, next, gate) && stage < gate - 1) { legendary = true; }   // stage 1 at 2, stage 2 at 3, stage 3 at 4
                }
                if (legendary)
                {
                    ICombatState fight = me.CombatState;
                    await Fetch(player, IsLegendary, delegate
                    {
                        return NewForm(player, fight.CreateCard<VegetaTheLegendarySuperSaiyan>(player));
                    });
                }
                if (Crossed(now, next, VegetaSupremacy.SuperVegetaCost) && !me.HasPower<VegetaSuperVegetaPower>())
                {
                    await Fetch(player, IsSuperVegeta, null);
                }
            }
            VegetaSupremacy.MasteryIcon(me);
        }

        // ------------------------------------------------------------ Saiyan Pride
        private static async Task PrideGates(Player owner, Creature me, int before, int after)
        {
            if (me.CombatState == null || !(owner.Character is VegetaMod.VegetaCode.Characters.Vegeta)) { return; }
            int stage = VegetaGodPride.Stage(me);
            bool step = false;
            for (int next = 1; next <= 3; next++)
            {
                if (Crossed(before, after, VegetaGodPride.NeededFor(next)) && stage < next) { step = true; }
            }
            if (!step) { return; }
            ICombatState fight = me.CombatState;
            await Fetch(owner, IsGodCard, delegate
            {
                return NewForm(owner, fight.CreateCard<VegetaSuperSaiyanGodTransform>(owner));
            });
        }

        // replaces VegetaGodPride.Gain
        public static async Task Gain(PlayerChoiceContext ctx, Player owner, CardModel sourceCard, int amount)
        {
            Creature me = owner != null ? owner.Creature : null;
            if (me == null || amount <= 0 || !CombatManager.Instance.IsInProgress) { return; }
            int before = VegetaGodPride.Stacks(me);
            await VegetaPowerCmd.Apply<VegetaSaiyanPridePower>(ctx, me, (decimal)amount, me, sourceCard, false);
            await PrideGates(owner, me, before, VegetaGodPride.Stacks(me));
            try
            {
                VegetaGodPride.MasteryIcons(me);
            }
            catch (Exception __caught1) { VegetaMod.VegetaCode.Characters.VegetaLog.Caught(__caught1, "VegetaFormMeters");
            }
        }

        // replaces VegetaCoop.GainPride (Ki-spent hooks have no choice context)
        public static async Task GainPride(Player owner, int amount)
        {
            Creature me = owner.Creature;
            if (me == null || amount <= 0) { return; }
            int before = VegetaGodPride.Stacks(me);
            await VegetaPowerCmd.Apply<VegetaSaiyanPridePower>(me, (decimal)amount, me, null, false);
            await PrideGates(owner, me, before, VegetaGodPride.Stacks(me));
        }

        // ------------------------------------------------------------ Blutz Wave Energy (replaces VegetaBlutzWaveProgress.WaveProgress)
        public static async Task WaveProgress(PlayerChoiceContext ctx, Player player, CardModel source, int add)
        {
            if (player == null || !(player.Character is VegetaMod.VegetaCode.Characters.Vegeta) || add <= 0) { return; }
            Creature me = player.Creature;
            if (me == null || me.HasPower<VegetaSuperSaiyan4Power>() || VegetaStartup.ArtificialMutationWaiting(player)) { return; }
            ICombatState fight = me.CombatState;
            if (fight == null && source != null) { fight = source.CombatState; }
            int before = VegetaWaveChoice.Stacks(me);
            int after = before + add;
            if (after < BlutzNeeded || fight == null)
            {
                await VegetaWaveChoice.RaiseTo(ctx, me, source, before, Math.Min(after, BlutzNeeded));
                return;
            }
            await PowerCmd.Remove<VegetaBlutzWaveEnergyPower>(me);
            await Fetch(player, IsMutation, delegate { return VegetaWaveChoice.ToHand(player, fight.CreateCard<VegetaArtificialMutation>(player)); });
        }

        // ------------------------------------------------------------ Ego meter (replaces VegetaEgoPower.IsMeterDone / Awaken)
        // Gogeta gains no Ego: the meter counts as done while he is fused, so GainEgo (its only caller) adds nothing from any
        // source, and the game's purple Ego icon no longer flashes over him on every hit.
        // Fusing already clears Vegeta's Ego with his other buffs. Checked by name, like Fetch.
        public static bool IsMeterDone(Player player, Creature creature)
        {
            if (creature.Powers.Any(p => (p is VegetaGogetaPower || p is VegetaVegitoPower))) { return true; }
            if (creature.HasPower<VegetaUltraEgoPower>() || creature.HasPower<VegetaUltraEgoDestroyerPower>()) { return true; }
            return Waiting(player, IsUltraEgo);
        }

        public static async Task Awaken(Player player, Creature creature)
        {
            ICombatState fight = creature.CombatState;
            await Fetch(player, IsUltraEgo, delegate
            {
                return NewForm(player, fight.CreateCard<VegetaUltraEgo>(player));
            });
            await PowerCmd.Remove<VegetaInsightUltraEgoPower>(creature);
            await PowerCmd.Remove<VegetaEgoPower>(creature);
        }

        // ------------------------------------------------------------ Destroyer meter (replaces VegetaDestroyerPower.IsDone / Unleash)
        public static bool IsDone(Player player, Creature creature)
        {
            if (creature.HasPower<VegetaUltraEgoDestroyerPower>()) { return true; }
            return Waiting(player, IsDestroyer);
        }

        public static async Task Unleash(Player player, Creature creature)
        {
            ICombatState fight = creature.CombatState;
            await Fetch(player, IsDestroyer, delegate
            {
                return NewForm(player, fight.CreateCard<VegetaUltraEgoDestroyer>(player));
            });
            await PowerCmd.Remove<VegetaDestroyerPower>(creature);
        }

        // ------------------------------------------------------------ the Ultra Ego card (replaces VegetaFormPlays.UltraEgo)
        // the same steps; the Destroyer card handed over with the Hakai entrance is your existing one if you have one anywhere
        public static async Task UltraEgo(CardModel card, PlayerChoiceContext ctx, CardPlay play)
        {
            Creature me = card.Owner.Creature;
            await VegetaUltraEgoTriggerHelper.RemoveSaiyanTransformsForUltraEgo(me);
            await PowerCmd.Remove<VegetaUltraEgoPower>(me);
            await PowerCmd.Remove<VegetaUltraEgoDestroyerPower>(me);
            PowerModel ego = ModelDb.Power<VegetaUltraEgoPower>().ToMutable(0);
            await VegetaPowerCmd.Apply(ctx, ego, me, 1m, me, card);
            PlayerCombatState pcs = card.Owner.PlayerCombatState;
            CardModel destroyer = pcs == null ? null
                : In(pcs.Hand, IsDestroyer) ?? In(pcs.DiscardPile, IsDestroyer) ?? In(pcs.DrawPile, IsDestroyer) ?? In(pcs.ExhaustPile, IsDestroyer);
            if (destroyer == null) { destroyer = card.CombatState.CreateCard<VegetaUltraEgoDestroyer>(card.Owner); }
            await VegetaUltraEgoHakaiAndArrival.UltraEgoHakai(destroyer, PileType.Hand, card.Owner, CardPilePosition.Bottom);
            VegetaFormVisuals.Refresh(me);
        }
    }
}
