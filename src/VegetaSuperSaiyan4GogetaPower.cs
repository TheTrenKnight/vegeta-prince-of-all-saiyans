using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using VegetaMod.VegetaCode.Characters;
using VegetaMod.VegetaCode.Helpers;

namespace VegetaMod.VegetaCode.Powers
{
    // Super Saiyan 4 Gogeta: one of the two forms offered the turn after Super Saiyan Gogeta.
    public class VegetaSuperSaiyan4GogetaPower : VegetaPower
    {
        public const int StrengthBonus = 10;
        public const int DexterityBonus = 5;
        public const int StrengthInAll = 16;
        public const int DexterityInAll = 8;

        private int _strength;
        private int _dexterity;

        public override PowerType Type { get { return PowerType.Buff; } }

        public override PowerStackType StackType { get { return PowerStackType.Single; } }

        protected override IEnumerable<DynamicVar> CanonicalVars
        {
            get { return new DynamicVar[] { new DynamicVar("Strength", StrengthInAll), new DynamicVar("Dexterity", DexterityInAll) }; }
        }

        public override async Task BeforeApplied(Creature target, decimal amount, Creature applier, CardModel cardSource)
        {
            await VegetaFusedForms.TakeOthersOff(target, VegetaFusedForms.Ssj4);
            int s0 = VegetaSuperSaiyanGogetaPower.Stat(target, true), d0 = VegetaSuperSaiyanGogetaPower.Stat(target, false);
            await VegetaPowerCmd.Apply<StrengthPower>(target, (decimal)StrengthBonus, target, cardSource, false);
            await VegetaPowerCmd.Apply<DexterityPower>(target, (decimal)DexterityBonus, target, cardSource, false);
            _strength = VegetaSuperSaiyanGogetaPower.Stat(target, true) - s0;
            _dexterity = VegetaSuperSaiyanGogetaPower.Stat(target, false) - d0;
        }

        public override Task AfterApplied(Creature applier, CardModel cardSource)
        {
            VegetaFormVisuals.Refresh(Owner); VegetaMod.VegetaCode.Characters.VegetaGogetaStandIn.Apply(Owner);
            VegetaSuperSaiyanGogetaPower.Flare(Owner, VegetaAuraForm.SuperSaiyan4);
            return Task.CompletedTask;
        }

        public override async Task AfterRemoved(Creature oldOwner)
        {
            if (oldOwner == null) { return; }
            await VegetaSuperSaiyanGogetaPower.TakeBack(oldOwner, true, _strength);
            await VegetaSuperSaiyanGogetaPower.TakeBack(oldOwner, false, _dexterity);
            VegetaFormVisuals.Refresh(oldOwner); VegetaMod.VegetaCode.Characters.VegetaGogetaStandIn.Apply(oldOwner);
        }

        // his own cards costing 2+ Energy, in hand or being played, cost 1 less
        public override bool TryModifyEnergyCostInCombat(CardModel card, decimal originalCost, out decimal modifiedCost)
        {
            modifiedCost = originalCost;
            Creature mine = card == null || card.Owner == null ? null : card.Owner.Creature;
            if (mine == null || mine != Owner || card.Pile == null || (card.Pile.Type != PileType.Hand && card.Pile.Type != PileType.Play)
                || card.EnergyCost.CostsX || originalCost < 2m)
            {
                return false;
            }
            modifiedCost = originalCost - 1m;
            return true;
        }
    }
}
