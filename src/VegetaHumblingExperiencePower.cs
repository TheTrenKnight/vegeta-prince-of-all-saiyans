using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.ValueProps;
using VegetaMod.VegetaCode.Extensions;

namespace VegetaMod.VegetaCode.Powers
{
    public sealed class VegetaHumblingExperiencePower : VegetaPower
    {
        private const string IconFile = "vegeta_humbling_experience_power.png";

        public override string CustomPackedIconPath { get { return IconFile.PowerImagePath(); } }

        public override string CustomBigIconPath { get { return IconFile.BigPowerImagePath(); } }

        public override PowerType Type { get { return PowerType.Buff; } }

        public override PowerStackType StackType { get { return PowerStackType.Counter; } }

        public override async Task AfterDamageReceived(PlayerChoiceContext choiceContext, Creature target, DamageResult result, ValueProp props, Creature dealer, CardModel cardSource)
        {
            if (Owner == null || target != Owner || result == null || result.UnblockedDamage <= 0 || Owner.IsDead || Amount <= 0)
            {
                return;
            }
            Player player = Owner.Player;
            int gain = Amount;
            FlashNow();
            await PowerCmd.Remove<VegetaHumblingExperiencePower>(Owner);
            if (player != null)
            {
                await VegetaSaiyanSupremacyPower.TryGrantSupremacyAsync(choiceContext, player, gain, null);
            }
        }

        public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
        {
            if (Owner != null && player == Owner.Player)
            {
                await PowerCmd.Remove<VegetaHumblingExperiencePower>(Owner);
            }
        }

        public override async Task AfterCombatEnd(CombatRoom room)
        {
            if (Owner != null)
            {
                await PowerCmd.Remove<VegetaHumblingExperiencePower>(Owner);
            }
        }
    }
}
