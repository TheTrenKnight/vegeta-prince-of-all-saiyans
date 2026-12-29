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
using VegetaMod.VegetaCode.Presentation;

namespace VegetaMod.VegetaCode.Cards.Token
{    // Vegito: made only by Potara Earrings (VegetaVegitoPower), always upgraded, removed when the fusion breaks.
    // The same rules and numbers as the Gogeta card it extends; its own name, text and art.
    public class VegetaVegitoStrike : VegetaGogetaStrike
    {
        protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
        {
            Creature me = Owner == null ? null : Owner.Creature;
            bool shown = VegetaVegitoPunch.Play(me);
            ulong start = Godot.Time.GetTicksMsec();
            VegetaRunUp.Go("VEGETAMOD-VEGETA_VEGITO_STRIKE", me, cardPlay);
            if (shown) { await VegetaFusionDance.Wait(VegetaVegitoPunch.HitAt); }
            AttackCommand attack = CommonActions.CardAttack(this, cardPlay, 1, null, null, null);
            if (shown) { attack = attack.WithNoAttackerAnim(); }
            await attack.Execute(choiceContext);
            if (shown) { await VegetaFusionDance.Wait(VegetaVegitoPunch.Length - (Godot.Time.GetTicksMsec() - start) / 1000f); }
        }
    }
}
