using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using VegetaMod.VegetaCode.Extensions;

namespace VegetaMod.VegetaCode.Powers
{
    public sealed class VegetaSadistPower : VegetaPower
    {
        private const string IconFile = "vegeta_sadistic_power.png";

        public override string CustomPackedIconPath { get { return IconFile.PowerImagePath(); } }

        public override string CustomBigIconPath { get { return IconFile.BigPowerImagePath(); } }

        public override PowerType Type { get { return PowerType.Buff; } }

        public override PowerStackType StackType { get { return PowerStackType.Counter; } }

        public override async Task AfterDamageReceived(PlayerChoiceContext choiceContext, Creature target, DamageResult result, ValueProp props, Creature dealer, CardModel cardSource)
        {
            if (Owner == null || Owner.IsDead || Amount <= 0 || dealer != Owner || target == null || target == Owner || target.Side == Owner.Side
                || result == null || result.UnblockedDamage <= 0 || !props.IsPoweredAttack() || target.IsDead)
            {
                return;
            }
            FlashNow();
            await CreatureCmd.Damage(choiceContext, target, (decimal)Amount, ValueProp.Unpowered, Owner);
        }
    }
}
