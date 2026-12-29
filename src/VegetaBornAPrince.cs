using System.Collections.Generic;
using VegetaMod.VegetaCode.Compatibility;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using VegetaMod.VegetaCode.Powers;
using VegetaMod.VegetaCode.Presentation;
using VegetaMod.VegetaCode.Forms;

namespace VegetaMod.VegetaCode.Cards.Ancient
{
    // Skill, 1 Energy: gain 4 Ki; the first time this copy is played each turn, also 1 Saiyan Supremacy; returns to the Hand like
    // Charge Ki. Upgrade: Innate (Charge Ki's upgrade). Counts as Charge Ki where a form moves Charge Ki to the Hand
    // (VegetaFormRetrieval.RetrieveChargeKi) and for the charge aura and pose (VegetaTurnEndFix, VegetaFxKit).
    public class VegetaBornAPrince : VegetaCard, IVegetaResultPile
    {
        private int _supremacyTurn = -1;

        protected override void AfterCloned()
        {
            base.AfterCloned();
            _supremacyTurn = -1;
        }

        protected override IEnumerable<DynamicVar> CanonicalVars { get { return new DynamicVar[] { new DynamicVar("Stars", 4m), new DynamicVar("Supremacy", 1m) }; } }

        protected override IEnumerable<IHoverTip> ExtraHoverTips { get { return new IHoverTip[] { HoverTipFactory.FromPower<VegetaSaiyanSupremacyPower>() }; } }

        public VegetaBornAPrince()
            : base(1, CardType.Skill, CardRarity.Ancient, TargetType.Self)
        {
        }

        protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
        {
            await VegetaCardMoves.ChargeKi(this, choiceContext, cardPlay);
            Creature me = Owner == null ? null : Owner.Creature;
            int turn = Owner == null || Owner.PlayerCombatState == null ? -1 : Owner.PlayerCombatState.TurnNumber;
            if (me == null || me.CombatState == null || turn < 0 || turn == _supremacyTurn)
            {
                return;
            }
            _supremacyTurn = turn;
            await VegetaSaiyanSupremacyPower.TryGrantSupremacyAsync(choiceContext, Owner, DynamicVars["Supremacy"].IntValue, this);
        }

        protected override void OnUpgrade()
        {
            AddKeyword(CardKeyword.Innate);
        }

        public PileType VegetaResultPile => PileType.Hand;   // the pile after a play
    }
}
