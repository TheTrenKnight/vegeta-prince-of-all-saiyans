using System;
using VegetaMod.VegetaCode.Compatibility;
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using VegetaMod.VegetaCode.Characters;

namespace VegetaMod.VegetaCode.Cards.Token
{
    // Playing it flares the Ki charge aura, like Vegeta's Charge Ki.
    public class VegetaGogetaChargeKi : VegetaGogetaCard, IVegetaResultPile
    {
        protected override IEnumerable<DynamicVar> CanonicalVars { get { return new DynamicVar[] { new DynamicVar("Stars", 3m) }; } }

        public VegetaGogetaChargeKi()
            : base(1, CardType.Skill, TargetType.Self)
        {
        }

        protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
        {
            Flare(Owner == null ? null : Owner.Creature);
            return VegetaCardMoves.ChargeKi(this, choiceContext, cardPlay);
        }

        protected override void OnUpgrade()
        {
            AddKeyword(CardKeyword.Innate);
        }

        public PileType VegetaResultPile => PileType.Hand;   // the pile after a play

        // the burst in his current form's colour on his lasting aura (VegetaFusedAura); base form: white, then gone
        private static void Flare(Creature me)
        {
            FusedFlare(me, false);
        }
    }
}
