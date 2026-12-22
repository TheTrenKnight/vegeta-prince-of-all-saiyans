using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using VegetaMod.VegetaCode.Characters;
using VegetaMod.VegetaCode.Extensions;
using VegetaMod.VegetaCode.Monsters.Androids;

namespace VegetaMod.VegetaCode.Powers
{
    // Steal Lifeforce: put on him by his Steal Lifeforce move with Amount = 2.
    public sealed class Android19StealLifeforcePower : VegetaPower
    {
        private const string IconFile = "android19_steal_lifeforce_power.png";

        private sealed class Data
        {
            public readonly List<CardModel> Taken = new List<CardModel>();
            public int Used;
        }

        protected override object InitInternalData() { return new Data(); }

        // null on the game's own master copy, which is never put on a creature
        private Data State { get { return GetInternalData<Data>(); } }

        public override string CustomPackedIconPath { get { return IconFile.PowerImagePath(); } }

        public override string CustomBigIconPath { get { return IconFile.BigPowerImagePath(); } }

        public override PowerType Type { get { return PowerType.Buff; } }

        public override PowerStackType StackType { get { return PowerStackType.Counter; } }

        public override int DisplayAmount { get { Data d = State; return Math.Max(0, Amount - (d == null ? 0 : d.Used)); } }

        // halves a card that it already took, or a new Attack card while it can still take one (also the damage shown on cards in the hand)
        public override decimal ModifyDamageMultiplicative(Creature target, decimal amount, ValueProp props, Creature dealer, CardModel cardSource, CardPlay cardPlay)
        {
            Data d = State;
            if (d == null || Owner == null || target != Owner || cardSource == null || cardSource.Type != CardType.Attack) { return 1m; }
            return d.Taken.Contains(cardSource) || d.Used < Amount ? 0.5m : 1m;
        }

        public override async Task AfterDamageReceived(PlayerChoiceContext choiceContext, Creature target, DamageResult result, ValueProp props, Creature dealer, CardModel cardSource)
        {
            Data d = State;
            if (d == null || Owner == null || target != Owner || result == null || cardSource == null || cardSource.Type != CardType.Attack) { return; }
            if (!d.Taken.Contains(cardSource))
            {
                if (d.Used >= Amount) { return; }
                d.Taken.Add(cardSource);
                d.Used++;
                InvokeDisplayAmountChanged();   // the icon's counter only redraws on this
                Android19Voice.Say(Owner, "absorb");   // "Ha ha!" once per card it takes (not on every hit of a multi-hit card)
            }
            try { Android19Moves.LifeforceFx(Owner, dealer); } catch (Exception ex) { VegetaLog.Caught(ex, "Android19StealLifeforcePower"); }
            FlashNow();
            if (result.UnblockedDamage > 0 && Owner.IsAlive)
            {
                await CreatureCmd.Heal(Owner, (decimal)result.UnblockedDamage, true);
            }
        }

        // the play is over: that card is no longer "being taken" (its charge stays spent)
        public override Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
        {
            Data d = State;
            if (d != null && cardPlay != null && cardPlay.Card != null) { d.Taken.Remove(cardPlay.Card); }
            return Task.CompletedTask;
        }

        // gone when his next turn starts
        public override async Task AfterSideTurnStart(CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
        {
            if (Owner != null && participants != null && participants.Contains(Owner))
            {
                await PowerCmd.Remove(this);
            }
        }
    }
}
