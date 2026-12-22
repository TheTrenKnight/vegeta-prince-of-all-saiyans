using System.Collections.Generic;
using VegetaMod.VegetaCode.Compatibility;
using System.Linq;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.ValueProps;
using VegetaMod.VegetaCode.Extensions;

namespace VegetaMod.VegetaCode.Powers
{
    // Overwhelming Evil: the Black Star Dragon Balls' damage, now over time like Poison.
    public sealed class VegetaOverwhelmingEvilPower : VegetaPower
    {
        private const string IconFile = "vegeta_overwhelming_evil_power.png";

        public override string CustomPackedIconPath { get { return IconFile.PowerImagePath(); } }

        public override string CustomBigIconPath { get { return IconFile.BigPowerImagePath(); } }

        public override PowerType Type { get { return PowerType.Debuff; } }

        public override PowerStackType StackType { get { return PowerStackType.Counter; } }

        public override async Task AfterSideTurnStart(CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
        {
            if (Owner == null || participants == null || !participants.Contains(Owner) || Amount <= 0)
            {
                return;
            }
            await VegetaBetaCompat.DamageFromCard(new ThrowingPlayerChoiceContext(), Owner, (decimal)Amount, ValueProp.Unblockable | ValueProp.Unpowered, (Creature)null, (CardModel)null, (CardPlay)null);
            if (Owner.IsAlive)
            {
                await PowerCmd.Decrement(this);
            }
        }

        public override async Task AfterCombatEnd(CombatRoom room)
        {
            if (Owner != null)
            {
                await PowerCmd.Remove<VegetaOverwhelmingEvilPower>(Owner);
            }
        }
    }
}
