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
    public class VegetaVegitoSpiritSword : VegetaGogetaRisingVortex
    {
        public override int CanonicalStarCost { get { return 2; } }

        protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
        {
            Creature me = Owner == null ? null : Owner.Creature;
            Creature foe = cardPlay.Target;
            if (me == null || foe == null) { return; }
            bool attacking = foe.Monster != null && foe.Monster.IntendsToAttack;
            int set = VegetaVegitoSwords.SetOf(me);
            bool shown = VegetaVegitoSwords.Play(me, foe, null, VegetaVegitoSwords.SpiritSword, set);
            ulong start = Godot.Time.GetTicksMsec();
            int hits = HitsNow(cardPlay, DynamicVars["Repeat"].IntValue);
            for (int i = 0; i < hits; i++)
            {
                if (shown) { float at = VegetaVegitoSwords.HitTime(VegetaVegitoSwords.SpiritSword, set, Math.Min(i, VegetaVegitoSwords.Hits(VegetaVegitoSwords.SpiritSword) - 1)) + 0.12f * Math.Max(0, i + 1 - VegetaVegitoSwords.Hits(VegetaVegitoSwords.SpiritSword)); await VegetaFusionDance.Wait(at - (Godot.Time.GetTicksMsec() - start) / 1000f); }
                if (foe.IsDead) { break; }
                await CommonActions.CardAttack(this, cardPlay, 1, null, null, null).WithNoAttackerAnim().Execute(choiceContext);
            }
            if (attacking && foe.IsAlive) { await CreatureCmd.Stun(foe, (string)null); }
            if (shown) { await VegetaFusionDance.Wait(VegetaVegitoSwords.Length(VegetaVegitoSwords.SpiritSword, set) - (Godot.Time.GetTicksMsec() - start) / 1000f); }
        }    }
}
