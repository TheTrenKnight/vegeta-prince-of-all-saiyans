using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Rooms;
using VegetaMod.VegetaCode.Extensions;
using VegetaMod.VegetaCode.Helpers;

namespace VegetaMod.VegetaCode.Powers
{
    public sealed class VegetaImmortalityPower : VegetaPower
    {
        private const string IconFile = "vegeta_immortality_power.png";

        public override string CustomPackedIconPath { get { return IconFile.PowerImagePath(); } }

        public override string CustomBigIconPath { get { return IconFile.BigPowerImagePath(); } }

        public override PowerType Type { get { return PowerType.Buff; } }

        public override PowerStackType StackType { get { return PowerStackType.Counter; } }

        public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
        {
            if (Owner == null || Owner.IsDead || player != Owner.Player || Amount <= 0)
            {
                return;
            }
            await VegetaPowerCmd.Apply<IntangiblePower>(Owner, 1m, Owner, null, false);
            await PowerCmd.Decrement(this);
        }

        public override async Task AfterCombatEnd(CombatRoom room)
        {
            if (Owner != null)
            {
                await PowerCmd.Remove<VegetaImmortalityPower>(Owner);
            }
        }
    }
}
