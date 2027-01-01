using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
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
using VegetaMod.VegetaCode.Cards.Common;
using VegetaMod.VegetaCode.Cards.Event;
using VegetaMod.VegetaCode.Cards.Token;
using VegetaMod.VegetaCode.Cards.Uncommon;
using VegetaMod.VegetaCode.Characters;
using VegetaMod.VegetaCode.Helpers;
using VegetaMod.VegetaCode.Powers;
using VegetaMod.VegetaCode.Relics;
using VegetaMod.VegetaCode.Cards.Basic;
using VegetaMod.VegetaCode.Cards;
using VegetaMod.VegetaCode.Patches;

namespace VegetaMod.VegetaCode.Forms
{
    public static class VegetaFormRules
    {
        private sealed class Seen { public object Combat; }
        private static readonly ConditionalWeakTable<Creature, Seen> s_rings = new ConditionalWeakTable<Creature, Seen>();
        private static readonly ConditionalWeakTable<Creature, Seen> s_vigor = new ConditionalWeakTable<Creature, Seen>();

        public const int Ss3Vigor = 5;

        // true the first time this creature passes this check in this combat (one table per reward)
        private static bool FirstInCombat(ConditionalWeakTable<Creature, Seen> table, Creature me)
        {
            if (me == null || me.CombatState == null) { return false; }
            Seen seen = table.GetOrCreateValue(me);
            if (seen.Combat == (object)me.CombatState) { return false; }
            seen.Combat = me.CombatState;
            return true;
        }

        // an effect plays the card, not the player; the extra play of a Duplicator is not free
        internal static bool FreePlay(CardPlay play) { return play != null && play.IsAutoPlay && play.PlayIndex == 0; }

        public static async Task LegendarySuperSaiyan(CardModel card, PlayerChoiceContext ctx, CardPlay play)
        {
            Creature me = card.Owner == null ? null : card.Owner.Creature;
            if (me == null) { return; }
            VegetaSuperSaiyanPower stage = me.GetPower<VegetaSuperSaiyanPower>();
            if (FreePlay(play) ? stage != null && stage.Amount >= 3 : !VegetaSupremacy.LegendaryReady(card, true)) { return; }
            int now = 0;
            bool kiGiven = false;
            if (stage != null)
            {
                now = stage.Amount;
                kiGiven = stage.FirstAttackBonusKiGrantedThisTurn;
            }
            await VegetaUltraEgoTriggerHelper.RemoveAllTransformPowers(me);
            int next = Math.Min(now + 1, 3);
            await PowerCmd.Remove<VegetaSuperSaiyanPower>(me);
            VegetaSuperSaiyanPower raised = (VegetaSuperSaiyanPower)ModelDb.Power<VegetaSuperSaiyanPower>().ToMutable(0);
            raised.ConfigureTier(next, kiGiven);
            await VegetaPowerCmd.Apply(ctx, raised, me, (decimal)next, me, card, false);
            VegetaFormVisuals.Refresh(me);
            if (next == 2 && FirstInCombat(s_rings, me))
            {
                await VegetaFormMeters.EnergyRingsToHand(card.Owner, card.CombatState);
            }
            if (next == 3 && FirstInCombat(s_vigor, me))
            {
                await VegetaPowerCmd.Apply<VigorPower>(ctx, me, (decimal)Ss3Vigor, me, card, false);
            }
            VegetaSaiyanScouter.MarkPendingSuperSaiyanTransformFollowup(card.Owner);
        }

        public static Task GodAfterApplied(VegetaSuperSaiyanGodPower self, Creature applier, CardModel cardSource)
        {
            if (cardSource == null)
            {
                VegetaFormVisuals.Refresh(self.Owner);
                return Task.CompletedTask;
            }
            return VegetaGodFormApplied.GodFormApplied(self);
        }

        public static Task BlueAfterApplied(VegetaSuperSaiyanBluePower self, Creature applier, CardModel cardSource)
        {
            if (cardSource == null)
            {
                VegetaFormVisuals.Refresh(self.Owner);
                return Task.CompletedTask;
            }
            return VegetaGodFormApplied.GodFormApplied(self);
        }

        // God Final Flash has Retain, normal and upgraded
        public static IEnumerable<CardKeyword> GodFinalFlashKeywords(CardModel card)
        {
            return new CardKeyword[] { CardKeyword.Retain };
        }

        // Super Saiyan 4's Blutz cards (forward of VegetaSs4Blutz.IsBlutzCard): the four cards that give Blutz Wave Energy.
        public static bool IsBlutzCard(CardModel card)
        {
            return card is VegetaDiveKick || card is VegetaBidingRage || card is VegetaSupermassiveUppercut || card is VegetaPowerBall;
        }

        // Best Buddies! / Saiyan Speech / Bestow Ki target one teammate of your choosing.
        private static Player Chosen(CardModel card, CardPlay play)
        {
            Creature t = play == null ? null : play.Target;
            if (t == null || !t.IsAlive || t.Player == null || t.Player == card.Owner) { return null; }
            return t.Player;
        }

        private static bool IsVegeta(Player p)
        {
            return p != null && p.Character is VegetaMod.VegetaCode.Characters.Vegeta;
        }

        public static async Task BestBuddies(CardModel card, PlayerChoiceContext ctx, CardPlay play)
        {
            Player mate = Chosen(card, play);
            if (mate == null) { return; }
            await CreatureCmd.Heal(mate.Creature, card.DynamicVars["Heal"].BaseValue, true);
            if (IsVegeta(mate)) { await VegetaSaiyanSupremacyPower.TryGrantSupremacyAsync(ctx, mate, card.DynamicVars["Supremacy"].IntValue, card); }
        }

        public static async Task Speech(CardModel card, PlayerChoiceContext ctx, CardPlay play)
        {
            Player mate = Chosen(card, play);
            if (mate == null) { return; }
            Creature me = card.Owner.Creature;
            await VegetaPowerCmd.Apply<StrengthPower>(ctx, mate.Creature, card.DynamicVars["Strength"].BaseValue, me, card, false);
            await VegetaPowerCmd.Apply<DexterityPower>(ctx, mate.Creature, card.DynamicVars["Dexterity"].BaseValue, me, card, false);
            if (IsVegeta(mate)) { await VegetaSaiyanSupremacyPower.TryGrantSupremacyAsync(ctx, mate, card.DynamicVars["Supremacy"].IntValue, card); }
        }

        public static async Task Bestow(CardModel card, PlayerChoiceContext ctx, CardPlay play)
        {
            Player mate = Chosen(card, play);
            if (mate == null) { return; }
            await PlayerCmd.GainEnergy(1m, mate);
            if (IsVegeta(mate)) { await VegetaSaiyanSupremacyPower.TryGrantSupremacyAsync(ctx, mate, card.DynamicVars["SupremacyGain"].IntValue, card); }
        }

        // Majin without Kaio-ken's HP drain.
        public static async Task MajinForm(CardModel card, PlayerChoiceContext ctx, CardPlay play)
        {
            Creature me = card.Owner == null ? null : card.Owner.Creature;
            if (me == null) { return; }
            await VegetaUltraEgoTriggerHelper.RemoveUltraEgoForms(me);
            await PowerCmd.Remove<VegetaSuperSaiyanBluePower>(me);
            await PowerCmd.Remove<VegetaSuperSaiyanGodPower>(me);
            await PowerCmd.Remove<VegetaSuperSaiyan4Power>(me);
            await VegetaTransformRules.RemoveSsjAndSuperVegeta(me);
            VegetaMajinPower had = me.GetPower<VegetaMajinPower>();
            int turns = (int)card.DynamicVars["Turns"].BaseValue;
            int strength = (int)card.DynamicVars["Strength"].BaseValue;
            int dexterity = (int)card.DynamicVars["Dexterity"].BaseValue;
            int casts = 1;
            if (had != null)
            {
                turns += had.Amount;
                strength += had.StrengthBonus;
                dexterity += had.DexterityBonus;
                casts += had.CastCount;
                await PowerCmd.Remove<VegetaMajinPower>(me);
            }
            VegetaMajinPower majin = (VegetaMajinPower)ModelDb.Power<VegetaMajinPower>().ToMutable(0);
            majin._strengthBonus = strength;
            majin._dexterityBonus = dexterity;
            majin._castCount = casts < 1 ? 1 : casts;
            majin.DynamicVars["Strength"].BaseValue = strength;
            majin.DynamicVars["Dexterity"].BaseValue = dexterity;
            await VegetaPowerCmd.Apply(ctx, majin, me, (decimal)turns, me, card, false);
        }

        public static async Task MajinTurnEnd(PowerModel power, PlayerChoiceContext ctx, CombatSide side, IEnumerable<Creature> participants)
        {
            if (side == power.Owner.Side && participants.Contains(power.Owner))
            {
                await PowerCmd.Decrement(power);
            }
        }

        // Super Saiyan without stage 3's doubled-Attack bookkeeping.
        public static void SsConfigure(VegetaSuperSaiyanPower p, int tier, bool kiDone)
        {
            p.AssertMutable();
            p._tier = tier;
            p._firstAttackBonusKiGrantedThisTurn = kiDone;
            if (tier != 3) { p._ss3ExhaustionStreak = 0; }
            p._strengthBonus = tier == 3 ? 6 : tier == 2 ? 4 : tier == 1 ? 2 : 0;
            p._dexterityBonus = tier == 3 ? 3 : tier == 2 ? 2 : tier == 1 ? 1 : 0;
            p.DynamicVars["Tier"].BaseValue = tier;
            p.DynamicVars["Strength"].BaseValue = p._strengthBonus;
            p.DynamicVars["Dexterity"].BaseValue = p._dexterityBonus;
        }

        public const int SsVulnerable = 1;

        public static async Task SsAfterCard(PowerModel power, PlayerChoiceContext ctx, CardPlay play)
        {
            VegetaSuperSaiyanPower p = (VegetaSuperSaiyanPower)power;
            CardModel card = play.Card;
            if (p._tier >= 1 && !p._firstAttackBonusKiGrantedThisTurn)
            {
                Player owner = power.Owner != null ? power.Owner.Player : null;
                if (owner != null && card.Owner == owner && owner.Character is VegetaMod.VegetaCode.Characters.Vegeta && (int)card.Type == 1)
                {
                    ((VegetaPower)power).FlashNow();
                    await PlayerCmd.GainStars((decimal)p._tier, owner);
                    p._firstAttackBonusKiGrantedThisTurn = true;
                    if (p._tier >= 2)
                    {
                        Creature foe = FirstAttackFoe(power.Owner, play.Target);
                        if (foe != null) { await VegetaPowerCmd.Apply<VulnerablePower>(ctx, foe, (decimal)SsVulnerable, power.Owner, card, false); }
                    }
                }
            }
        }

        private static Creature FirstAttackFoe(Creature me, Creature target)
        {
            if (me == null || me.CombatState == null) { return null; }
            if (target != null && target.IsAlive && target.Side != me.Side) { return target; }
            foreach (Creature c in me.CombatState.HittableEnemies)
            {
                if (c != null && c.IsAlive && c.Side != me.Side) { return c; }
            }
            return null;
        }

        public static Task SsNewTurn(PowerModel power, Player player)
        {
            if (player != power.Owner.Player) { return Task.CompletedTask; }
            ((VegetaSuperSaiyanPower)power)._firstAttackBonusKiGrantedThisTurn = false;
            return Task.CompletedTask;
        }

        public static bool FusionLeaves(CardModel c)
        {
            if (VegetaGogetaPower.IsEscape(c)) { return false; }
            return VegetaFusionCards.IsFusionCard(c) || c.Type == CardType.Status || c.Type == CardType.Curse || c is VegetaMetamoranFusion || c is VegetaPotaraEarrings;
        }

        public static async Task SuperVegetaPlay(CardModel model, PlayerChoiceContext ctx, CardPlay play)
        {
            VegetaSuperVegeta self = (VegetaSuperVegeta)model;
            CardModel card = self;
            Creature me = card.Owner == null ? null : card.Owner.Creature;
            if (me == null) { return; }
            bool kiDone = false;
            VegetaSuperVegetaPower old = me.GetPower<VegetaSuperVegetaPower>();
            if (old != null) { kiDone = old._firstAttackKiGranted; }
            await VegetaUltraEgoTriggerHelper.RemoveAllTransformPowers(me);
            await PowerCmd.Remove<VegetaSuperVegetaPower>(me);
            VegetaSuperVegetaPower power = (VegetaSuperVegetaPower)ModelDb.Power<VegetaSuperVegetaPower>().ToMutable(0);
            await VegetaPowerCmd.Apply(ctx, power, me, 1m, me, card, false);
            VegetaSuperVegetaPower now = me.GetPower<VegetaSuperVegetaPower>();
            if (kiDone && now != null) { now._firstAttackKiGranted = true; }
            VegetaFormVisuals.Refresh(me);
            VegetaSaiyanScouter.MarkPendingSuperSaiyanTransformFollowup(card.Owner);
        }
    }
}
