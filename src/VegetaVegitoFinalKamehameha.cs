using System;
using VegetaMod.VegetaCode.Compatibility;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using BaseLib.Utils;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using VegetaMod.VegetaCode.Characters;
using VegetaMod.VegetaCode.Helpers;
using VegetaMod.VegetaCode.Powers;

namespace VegetaMod.VegetaCode.Cards.Token
{    // Vegito: made only by Potara Earrings (VegetaVegitoPower), always upgraded, removed when the fusion breaks.
    // The same rules and numbers as the Gogeta card it extends; its own name, text and art.
    // Final Kamehameha x100 (Gogeta: Big Bang Kamehameha x100), Super Saiyan 4 Vegito's move: deal 50 damage.
    public class VegetaVegitoFinalKamehameha : VegetaGogetaBigBangKamehameha
    {
        protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
        {
            if (Owner == null || Owner.Creature == null || CombatState == null) { return; }
            Creature foe = VegetaGogetaLimitUltraKamehameha.FarthestFoe(Owner.Creature);
            if (foe == null) { return; }
            bool shown = VegetaVegitoMoves2.Play(Owner.Creature, foe, VegetaVegitoMoves2.FinalK);
            ulong start = Godot.Time.GetTicksMsec();
            if (shown) { await VegetaFusionDance.Wait(VegetaVegitoMoves2.HitTime(Owner.Creature)); }
            AttackCommand attack = DamageCmd.Attack(DynamicVars.Damage.BaseValue).FromVegetaCard(this, cardPlay).TargetingAllOpponents(CombatState);
            if (shown) { attack = attack.WithNoAttackerAnim(); }
            await attack.Execute(choiceContext);
            if (shown) { await VegetaFusionDance.Wait(VegetaVegitoMoves2.Length(VegetaVegitoMoves2.FinalK) - (Godot.Time.GetTicksMsec() - start) / 1000f); }
        }    }
}
