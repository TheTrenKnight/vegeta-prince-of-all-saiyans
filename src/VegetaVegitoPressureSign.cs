using System;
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
    public class VegetaVegitoPressureSign : VegetaGogetaKeepUp
    {
        protected override IEnumerable<DynamicVar> CanonicalVars
        {
            get { return new DynamicVar[] { new DamageVar(6m, ValueProp.Move), new DynamicVar("Repeat", 2m), new PowerVar<WeakPower>(1m), new CardsVar(1) }; }
        }

        protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
        {
            Creature me = Owner == null ? null : Owner.Creature;
            Creature foe = cardPlay.Target;
            if (me == null || foe == null) { return; }
            bool shown = VegetaVegitoMoves2.Play(me, foe, VegetaVegitoMoves2.Pressure);
            ulong start = Godot.Time.GetTicksMsec();
            if (shown) { await VegetaFusionDance.Wait(VegetaVegitoMoves2.PressureWeakAt); }
            await VegetaPowerCmd.Apply<WeakPower>(choiceContext, foe, DynamicVars.Weak.BaseValue, me, this);
            int hits = HitsNow(cardPlay, DynamicVars["Repeat"].IntValue);
            for (int i = 0; i < hits; i++)
            {
                if (shown) { await VegetaFusionDance.Wait(VegetaVegitoMoves2.PressureHit(Math.Min(i, 1)) + 0.14f * Math.Max(0, i - 1) - (Godot.Time.GetTicksMsec() - start) / 1000f); }
                if (foe.IsDead) { break; }
                AttackCommand attack = CommonActions.CardAttack(this, cardPlay, 1, null, null, null);
                if (shown) { attack = attack.WithNoAttackerAnim(); }
                await attack.Execute(choiceContext);
            }
            if (shown) { await VegetaFusionDance.Wait(VegetaVegitoMoves2.Length(VegetaVegitoMoves2.Pressure) - (Godot.Time.GetTicksMsec() - start) / 1000f); }
            await CardPileCmd.Draw(choiceContext, DynamicVars["Cards"].BaseValue, Owner, false);
        }    }
}
