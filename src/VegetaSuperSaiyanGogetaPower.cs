using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using VegetaMod.VegetaCode.Characters;
using VegetaMod.VegetaCode.Helpers;

namespace VegetaMod.VegetaCode.Powers
{
    public class VegetaSuperSaiyanGogetaPower : VegetaPower
    {
        public const int StrengthBonus = 6;
        public const int DexterityBonus = 3;

        private int _strength;
        private int _dexterity;

        // set once the next-turn choice of Super Saiyan 4 Gogeta / Gogeta Blue has been offered
        public bool ChoiceOffered;

        public override PowerType Type { get { return PowerType.Buff; } }

        public override PowerStackType StackType { get { return PowerStackType.Single; } }

        protected override IEnumerable<DynamicVar> CanonicalVars
        {
            get { return new DynamicVar[] { new DynamicVar("Strength", StrengthBonus), new DynamicVar("Dexterity", DexterityBonus) }; }
        }

        public override async Task BeforeApplied(Creature target, decimal amount, Creature applier, CardModel cardSource)
        {
            await VegetaFusedForms.TakeOthersOff(target, VegetaFusedForms.Super);
            int s0 = Stat(target, true), d0 = Stat(target, false);
            await VegetaPowerCmd.Apply<StrengthPower>(target, (decimal)StrengthBonus, target, cardSource, false);
            await VegetaPowerCmd.Apply<DexterityPower>(target, (decimal)DexterityBonus, target, cardSource, false);
            _strength = Stat(target, true) - s0;
            _dexterity = Stat(target, false) - d0;
        }

        public override Task AfterApplied(Creature applier, CardModel cardSource)
        {
            Creature me = Owner;
            VegetaFormVisuals.Refresh(me); VegetaMod.VegetaCode.Characters.VegetaGogetaStandIn.Apply(me);
            Flare(me);
            return Task.CompletedTask;
        }

        public override async Task AfterRemoved(Creature oldOwner)
        {
            if (oldOwner == null) { return; }
            await TakeBack(oldOwner, true, _strength);
            await TakeBack(oldOwner, false, _dexterity);
            VegetaFormVisuals.Refresh(oldOwner); VegetaMod.VegetaCode.Characters.VegetaGogetaStandIn.Apply(oldOwner);
        }

        public static int Stat(Creature c, bool strength)
        {
            PowerModel p = strength ? (PowerModel)c.GetPower<StrengthPower>() : (PowerModel)c.GetPower<DexterityPower>();
            return p == null ? 0 : p.Amount;
        }

        public static async Task TakeBack(Creature me, bool strength, int amount)
        {
            if (amount == 0) { return; }
            if (strength) { await VegetaMod.VegetaCode.Patches.VegetaRunAndUiHooks.Str(me, (decimal)(-amount), me, null, false); }
            else { await VegetaMod.VegetaCode.Patches.VegetaRunAndUiHooks.Dex(me, (decimal)(-amount), me, null, false); }
        }

        // the transformation aura, flared toward Super Saiyan gold (the Super Saiyan 4 / Blue forms flare their own colour)
        private static void Flare(Creature me) { Flare(me, VegetaAuraForm.SuperSaiyan1); }

        // the form's lasting aura (VegetaFusedAura): a brighter burst blending into the new form's colour, then it stays while he
        // holds the form.
        public static void Flare(Creature me, VegetaAuraForm form)
        {
            VegetaMod.VegetaCode.Cards.Token.VegetaGogetaCard.FusedFlare(me, true);
        }
    }
}
