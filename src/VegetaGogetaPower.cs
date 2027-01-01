using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.ValueProps;
using VegetaMod.VegetaCode.Cards.Token;
using VegetaMod.VegetaCode.Characters;
using VegetaMod.VegetaCode.Helpers;
using VegetaMod.VegetaCode.Cards.Ancient;
using VegetaMod.VegetaCode.Compatibility;

namespace VegetaMod.VegetaCode.Powers
{
    // The counter starts after the fusing turn: it goes down at the end of each of the next 4 turns and at 0 the fusion breaks.
    // If the combat ends first, only the HP and Max HP come back (the piles end with the combat). Dying as Gogeta is dying as
    // Vegeta; in co-op a Gogeta who died gets his Max HP back but not his old HP.
    public class VegetaGogetaPower : VegetaPower
    {
        public const int Turns = 4;
        public const int StrengthBonus = 6;
        public const int DexterityBonus = 3;
        public const int HpBonus = 20;
        public const int MaxEnergyBonus = 1;
        public const int Strikes = 3;
        public const int Defends = 3;   // 4 -> 3 (same)
        public const int SuperSaiyanGogetas = 1;
        public const int ChargeKis = 1;
        public const int PunisherDrives = 1;   // Gogeta Punisher Drive, shuffled in like the Strikes
        public const int StardustBreakers = 1;   // Gogeta Stardust Breaker, shuffled in like the Strikes
        public const int SpiritFlares = 1;   // Gogeta Spirit Flare, shuffled in like the Strikes
        public const int BigBangKamehamehas = 0;
        public const int RisingVortexes = 1;       // Gogeta Rising Vortex, shuffled in like the Strikes
        public const int InstantTransmissions = 1; // Gogeta Instant Transmission, shuffled in like the Strikes
        public const int PunisherShields = 1;      // Gogeta Punisher Shield, shuffled in like the Strikes
        public const int KeepUps = 1;              // How Long Do You Think You Can Keep Up With Me?, shuffled in like the Strikes

        private sealed class Fusion
        {
            public int MaxHp;
            public int GogetaMaxHp;   // his Max HP as Gogeta, to keep Max HP changes made while fused
            public int Hp;
            public List<CardModel> DrawPile;
            public List<CardModel> DiscardPile;
            public List<CardModel> ExhaustPile;
            public int Strength;
            public int Dexterity;
            public int Ki;
            public bool FusingTurn = true;
            public bool Died;
            public bool Vegito;   // fused by Potara Earrings (VegetaVegitoPower)
            public int Withers;   // Aeonglass's upgrades of Wither when he fused (CatchUp)
        }

        private static readonly Dictionary<Creature, Fusion> s_fused = new Dictionary<Creature, Fusion>();

        // the game resets the fight: leaving a fight while fused (quit to the menu) runs no end-of-fight step, so the entry with
        // Vegeta's set-aside piles stayed until the game closed.
        internal static bool FellFused(Creature c) { return c != null && s_fallen.ContainsKey(c); }

        public static void ForgetFights() { VegetaMod.VegetaCode.Patches.VegetaSavedHit.ForgetFights(); s_fused.Clear(); s_ending.Clear(); s_fallen.Clear(); s_dampened.Clear(); }

        public override PowerType Type { get { return PowerType.Buff; } }

        public override PowerStackType StackType { get { return PowerStackType.Counter; } }

        protected override IEnumerable<DynamicVar> CanonicalVars
        {
            get
            {
                return new DynamicVar[]
                {
                    new DynamicVar("Strength", StrengthBonus),
                    new DynamicVar("Dexterity", DexterityBonus)
                };
            }
        }

        public static bool IsFused(Creature c)
        {
            return c != null && s_fused.ContainsKey(c);
        }

        // fused as Vegito (Potara Earrings) rather than Gogeta
        public static bool IsVegito(Creature c)
        {
            Fusion f;
            return c != null && s_fused.TryGetValue(c, out f) && f.Vegito;
        }

        // +1 max Energy while fused.
        public override decimal ModifyMaxEnergy(Player player, decimal amount)
        {
            return Owner != null && !Owner.IsDead && player != null && player == Owner.Player ? amount + MaxEnergyBonus : amount;
        }

        // ------------------------------------------------------------ fusing (Metamoran Fusion's OnPlay)
        private const float FuseLead = 1.6f;   // how long before the dance's flash the fusion starts

        public static Task Fuse(CardModel card, PlayerChoiceContext ctx)
        {
            return FuseCore(card, ctx, false, delegate (Creature c, CardModel src) { return VegetaPowerCmd.Apply<VegetaGogetaPower>(c, (decimal)Turns, c, src, false); });
        }

        // the fusion itself; <apply> puts the fusion power on (VegetaGogetaPower, or VegetaVegitoPower for Vegito)
        protected static async Task FuseCore(CardModel card, PlayerChoiceContext ctx, bool vegito, Func<Creature, CardModel, Task> apply)
        {
            Player owner = card == null ? null : card.Owner;
            Creature me = owner == null ? null : owner.Creature;
            PlayerCombatState pcs = owner == null ? null : owner.PlayerCombatState;
            ICombatState fight = me == null ? null : me.CombatState;
            if (me == null || pcs == null || fight == null || me.IsDead || IsFused(me)) { return; }

            // the fusion dance first.
            // Vegito: the Potara fusion instead (VegetaVegitoFusion), revealed the same way
            float dance = vegito ? VegetaVegitoFusion.Play(me) : VegetaFusionDance.Play(me);
            if (!vegito) { VegetaGogetaVoice.FusionStart(me, dance); }
            else { VegetaVegitoVoice.FusionStart(me, dance); }
            VegetaMod.VegetaCode.Presentation.VegetaKiSfx.Play(me, vegito ? "fusion_potara" : "fusion_dance");
            ulong danceStart = Time.GetTicksMsec();
            await VegetaFusionDance.Wait(Math.Max(0f, dance - FuseLead));
            if (me.IsDead || IsFused(me)) { Reveal(me, vegito); return; }

            await ClearPowers(me);
            foreach (CardModel c in pcs.AllCards.Where(c => c.Affliction is MegaCrit.Sts2.Core.Models.Afflictions.Bound).ToList()) { CardCmd.ClearAffliction(c); }

            List<CardModel> hand = pcs.Hand.Cards.ToList();
            if (hand.Count > 0) { await CardPileCmd.Add(hand, PileType.Discard, CardPilePosition.Bottom, null, false); }
            await PutQueuedAway(pcs, card);
            List<CardModel> escape = pcs.DiscardPile.Cards.Where(IsEscape).ToList();
            if (escape.Count > 0) { await CardPileCmd.Add(escape, PileType.Draw, CardPilePosition.Random, null, false); }

            Fusion f = new Fusion();
            f.DrawPile = SetAside(pcs.DrawPile, true);
            f.DiscardPile = SetAside(pcs.DiscardPile, true);
            f.ExhaustPile = SetAside(pcs.ExhaustPile);
            foreach (CardModel c in f.DrawPile.Concat(f.DiscardPile).Concat(f.ExhaustPile)) { c.EndOfTurnCleanup(); }
            f.MaxHp = me.MaxHp;
            f.Hp = me.CurrentHp;
            f.Ki = pcs.Stars;
            f.Vegito = vegito;
            f.Withers = WitherLevel(me);
            s_fused[me] = f;

            int gogetaHp = f.MaxHp + HpBonus;
            await SetKi(owner, 0);
            f.GogetaMaxHp = gogetaHp;
            await CreatureCmd.SetMaxHp(me, (decimal)gogetaHp);
            await CreatureCmd.SetCurrentHp(me, (decimal)gogetaHp);
            await apply(me, card);
            f.Strength = await GainStat(me, true, StrengthBonus, card);
            f.Dexterity = await GainStat(me, false, DexterityBonus, card);

            VegetaGogetaPower fusionPower = me.GetPower<VegetaGogetaPower>();
            List<CardModel> deck = fusionPower != null ? fusionPower.MakeDeck(fight, owner) : new List<CardModel>();
            List<CardModel> first = deck.Where(c => c.Keywords.Contains(CardKeyword.Innate)).ToList();
            await CardPileCmd.AddGeneratedCardsToCombat(deck.Except(first).ToList(), PileType.Draw, owner, CardPilePosition.Random);
            if (first.Count > 0) { await CardPileCmd.AddGeneratedCardsToCombat(first, PileType.Draw, owner, CardPilePosition.Top); }
            VegetaMod.VegetaCode.Characters.VegetaPileCounts.CountUp(pcs.DrawPile, deck.Count);
            float left = dance - (Time.GetTicksMsec() - danceStart) / 1000f;
            if (left > 0f) { await VegetaFusionDance.Wait(left); }
            Look(me, true);
            Reveal(me, vegito);
            VegetaFusedAura.Wear(me);
            PlayerCmd.EndTurn(owner, false);
        }

        private static void Reveal(Creature me, bool vegito)
        {
            if (vegito) { VegetaVegitoFusion.Reveal(me); }
            else { VegetaFusionDance.Reveal(me); }
        }

        // his own deck, made upgraded (Vegito: VegetaVegitoPower.MakeDeck)
        protected virtual List<CardModel> MakeDeck(ICombatState fight, Player owner)
        {
            List<CardModel> deck = new List<CardModel>();
            for (int i = 0; i < Strikes; i++) { deck.Add(Upgraded(fight.CreateCard<VegetaGogetaStrike>(owner))); }
            for (int i = 0; i < Defends; i++) { deck.Add(Upgraded(fight.CreateCard<VegetaGogetaDefend>(owner))); }
            for (int i = 0; i < ChargeKis; i++) { deck.Add(Upgraded(fight.CreateCard<VegetaGogetaChargeKi>(owner))); }
            for (int i = 0; i < PunisherDrives; i++) { deck.Add(Upgraded(fight.CreateCard<VegetaGogetaPunisherDrive>(owner))); }
            for (int i = 0; i < StardustBreakers; i++) { deck.Add(Upgraded(fight.CreateCard<VegetaGogetaStardustBreaker>(owner))); }
            for (int i = 0; i < SpiritFlares; i++) { deck.Add(Upgraded(fight.CreateCard<VegetaGogetaSpiritFlare>(owner))); }
            for (int i = 0; i < BigBangKamehamehas; i++) { deck.Add(Upgraded(fight.CreateCard<VegetaGogetaBigBangKamehameha>(owner))); }
            for (int i = 0; i < RisingVortexes; i++) { deck.Add(Upgraded(fight.CreateCard<VegetaGogetaRisingVortex>(owner))); }
            for (int i = 0; i < InstantTransmissions; i++) { deck.Add(Upgraded(fight.CreateCard<VegetaGogetaInstantTransmission>(owner))); }
            for (int i = 0; i < PunisherShields; i++) { deck.Add(Upgraded(fight.CreateCard<VegetaGogetaPunisherShield>(owner))); }
            for (int i = 0; i < KeepUps; i++) { deck.Add(Upgraded(fight.CreateCard<VegetaGogetaKeepUp>(owner))); }
            for (int i = 0; i < SuperSaiyanGogetas; i++) { deck.Add(Upgraded(fight.CreateCard<VegetaSuperSaiyanGogeta>(owner))); }
            return deck;
        }

        // the two cards offered the turn after his Super Saiyan form (Vegito: VegetaVegitoPower.FormChoices)
        protected virtual List<CardModel> FormChoices(ICombatState fight, Player player)
        {
            return new List<CardModel> { Upgraded(fight.CreateCard<VegetaSuperSaiyan4Gogeta>(player)), Upgraded(fight.CreateCard<VegetaGogetaBlue>(player)) };
        }

        // Ki = the player's Stars; Gogeta's and Vegeta's never mix
        private static async Task SetKi(Player player, int ki)
        {
            int now = player.PlayerCombatState == null ? 0 : player.PlayerCombatState.Stars;
            if (now > ki) { await PlayerCmd.LoseStars((decimal)(now - ki), player); }
            else if (now < ki) { await PlayerCmd.GainStars((decimal)(ki - now), player); }
        }

        protected static CardModel Upgraded(CardModel c)
        {
            if (c.IsUpgradable)
            {
                VegetaBetaCompat.UpgradeInternal(c);
                c.FinalizeUpgradeInternal();
            }
            return c;
        }

        // every power but this one; forms go before Strength / Dexterity because removing a form takes its stats back, and a
        // removal can leave something new (a form's after-effect), so it runs again until nothing is left
        private static async Task ClearPowers(Creature me)
        {
            for (int pass = 0; pass < 6; pass++)
            {
                List<PowerModel> left = me.Powers.Where(p => !(p is VegetaGogetaPower)).OrderBy(p => (p is StrengthPower || p is DexterityPower) ? 1 : 0).ToList();
                if (left.Count == 0) { return; }
                foreach (PowerModel p in left)
                {
                    if (me.Powers.Contains(p)) { await PowerCmd.Remove(p); }
                }
            }
        }

        private static async Task ClearBuffs(Creature me)
        {
            for (int pass = 0; pass < 6; pass++)
            {
                List<PowerModel> left = me.Powers.Where(Gained).OrderBy(p => (p is StrengthPower || p is DexterityPower) ? 1 : 0).ToList();
                if (left.Count == 0) { return; }
                foreach (PowerModel p in left)
                {
                    if (me.Powers.Contains(p) && Gained(p)) { await PowerCmd.Remove(p); }
                }
            }
        }

        private static bool Gained(PowerModel p)
        {
            return p.TypeForCurrentAmount == PowerType.Buff && !(p is VegetaGogetaPower || p is VegetaGravityTrainingPower || p is VegetaGravityStrengthPower || p is VegetaGravityDexterityPower);
        }

        private static async Task PutQueuedAway(PlayerCombatState pcs, CardModel fusion)
        {
            List<CardModel> discard = new List<CardModel>(), exhaust = new List<CardModel>();
            foreach (CardModel c in pcs.PlayPile.Cards.ToList())
            {
                if (c == fusion) { continue; }
                bool played = CombatManager.Instance.History.CardPlaysStarted.Any(e => e.CardPlay.Card == c);
                if (played && c.Type == CardType.Power) { continue; }
                (played && (c.ExhaustOnNextPlay || c.Keywords.Contains(CardKeyword.Exhaust)) ? exhaust : discard).Add(c);
            }
            if (discard.Count > 0) { await CardPileCmd.Add(discard, PileType.Discard, CardPilePosition.Bottom, null, false); }
            if (exhaust.Count > 0) { await CardPileCmd.Add(exhaust, PileType.Exhaust, CardPilePosition.Bottom, null, false); }
        }

        // one of Vegeta's own cards, put away while he is fused
        internal static bool PutAway(CardModel card)
        {
            Creature me = card == null || card.Owner == null ? null : card.Owner.Creature;
            Fusion f;
            return me != null && s_fused.TryGetValue(me, out f) && (f.DrawPile.Contains(card) || f.DiscardPile.Contains(card) || f.ExhaustPile.Contains(card));
        }

        [HarmonyLib.HarmonyPatch(typeof(CardCmd), "AutoPlay")]
        public static class NotHisPatch
        {
            public static bool Prefix(ref Task __result, CardModel card)
            {
                if (!PutAway(card)) { return true; }
                card.ExhaustOnNextPlay = false;      // set by the game for this play, which does not happen
                __result = Task.CompletedTask;
                return false;
            }
        }

        internal static bool IsEscape(CardModel c) { return c is MegaCrit.Sts2.Core.Models.Cards.FranticEscape; }

        private static List<CardModel> SetAside(CardPile pile, bool leaveEscape = false)
        {
            List<CardModel> cards = pile.Cards.Where(c => !leaveEscape || !IsEscape(c)).ToList();
            foreach (CardModel c in cards) { c.RemoveFromCurrentPile(false); }
            return cards;
        }

        private static async Task<int> GainStat(Creature me, bool strength, int amount, CardModel source)
        {
            int before = StatOf(me, strength);
            if (strength) { await VegetaPowerCmd.Apply<StrengthPower>(me, (decimal)amount, me, source, false); }
            else { await VegetaPowerCmd.Apply<DexterityPower>(me, (decimal)amount, me, source, false); }
            return StatOf(me, strength) - before;
        }

        private static int StatOf(Creature me, bool strength)
        {
            PowerModel p = strength ? (PowerModel)me.GetPower<StrengthPower>() : (PowerModel)me.GetPower<DexterityPower>();
            return p == null ? 0 : p.Amount;
        }

        private static async Task TakeStatBack(Creature me, bool strength, int amount)
        {
            if (amount == 0) { return; }
            if (strength) { await VegetaMod.VegetaCode.Patches.VegetaRunAndUiHooks.Str(me, (decimal)(-amount), me, null, false); }
            else { await VegetaMod.VegetaCode.Patches.VegetaRunAndUiHooks.Dex(me, (decimal)(-amount), me, null, false); }
        }

        // ------------------------------------------------------------ the countdown
        public override async Task AfterSideTurnEndLate(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
        {
            Creature me = Owner;
            Fusion f;
            // only his own turns count
            if (me == null || me.IsDead || side != me.Side || participants == null || !participants.Contains(me)) { return; }
            if (me.GetPower<VegetaGogetaPower>() != this || !s_fused.TryGetValue(me, out f)) { return; }
            if (f.FusingTurn)
            {
                f.FusingTurn = false;
                return;
            }
            Flash();
            if (Amount > 1)
            {
                SetAmount(Amount - 1, false);
                return;
            }
            await Break(me);
        }

        // the turn after Super Saiyan Gogeta: choose Super Saiyan 4 Gogeta or Gogeta Blue, into the hand.

        public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
        {
            Creature me = Owner;
            if (me == null || me.IsDead || player == null || player != me.Player || !IsFused(me) || me.GetPower<VegetaGogetaPower>() != this) { return; }
            VegetaSuperSaiyanGogetaPower ssj = me.GetPower<VegetaSuperSaiyanGogetaPower>();
            if (ssj == null || ssj.ChoiceOffered || me.HasPower<VegetaSuperSaiyan4GogetaPower>() || me.HasPower<VegetaGogetaBluePower>()) { return; }
            ICombatState fight = me.CombatState;
            if (fight == null) { return; }
            ssj.ChoiceOffered = true;
            CardModel picked = await CardSelectCmd.FromChooseACardScreen(choiceContext, FormChoices(fight, player), player, false);
            if (picked == null) { return; }
            PlayerCombatState pcs = player.PlayerCombatState;
            bool full = pcs != null && pcs.Hand != null && pcs.Hand.Cards.Count >= CardPile.MaxCardsInHand;
            var added = await CardPileCmd.AddGeneratedCardsToCombat(new List<CardModel> { picked }, full ? PileType.Draw : PileType.Hand, player, CardPilePosition.Top);
            if (full) { VegetaMod.VegetaCode.Characters.VegetaPileCounts.Show(added); }
        }

        // dying as Gogeta breaks the fusion at once: he falls as Vegeta (Vegeta's own defeat pose), Vegeta's piles, Ki and Max HP
        // come back, and a revive (co-op, or a death-preventing effect) brings back Vegeta.
        public override async Task BeforeDeath(Creature creature)
        {
            Fusion f;
            if (creature == null || creature != Owner || !s_fused.TryGetValue(creature, out f)) { return; }
            f.Died = true;   // RestoreHp then keeps his current HP (0 now) instead of his pre-fusion HP
            if (!f.Vegito) { VegetaGogetaVoice.Death(); }
            else { VegetaVegitoVoice.Death(); }
            await Break(creature);
        }

        public override Task AfterCombatEnd(CombatRoom room)
        {
            return CombatOver(Owner);
        }

        // Gogeta's voice: his line for each of his cards, and a hurt line for a hit that got through
        public override Task BeforeCardPlayed(CardPlay cardPlay)
        {
            try
            {
                CardModel card = cardPlay != null ? cardPlay.Card : null;
                Creature me = Owner;
                if (card != null && me != null && card.Owner != null && card.Owner.Creature == me && IsFused(me) && me.GetPower<VegetaGogetaPower>() == this)
                {
                    if (IsVegito(me)) { VegetaVegitoVoice.CardPlayed(me, card); }
                    else { VegetaGogetaVoice.CardPlayed(me, card); }
                    VegetaMod.VegetaCode.Presentation.VegetaSoundPicks.FusedCard(me, card.Id == null ? null : card.Id.Entry);
                }
            }
            catch (Exception ex)
            {
                GD.PrintErr("[Vegeta] Gogeta card line skipped: " + ex.Message);
            }
            return Task.CompletedTask;
        }

        public override Task AfterDamageReceived(PlayerChoiceContext choiceContext, Creature target, DamageResult result, ValueProp props, Creature dealer, CardModel cardSource)
        {
            if (target != null && target == Owner && target.GetPower<VegetaGogetaPower>() == this && !VegetaMod.VegetaCode.Presentation.VegetaHitMoment.Seen(result)) { HurtNow(target, result); }
            return Task.CompletedTask;
        }

        internal static void HurtNow(Creature target, DamageResult result)
        {
            // Vegito's hurt: light / heavy by the HP this hit took (VegetaVegitoHurt)
            if (target != null && result != null && result.UnblockedDamage > 0 && !target.IsDead && target.HasPower<VegetaGogetaPower>() && IsVegito(target))
            {
                VegetaMod.VegetaCode.Presentation.VegetaTransformScene.Cut(target);
                VegetaVegitoHurt.Play(target, (int)result.UnblockedDamage);
                VegetaVegitoVoice.Hurt(target);
            }
            if (target != null && result != null && result.UnblockedDamage > 0 && !target.IsDead && target.HasPower<VegetaGogetaPower>() && IsFused(target) && !IsVegito(target))
            {
                VegetaGogetaVoice.Hurt(target);
            }
        }

        // ------------------------------------------------------------ the fusion breaks
        private static async Task Break(Creature me)
        {
            Fusion f;
            if (!s_fused.TryGetValue(me, out f)) { return; }
            s_fused.Remove(me);
            VegetaMod.VegetaCode.Presentation.VegetaTransformScene.Cut(me);
            VegetaGogetaCard.FusedStop(me);
            if (f.Vegito) { VegetaVegitoHurt.Cancel(me); VegetaVegitoChargePose.Cancel(me); VegetaVegitoPunch.Cancel(me); VegetaVegitoMoves.Cancel(me); VegetaVegitoMoves2.Cancel(me); VegetaVegitoSwords.Cancel(me); }   // the defusion takes his sprite over
            VegetaGogetaCard.CancelMoves(me);
            float defusion = VegetaDefusion.Play(me, f.Died, f.Vegito);
            if (!f.Died) { VegetaMod.VegetaCode.Presentation.VegetaKiSfx.Play(me, "fusion_split"); }
            if (!f.Died && !f.Vegito) { VegetaGogetaVoice.Defusion(me); }
            else if (!f.Died) { VegetaVegitoVoice.Defusion(me); }
            PlayerCombatState pcs = me.Player == null ? null : me.Player.PlayerCombatState;
            if (pcs != null)
            {
                List<CardModel> gogeta = pcs.AllCards.Where(c => VegetaMod.VegetaCode.Forms.VegetaFormRules.FusionLeaves(c)).ToList();
                if (gogeta.Count > 0) { await CardPileCmd.RemoveFromCombat(gogeta, false); }
                // what is left in the hand goes to the discard pile through the game, like Fuse does
                List<CardModel> inHand = pcs.Hand.Cards.ToList();
                if (inHand.Count > 0) { await CardPileCmd.Add(inHand, PileType.Discard, CardPilePosition.Bottom, null, false); }
                List<CardModel> handLeft = SetAside(pcs.Hand);
                List<CardModel> drawLeft = SetAside(pcs.DrawPile);
                List<CardModel> discardLeft = SetAside(pcs.DiscardPile);
                List<CardModel> exhaustLeft = SetAside(pcs.ExhaustPile);
                PutBack(pcs.DrawPile, f.DrawPile);
                PutBack(pcs.DrawPile, drawLeft.Where(c => !IsEscape(c)).ToList());
                foreach (CardModel c in drawLeft.Where(IsEscape))      // anywhere in the pile, not all at the bottom of it
                {
                    if (!c.HasBeenRemovedFromState && c.Pile == null) { pcs.DrawPile.AddInternal(c, me.Player.RunState.Rng.Shuffle.NextInt(pcs.DrawPile.Cards.Count + 1), false); }
                }
                if (drawLeft.Any(IsEscape)) { pcs.DrawPile.InvokeContentsChanged(); VegetaMod.VegetaCode.Characters.VegetaPileCounts.CountUp(pcs.DrawPile, drawLeft.Count(IsEscape)); }
                PutBack(pcs.DiscardPile, f.DiscardPile);
                PutBack(pcs.DiscardPile, discardLeft);
                PutBack(pcs.DiscardPile, handLeft);
                PutBack(pcs.ExhaustPile, f.ExhaustPile);
                PutBack(pcs.ExhaustPile, exhaustLeft);
            }
            VegetaSuperSaiyanGogetaPower ssjForm = me.GetPower<VegetaSuperSaiyanGogetaPower>();
            if (ssjForm != null) { await PowerCmd.Remove(ssjForm); }   // takes its own +6 / +3 back
            VegetaSuperSaiyan4GogetaPower ssj4Form = me.GetPower<VegetaSuperSaiyan4GogetaPower>();
            if (ssj4Form != null) { await PowerCmd.Remove(ssj4Form); }   // takes its own +10 / +5 back
            VegetaGogetaBluePower blueForm = me.GetPower<VegetaGogetaBluePower>();
            if (blueForm != null) { await PowerCmd.Remove(blueForm); }   // takes its own +12 / +6 back
            await TakeStatBack(me, true, f.Strength);
            await TakeStatBack(me, false, f.Dexterity);
            if (pcs != null) { await SetKi(me.Player, f.Ki); }
            VegetaGogetaPower power = me.GetPower<VegetaGogetaPower>();
            if (power != null) { await PowerCmd.Remove(power); }
            await ClearBuffs(me);
            if (pcs != null && !f.Died && !me.IsDead) { await MarkReturned(me, f); }
            else if (f.Died) { s_fallen[me] = f; }
            await RestoreHp(me, f);
            Look(me, false);
            if (!f.Died) { await VegetaDefusion.Wait(defusion); }
        }

        private static readonly Dictionary<Creature, Fusion> s_fallen = new Dictionary<Creature, Fusion>();

        private static async Task Saved(Creature me)
        {
            Fusion f;
            if (me.IsDead || !s_fallen.TryGetValue(me, out f)) { return; }   // still at 0 HP: the game asks again
            s_fallen.Remove(me);
            if (IsFused(me) || me.Player == null || me.Player.PlayerCombatState == null || !CombatManager.Instance.IsInProgress) { return; }
            await MarkReturned(me, f);
        }

        [HarmonyLib.HarmonyPatch(typeof(MegaCrit.Sts2.Core.Hooks.Hook), "AfterPreventingDeath")]
        public static class SavedPatch
        {
            public static void Postfix(ref Task __result, Creature creature)
            {
                if (creature != null && s_fallen.ContainsKey(creature)) { __result = Then(__result, creature); }
            }

            private static async Task Then(Task first, Creature me)
            {
                await first;
                await Saved(me);
            }
        }

        // he really died: his powers go with him, so there is nothing to catch up on if a teammate revives him later
        [HarmonyLib.HarmonyPatch(typeof(MegaCrit.Sts2.Core.Hooks.Hook), "AfterDeath")]
        public static class FellPatch
        {
            public static void Prefix(Creature creature, bool wasRemovalPrevented)
            {
                if (creature != null && !wasRemovalPrevented) { s_fallen.Remove(creature); }
            }
        }

        private static void PutBack(CardPile pile, List<CardModel> cards)
        {
            foreach (CardModel c in cards)
            {
                if (c != null && !c.HasBeenRemovedFromState && c.Pile == null) { pile.AddInternal(c, -1, false); }
            }
            pile.InvokeContentsChanged();
            VegetaMod.VegetaCode.Characters.VegetaPileCounts.CountUp(pile, cards.Count);
        }

        private static async Task MarkReturned(Creature me, Fusion f)
        {
            if (me.CombatState == null) { return; }
            CatchUp(me, f);
            List<PowerModel> marking = me.Powers.Where(p => p is HexPower || p is RingingPower || p is SmoggyPower || p is TangledPower)
                .Concat(me.CombatState.Enemies.Where(e => e.IsAlive).SelectMany(e => e.Powers).Where(p => p is GalvanicPower || p is VitalSparkPower)).ToList();
            if (marking.Count == 0) { return; }
            foreach (CardModel c in f.DrawPile.Concat(f.DiscardPile).Concat(f.ExhaustPile).ToList())
            {
                foreach (PowerModel p in marking)
                {
                    if (c != null && !c.HasBeenRemovedFromState && c.Pile != null && c.Affliction == null) { await p.AfterCardEnteredCombat(c); }
                }
            }
        }

        private static void CatchUp(Creature me, Fusion f)
        {
            List<CardModel> cards = f.DrawPile.Concat(f.DiscardPile).Concat(f.ExhaustPile).Where(c => c != null && !c.HasBeenRemovedFromState && c.Pile != null).ToList();
            DampenPower dampen = me.GetPower<DampenPower>();
            if (dampen != null)
            {
                List<KeyValuePair<CardModel, int>> taken = new List<KeyValuePair<CardModel, int>>();
                foreach (CardModel c in cards.Where(c => c.IsUpgraded))
                {
                    taken.Add(new KeyValuePair<CardModel, int>(c, c.CurrentUpgradeLevel));
                    for (int i = c.CurrentUpgradeLevel; i > 0 && c.IsUpgraded; i--) { CardCmd.Downgrade(c); }   // the beta takes one level at a time, the public version all (its RemoveAllUpgrades is new)
                }
                s_dampened[dampen] = taken;
            }
            VitalSparkPower spark = me.CombatState.Enemies.Where(e => e.IsAlive).Select(e => e.GetPower<VitalSparkPower>()).FirstOrDefault(p => p != null);
            if (spark != null)
            {
                foreach (CardModel c in cards.Where(c => c.Affliction is MegaCrit.Sts2.Core.Models.Afflictions.Tainted && c.Affliction.Amount != spark.Amount)) { c.Affliction.Amount = spark.Amount; }
            }
            int missed = WitherLevel(me) - f.Withers;
            foreach (MegaCrit.Sts2.Core.Models.Cards.Wither w in cards.OfType<MegaCrit.Sts2.Core.Models.Cards.Wither>())
            {
                for (int i = 0; i < missed; i++) { w.FakeUpgrade(); }
            }
        }

        private static int WitherLevel(Creature me)
        {
            return me.CombatState == null ? 0 : me.CombatState.Enemies.Select(e => e.Monster).OfType<MegaCrit.Sts2.Core.Models.Monsters.Aeonglass>().Sum(m => m.WitherUpgradeCount);
        }

        private static readonly Dictionary<DampenPower, List<KeyValuePair<CardModel, int>>> s_dampened = new Dictionary<DampenPower, List<KeyValuePair<CardModel, int>>>();

        [HarmonyLib.HarmonyPatch(typeof(DampenPower), "AfterRemoved")]
        public static class DampenOverPatch
        {
            public static void Postfix(DampenPower __instance)
            {
                List<KeyValuePair<CardModel, int>> taken;
                if (__instance == null || !s_dampened.TryGetValue(__instance, out taken)) { return; }
                s_dampened.Remove(__instance);
                foreach (KeyValuePair<CardModel, int> c in taken)
                {
                    for (int i = 0; i < c.Value; i++) { CardCmd.Upgrade(c.Key); }
                }
            }
        }

        private static async Task RestoreHp(Creature me, Fusion f)
        {
            // Max HP gained or lost while fused is kept
            int maxHp = Math.Max(1, f.MaxHp + (f.GogetaMaxHp > 0 ? me.MaxHp - f.GogetaMaxHp : 0));
            await CreatureCmd.SetMaxHp(me, (decimal)maxHp);
            int hp = f.Died ? Math.Min(me.CurrentHp, maxHp) : Math.Min(f.Hp, maxHp);
            if (!me.IsDead && hp > 0 && me.CurrentHp != hp) { await CreatureCmd.SetCurrentHp(me, (decimal)hp); }
        }

        // combat over while fused: the piles end with the fight, so only HP and Max HP come back (also heard by the
        // Metamoran Fusion card in the deck, in case the power was lost with a co-op death)
        public static async Task CombatOver(Creature me)
        {
            Fusion f;
            if (me == null || !s_fused.TryGetValue(me, out f) || s_ending.Contains(me)) { return; }
            s_ending.Add(me);
            try { await MoveDone(me); }
            finally { s_ending.Remove(me); }
            if (!s_fused.ContainsKey(me)) { return; }
            if (!me.IsDead) { if (f.Vegito) { VegetaVegitoVoice.WinPending(); } else { VegetaGogetaVoice.WinPending(); } }
            s_fused.Remove(me);
            VegetaGogetaCard.FusedStop(me);
            await RestoreHp(me, f);
            // a non-Vegeta Gogeta: the power is still on them at this point, so the stand-in would stay on the reward screen
            VegetaMod.VegetaCode.Characters.VegetaGogetaStandIn.Release(me);
            Look(me, false);
            VegetaMod.VegetaCode.Characters.VegetaGogetaStandIn.Done(me);
        }

        private static readonly HashSet<Creature> s_ending = new HashSet<Creature>();
        private const double MoveWaitCap = 3.0;   // s: a move that never reports done still lets the fight end
        private const double MoveSettle = 0.3;    // s: seen standing as Gogeta / Vegito before the change back

        // waits (real time, not the game's speed setting) until nothing of his last move is left on his picture: it is fully shown
        // (Punisher Drive / Stardust Breaker fade him out), no frames or pose are running on it, and none of Vegito's own moves play
        private static async Task MoveDone(Creature me)
        {
            try
            {
                NCombatRoom room = NCombatRoom.Instance;
                NCreature node = room == null ? null : room.GetCreatureNode(me);
                Sprite2D model = node == null || node.Visuals == null ? null : node.Visuals.GetNodeOrNull<Sprite2D>(new NodePath("StaticModel"));
                SceneTree tree = node == null || !node.IsInsideTree() ? null : node.GetTree();
                if (tree == null) { return; }
                ulong start = Time.GetTicksMsec();
                while (Time.GetTicksMsec() - start < (ulong)(MoveWaitCap * 1000) && MoveBusy(me, model))
                {
                    await tree.ToSignal(tree.CreateTimer(0.05, true, false, true), SceneTreeTimer.SignalName.Timeout);
                }
                await tree.ToSignal(tree.CreateTimer(MoveSettle, true, false, true), SceneTreeTimer.SignalName.Timeout);
            }
            catch (Exception ex) { VegetaLog.Caught(ex, "VegetaGogetaPower"); }
        }

        private static bool MoveBusy(Creature me, Sprite2D model)
        {
            if (VegetaVegitoMoves.Running(me) || VegetaVegitoMoves2.Running(me) || VegetaVegitoPunch.Running(me) || VegetaVegitoChargePose.Running(me) || VegetaVegitoHurt.Running(me)) { return true; }
            if (model == null || !GodotObject.IsInstanceValid(model) || !model.IsInsideTree()) { return false; }
            return !model.Visible || model.Modulate.A < 0.99f || VegetaPoseHold.PoseRunning(model) || VegetaMod.VegetaCode.Presentation.VegetaFrames.FramesRunning(model);
        }

        // removed by anything other than Break (an enemy's buff strip, another mod): the fusion still breaks.
        public override async Task AfterRemoved(Creature oldOwner)
        {
            if (oldOwner != null && !oldOwner.IsDead && s_fused.ContainsKey(oldOwner) && CombatManager.Instance.IsInProgress) { await Break(oldOwner); }
        }

        // ------------------------------------------------------------ looks: Gogeta's sprite (VegetaGogetaVisuals) + the transformation aura
        private static void Look(Creature me, bool fusing)
        {
            try
            {
                VegetaFormVisuals.Refresh(me); VegetaMod.VegetaCode.Characters.VegetaGogetaStandIn.Apply(me);
                if (!fusing || IsVegito(me)) { return; }   // Vegito: his Potara fusion has its own light, no flare after it
                NCombatRoom room = NCombatRoom.Instance;
                NCreature node = room == null ? null : room.GetCreatureNode(me);
                Sprite2D model = node == null || node.Visuals == null ? null : node.Visuals.GetNodeOrNull<Sprite2D>(new NodePath("StaticModel"));
                if (model == null || !VegetaAura.Usable(model, me)) { return; }
                Node holder = model.GetParent();
                if (holder == null) { return; }
                VegetaAura.Aura aura = VegetaAura.Find(holder) ?? VegetaAura.Create(holder, model, me);
                if (aura != null) { VegetaAura.Flare(aura, true, VegetaAura.CurrentForm(me), false); }
            }
            catch (Exception ex)
            {
                GD.PrintErr("[Vegeta] Gogeta look skipped: " + ex.Message);
            }
        }
    }
}
