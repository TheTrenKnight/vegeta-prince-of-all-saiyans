using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Rooms;
using VegetaMod.VegetaCode.Extensions;

namespace VegetaMod.VegetaCode.Powers
{
    public sealed class VegetaBlackStarDragonBallsPower : VegetaPower
    {
        private const string IconFile = "vegeta_black_star_dragon_balls_power.png";

        public override string CustomPackedIconPath { get { return IconFile.PowerImagePath(); } }

        public override string CustomBigIconPath { get { return IconFile.BigPowerImagePath(); } }

        public override PowerType Type { get { return PowerType.Buff; } }

        public override PowerStackType StackType { get { return PowerStackType.Counter; } }

        public override async Task AfterCombatEnd(CombatRoom room)
        {
            if (Owner != null)
            {
                await PowerCmd.Remove<VegetaBlackStarDragonBallsPower>(Owner);
            }
        }
    }
}
