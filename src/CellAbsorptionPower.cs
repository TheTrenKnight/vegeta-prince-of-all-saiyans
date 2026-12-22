using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using VegetaMod.VegetaCode.Extensions;

namespace VegetaMod.VegetaCode.Powers
{
    public sealed class CellAbsorptionPower : VegetaPower
    {
        private const string IconFile = "cell_absorption_power.png";

        public override string CustomPackedIconPath { get { return IconFile.PowerImagePath(); } }

        public override string CustomBigIconPath { get { return IconFile.BigPowerImagePath(); } }

        public override PowerType Type { get { return PowerType.Buff; } }

        public override PowerStackType StackType { get { return PowerStackType.Single; } }

        public override async Task AfterDamageGiven(PlayerChoiceContext choiceContext, Creature dealer, DamageResult result, ValueProp props, Creature target, CardModel cardSource)
        {
            if (Owner == null || !Owner.IsAlive || dealer != Owner || target == null || !target.IsPlayer || result == null)
            {
                return;
            }
            int drained = result.UnblockedDamage;
            if (drained <= 0)
            {
                return;
            }
            Flash();
            await CreatureCmd.Heal(Owner, (decimal)drained, true);
        }
    }
}
