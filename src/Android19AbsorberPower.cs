using MegaCrit.Sts2.Core.Entities.Powers;
using VegetaMod.VegetaCode.Extensions;

namespace VegetaMod.VegetaCode.Powers
{
    // Energy Absorber: shown on him from the start so the player can read what Energy Absorption does.
    // Icon: his open palm with the red absorber gem, cut from his drain frame.
    public sealed class Android19AbsorberPower : VegetaPower
    {
        private const string IconFile = "android19_absorber_power.png";

        public override string CustomPackedIconPath { get { return IconFile.PowerImagePath(); } }

        public override string CustomBigIconPath { get { return IconFile.BigPowerImagePath(); } }

        public override PowerType Type { get { return PowerType.Buff; } }

        public override PowerStackType StackType { get { return PowerStackType.Single; } }
    }
}
