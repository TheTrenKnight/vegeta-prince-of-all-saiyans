using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Models.Powers;
using VegetaMod.VegetaCode.Extensions;
using VegetaMod.VegetaCode.Helpers;

namespace VegetaMod.VegetaCode.Powers
{
    // Zenkai Boost: the first time you are at or below half HP this combat (at once if you already are), gain 3 Strength, and +1 max
    // Energy for the rest of combat.
    public sealed class VegetaZenkaiBoostPower : VegetaPower
    {
        private const string IconFile = "vegeta_zenkai_boost_power.png";
        public const decimal StrengthGain = 3m;

        private bool _triggered;

        public override string CustomPackedIconPath { get { return IconFile.PowerImagePath(); } }

        public override string CustomBigIconPath { get { return IconFile.BigPowerImagePath(); } }

        public override PowerType Type { get { return PowerType.Buff; } }

        public override PowerStackType StackType { get { return PowerStackType.Single; } }

        public override decimal ModifyMaxEnergy(Player player, decimal amount)
        {
            return _triggered && Owner != null && player == Owner.Player ? amount + 1m : amount;
        }

        public override Task AfterCurrentHpChanged(Creature creature, decimal delta)
        {
            return creature == Owner ? Check() : Task.CompletedTask;
        }

        public async Task Check()
        {
            Creature me = Owner;
            if (_triggered || me == null || me.IsDead || me.MaxHp <= 0 || me.CurrentHp * 2 > me.MaxHp)
            {
                return;
            }
            _triggered = true;
            FlashNow();
            await VegetaMod.VegetaCode.Patches.VegetaRunAndUiHooks.Str(me, StrengthGain, me, null, false);
        }
    }
}
