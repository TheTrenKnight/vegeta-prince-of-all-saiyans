using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using VegetaMod.VegetaCode.Cards;
using VegetaMod.VegetaCode.Extensions;
using VegetaMod.VegetaCode.Monsters.Cell;

namespace VegetaMod.VegetaCode.Powers
{
    // Regeneration: at the end of his turn Super Perfect Cell heals by the amount.
    public sealed class CellRegenerationPower : VegetaPower
    {
        private const string IconFile = "cell_regeneration_power.png";

        public override string CustomPackedIconPath { get { return IconFile.PowerImagePath(); } }

        public override string CustomBigIconPath { get { return IconFile.BigPowerImagePath(); } }

        public override PowerType Type { get { return PowerType.Buff; } }

        public override PowerStackType StackType { get { return PowerStackType.Counter; } }

        public override async Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
        {
            if (Owner == null || !Owner.IsAlive || side != Owner.Side || Amount <= 0)
            {
                return;
            }
            Flash();
            VegetaCellMoveEffects.Regeneration(Owner);
            VegetaMod.VegetaCode.Presentation.VegetaKiSfx.PlayOn(Owner, "cell_regeneration", 2);
            await CreatureCmd.Heal(Owner, (decimal)Amount, true);
        }
    }
}
