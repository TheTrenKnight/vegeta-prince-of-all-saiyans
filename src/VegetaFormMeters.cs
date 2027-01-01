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

        // in hand / being played: true and nothing moves; in a pile: moved to your hand; else addNew (if any) While Vegeta is Gogeta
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

        // the scouter: a form has come and its card is still to be played
        internal static bool StillThere(Creature me, string meter)
        {
            Player player = me == null ? null : me.Player;
            if (player == null) { return false; }
            switch (meter)
            {
                case "Supremacy":
                    int stage = me.GetPowerAmount<VegetaSuperSaiyanPower>();
                    return stage < 3 && VegetaSupremacy.Stacks(me) >= VegetaSupremacy.NeededFor(stage + 1) && Waiting(player, IsLegendary);
                case "Pride":
                    int step = VegetaGodPride.Stage(me);
                    return step < 3 && VegetaGodPride.Stacks(me) >= VegetaGodPride.NeededFor(step + 1) && Waiting(player, IsGodCard);
                case "Blutz": return VegetaWaveChoice.Stacks(me) >= BlutzNeeded && Waiting(player, IsMutation);
                case "Destroyer": return Waiting(player, IsDestroyer);
                default: return Waiting(player, IsUltraEgo);
            }
        }

        private static bool Crossed(int before, int after, int gate) { return before < gate && after >= gate; }

        private static async Task NewForm(Player player, CardModel card)
        {
            PlayerCombatState pcs = player.PlayerCombatState;
            bool full = pcs != null && pcs.Hand != null && pcs.Hand.Cards != null && pcs.Hand.Cards.Count >= CardPile.MaxCardsInHand;
            CardPileAddResult added = await CardPileCmd.AddGeneratedCardToCombat(card, full ? PileType.Draw : PileType.Hand, player, full ? CardPilePosition.Top : CardPilePosition.Bottom);
            if (full) { VegetaPileCounts.Show(added); }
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
                int mastered = 0, there = 0;      // for the scouter's strip
                for (int gate = 2; gate <= 4; gate++)
                {
                    if (Crossed(now, next, gate) && stage < gate - 1) { legendary = true; there = gate - 1; }   // stage 1 at 2, stage 2 at 3, stage 3 at 4
                    if (Crossed(now, next, gate + 1)) { mastered = gate - 1; }
                }
                if (legendary)
                {
                    ICombatState fight = me.CombatState;
                    await Fetch(player, IsLegendary, delegate
                    {
                        return NewForm(player, fight.CreateCard<VegetaTheLegendarySuperSaiyan>(player));
                    });
                }
                VegetaMod.VegetaCode.Presentation.VegetaFormBar.Reached(me, mastered, there, "Supremacy");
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
            int mastered = 0, there = 0;      // for the scouter's strip
            for (int next = 1; next <= 3; next++)
            {
                if (Crossed(before, after, VegetaGodPride.NeededFor(next)) && stage < next) { step = true; there = next; }
                if (Crossed(before, after, VegetaGodPride.NeededFor(next) + 1)) { mastered = next; }
            }
            if (!step) { VegetaMod.VegetaCode.Presentation.VegetaFormBar.Reached(me, mastered, 0, "Pride"); return; }
            ICombatState fight = me.CombatState;
            await Fetch(owner, IsGodCard, delegate
            {
                return NewForm(owner, fight.CreateCard<VegetaSuperSaiyanGodTransform>(owner));
            });
            VegetaMod.VegetaCode.Presentation.VegetaFormBar.Reached(me, mastered, there, "Pride");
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
            VegetaGodPride.MasteryIcons(me);
        }

        // They also build while a copy without its 5 waits: one from the console, or left over after a fusion took his buffs.
        public static async Task WaveProgress(PlayerChoiceContext ctx, Player player, CardModel source, int add)
        {
            if (player == null || !(player.Character is VegetaMod.VegetaCode.Characters.Vegeta) || add <= 0) { return; }
            Creature me = player.Creature;
            if (me == null || me.HasPower<VegetaSuperSaiyan4Power>()) { return; }
            ICombatState fight = me.CombatState;
            if (fight == null && source != null) { fight = source.CombatState; }
            int before = VegetaWaveChoice.Stacks(me);
            PlayerCombatState pcs = player.PlayerCombatState;
            if (before >= BlutzNeeded && pcs != null && (In(pcs.Hand, IsMutation) != null || In(pcs.PlayPile, IsMutation) != null)) { return; }
            int after = Math.Min(before + add, BlutzNeeded);
            await VegetaWaveChoice.RaiseTo(ctx, me, source, before, after);
            if (after < BlutzNeeded || fight == null) { return; }
            await Fetch(player, IsMutation, delegate { return VegetaWaveChoice.ToHand(player, fight.CreateCard<VegetaArtificialMutation>(player)); });
            VegetaMod.VegetaCode.Presentation.VegetaFormBar.Reached(me, 0, 1, "Blutz");
        }

        public static Task FinalShineToHand(Player player, ICombatState fight)
        {
            return Fetch(player, c => c is VegetaFinalShineAttack, delegate { return CardPileCmd.AddGeneratedCardToCombat(fight.CreateCard<VegetaFinalShineAttack>(player), PileType.Hand, player, CardPilePosition.Bottom); });
        }

        public static Task EnergyRingsToHand(Player player, ICombatState fight)
        {
            return Fetch(player, c => c is VegetaEnergyRings, delegate { return CardPileCmd.AddGeneratedCardToCombat(fight.CreateCard<VegetaEnergyRings>(player), PileType.Hand, player, CardPilePosition.Bottom); });
        }

        // ... and for playing the card into God: his old God Ki and God Final Flash come back from any pile. Missing ones are made as before (VegetaGodPride.AddGodKi / AddGodFinalFlash)
        public static async Task GodCardsBack(Player player)
        {
            await Fetch(player, c => c is VegetaGodKi, null);
            await Fetch(player, c => c is VegetaGodFinalFlash, null);
        }

        public static bool MutationReady(Creature me) { return me == null || (!me.HasPower<VegetaSuperSaiyan4Power>() && VegetaWaveChoice.Stacks(me) >= BlutzNeeded); }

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
            VegetaMod.VegetaCode.Presentation.VegetaFormBar.Reached(creature, 0, 1, "Ego");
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
            VegetaMod.VegetaCode.Presentation.VegetaFormBar.Reached(creature, 0, 1, "Destroyer");
            await PowerCmd.Remove<VegetaDestroyerPower>(creature);
        }

        public static async Task UltraEgo(CardModel card, PlayerChoiceContext ctx, CardPlay play)
        {
            Creature me = card.Owner.Creature;
            await VegetaUltraEgoTriggerHelper.RemoveSaiyanTransformsForUltraEgo(me);
            await PowerCmd.Remove<VegetaUltraEgoPower>(me);
            await PowerCmd.Remove<VegetaUltraEgoDestroyerPower>(me);
            PowerModel ego = ModelDb.Power<VegetaUltraEgoPower>().ToMutable(0);
            await VegetaPowerCmd.Apply(ctx, ego, me, 1m, me, card);
            await VegetaUltraEgoHakaiAndArrival.UltraEgoHakai(card.Owner);
            VegetaFormVisuals.Refresh(me);
        }
    }
}
