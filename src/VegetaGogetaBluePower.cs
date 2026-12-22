using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using VegetaMod.VegetaCode.Characters;
using VegetaMod.VegetaCode.Helpers;

namespace VegetaMod.VegetaCode.Powers
{
    // Gogeta Blue: one of the two forms offered the turn after Super Saiyan Gogeta.
    public class VegetaGogetaBluePower : VegetaPower
    {
        public const int StrengthBonus = 12;
        public const int DexterityBonus = 6;
        public const int StrengthInAll = 18;
        public const int DexterityInAll = 9;
        public const int KiPerTurn = 2;

        private int _strength;
        private int _dexterity;

        public override PowerType Type { get { return PowerType.Buff; } }

        public override PowerStackType StackType { get { return PowerStackType.Single; } }

        protected override IEnumerable<DynamicVar> CanonicalVars
        {
            get { return new DynamicVar[] { new DynamicVar("Strength", StrengthInAll), new DynamicVar("Dexterity", DexterityInAll), new DynamicVar("Stars", KiPerTurn) }; }
        }

        public override async Task BeforeApplied(Creature target, decimal amount, Creature applier, CardModel cardSource)
        {
            await VegetaFusedForms.TakeOthersOff(target, VegetaFusedForms.Blue);
            int s0 = VegetaSuperSaiyanGogetaPower.Stat(target, true), d0 = VegetaSuperSaiyanGogetaPower.Stat(target, false);
            await VegetaPowerCmd.Apply<StrengthPower>(target, (decimal)StrengthBonus, target, cardSource, false);
            await VegetaPowerCmd.Apply<DexterityPower>(target, (decimal)DexterityBonus, target, cardSource, false);
            _strength = VegetaSuperSaiyanGogetaPower.Stat(target, true) - s0;
            _dexterity = VegetaSuperSaiyanGogetaPower.Stat(target, false) - d0;
        }

        public override Task AfterApplied(Creature applier, CardModel cardSource)
        {
            VegetaFormVisuals.Refresh(Owner); VegetaMod.VegetaCode.Characters.VegetaGogetaStandIn.Apply(Owner);
            VegetaSuperSaiyanGogetaPower.Flare(Owner, VegetaAuraForm.SuperSaiyanBlue);
            return Task.CompletedTask;
        }

        public override async Task AfterRemoved(Creature oldOwner)
        {
            if (oldOwner == null) { return; }
            await VegetaSuperSaiyanGogetaPower.TakeBack(oldOwner, true, _strength);
            await VegetaSuperSaiyanGogetaPower.TakeBack(oldOwner, false, _dexterity);
            VegetaFormVisuals.Refresh(oldOwner); VegetaMod.VegetaCode.Characters.VegetaGogetaStandIn.Apply(oldOwner);
        }

        public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
        {
            if (Owner == null || Owner.IsDead || player != Owner.Player) { return; }
            Flash();
            await PlayerCmd.GainStars((decimal)KiPerTurn, player);
        }
    }
}
