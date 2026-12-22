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
    // God Final Kamehameha (Gogeta: Limit Ultra Kamehameha), Vegito Blue's ultimate: X Ki, deal 30 damage plus 7 per Ki spent.
    public class VegetaVegitoGodFinalKamehameha : VegetaGogetaLimitUltraKamehameha
    {
        protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
        {
            Creature me = Owner == null ? null : Owner.Creature;
            if (me == null || CombatState == null) { return; }
            Creature foe = FarthestFoe(me);
            if (foe == null) { return; }
            int spent = Math.Max(0, ResolveStarXValue());
            decimal damage = DynamicVars.Damage.BaseValue + DynamicVars["KiDamage"].BaseValue * spent;
            bool shown = foe.IsAlive && VegetaVegitoMoves2.Play(me, foe, VegetaVegitoMoves2.GodFinalK);
            ulong start = Godot.Time.GetTicksMsec();
            if (shown) { await VegetaFusionDance.Wait(VegetaVegitoMoves2.HitTime(me)); }
            {
                AttackCommand attack = DamageCmd.Attack(damage).FromVegetaCard(this, cardPlay).TargetingAllOpponents(CombatState);
                if (shown) { attack = attack.WithNoAttackerAnim(); }
                await attack.Execute(choiceContext);
            }
            if (shown) { await VegetaFusionDance.Wait(VegetaVegitoMoves2.Length(VegetaVegitoMoves2.GodFinalK) - (Godot.Time.GetTicksMsec() - start) / 1000f); }
        }    }
}
