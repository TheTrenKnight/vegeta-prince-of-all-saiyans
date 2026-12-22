using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using BaseLib.Utils;
using MegaCrit.Sts2.Core.Commands;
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
    public class VegetaVegitoSaiyanShield : VegetaGogetaSpiritFlare
    {
        protected override IEnumerable<DynamicVar> CanonicalVars
        {
            get { return new DynamicVar[] { new DynamicVar("Stars", 3m), new BlockVar(8m, ValueProp.Move) }; }
        }

        protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
        {
            if (Owner == null || Owner.Creature == null) { return; }
            bool shown = VegetaVegitoMoves.Play(Owner.Creature, null, VegetaVegitoMoves.Shield, false);
            ulong start = Godot.Time.GetTicksMsec();
            if (shown) { await VegetaFusionDance.Wait(VegetaVegitoMoves.ShieldBlockAt); }
            await CommonActions.CardBlock(this, cardPlay);
            await PlayerCmd.GainStars(DynamicVars["Stars"].BaseValue, Owner);
            if (shown) { await VegetaFusionDance.Wait(VegetaVegitoMoves.Length(VegetaVegitoMoves.Shield) - (Godot.Time.GetTicksMsec() - start) / 1000f); }
        }    }
}
