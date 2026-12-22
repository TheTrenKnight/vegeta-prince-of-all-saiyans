using VegetaMod.VegetaCode.Extensions;
using MegaCrit.Sts2.Core.Entities.Powers;
using VegetaMod.VegetaCode.Monsters.Cell;

namespace VegetaMod.VegetaCode.Powers
{
    // Self-Destruct: the number is the turns left before he explodes for 55 damage to every player.
    public sealed class CellSelfDestructPower : VegetaPower
    {
        private const string IconFile = "cell_self_destruct_power.png";

        public override string CustomPackedIconPath { get { return IconFile.PowerImagePath(); } }

        public override string CustomBigIconPath { get { return IconFile.BigPowerImagePath(); } }

        public override PowerType Type { get { return PowerType.Buff; } }

        public override PowerStackType StackType { get { return PowerStackType.Counter; } }
    }
}
