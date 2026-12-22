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
    public class VegetaVegitoSavageCounter : VegetaGogetaPunisherShield
    {
        protected override IEnumerable<DynamicVar> CanonicalVars
        {
            get { return new DynamicVar[] { new BlockVar(7m, ValueProp.Move), new DamageVar(7m, ValueProp.Move), new PowerVar<ReflectPower>(1m) }; }
        }

        public override int CanonicalStarCost { get { return -1; } }

        private const float Guard = 0.4f;

        protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
        {
            Creature me = Owner == null ? null : Owner.Creature;
            Creature foe = cardPlay.Target;
            if (me == null) { return; }
            bool shown = foe != null && foe.IsAlive && VegetaVegitoMoves2.Play(me, foe, VegetaVegitoMoves2.Savage);
            if (!shown) { BlockPose(me, Guard); }
            ulong start = Godot.Time.GetTicksMsec();
            if (shown) { await VegetaFusionDance.Wait(VegetaVegitoMoves2.SavageBlockAt); }
            await CommonActions.CardBlock(this, cardPlay);
            await VegetaPowerCmd.Apply<ReflectPower>(choiceContext, me, DynamicVars["ReflectPower"].BaseValue, me, this);
            await VegetaFusionDance.Wait(shown ? VegetaVegitoMoves2.SavageHitAt - (Godot.Time.GetTicksMsec() - start) / 1000f : Guard + 0.12f);
            if (foe != null && foe.IsAlive)
            {
                AttackCommand attack = CommonActions.CardAttack(this, cardPlay, 1, null, null, null);
                if (shown) { attack = attack.WithNoAttackerAnim(); }
                await attack.Execute(choiceContext);
            }
            if (shown) { await VegetaFusionDance.Wait(VegetaVegitoMoves2.Length(VegetaVegitoMoves2.Savage) - (Godot.Time.GetTicksMsec() - start) / 1000f); }
        }    }
}
