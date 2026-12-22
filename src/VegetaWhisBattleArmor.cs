using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Rooms;
using VegetaMod.VegetaCode.Helpers;

namespace VegetaMod.VegetaCode.Relics
{
    public sealed class VegetaWhisBattleArmor : VegetaRelic
    {
        public const int PlatingGain = 4;

        public override RelicRarity Rarity { get { return RelicRarity.Common; } }

        protected override IEnumerable<DynamicVar> CanonicalVars
        {
            get { return new DynamicVar[] { new PowerVar<PlatingPower>((decimal)PlatingGain) }; }
        }

        public override async Task AfterRoomEntered(AbstractRoom room)
        {
            if (!(room is CombatRoom) || Owner == null || Owner.Creature == null || Owner.Creature.IsDead)
            {
                return;
            }
            Flash();
            Creature me = Owner.Creature;
            await VegetaPowerCmd.Apply<PlatingPower>(me, (decimal)PlatingGain, me, null, false);
        }
    }
}
