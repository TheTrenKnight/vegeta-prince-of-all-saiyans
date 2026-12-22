using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Combat.History.Entries;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using VegetaMod.VegetaCode.Extensions;

namespace VegetaMod.VegetaCode.Powers
{
    // Adaptation: an Attack card deals 50% less to Super Perfect Cell when its owner already played a card with the same name this
    // turn.
    public sealed class CellAdaptationPower : VegetaPower
    {
        private const string IconFile = "cell_super_perfect_pressure_power.png";

        public override string CustomPackedIconPath { get { return IconFile.PowerImagePath(); } }

        public override string CustomBigIconPath { get { return IconFile.BigPowerImagePath(); } }

        public override PowerType Type { get { return PowerType.Buff; } }

        public override PowerStackType StackType { get { return PowerStackType.Single; } }

        public override decimal ModifyDamageMultiplicative(Creature target, decimal amount, ValueProp props, Creature dealer, CardModel cardSource, CardPlay cardPlay)
        {
            if (Owner == null || target != Owner || cardSource == null || cardSource.Type != CardType.Attack)
            {
                return 1m;
            }
            return AlreadyPlayed(cardSource) ? 0.5m : 1m;
        }

        private static bool AlreadyPlayed(CardModel card)
        {
            CombatManager cm = CombatManager.Instance;
            if (cm == null || cm.History == null || card.CombatState == null)
            {
                return false;
            }
            int seen = 0;
            foreach (CardPlayStartedEntry e in cm.History.CardPlaysStarted)
            {
                CardModel played = e.CardPlay.Card;
                if (played != null && played.Owner == card.Owner && played.Id.Equals(card.Id) && e.HappenedThisTurn(card.CombatState))
                {
                    seen++;
                }
            }
            bool playingNow = card.Pile != null && card.Pile.Type == PileType.Play;
            return seen >= (playingNow ? 2 : 1);
        }
    }
}
