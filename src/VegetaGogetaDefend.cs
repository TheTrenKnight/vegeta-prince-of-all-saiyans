using System.Collections.Generic;
using System.Threading.Tasks;
using BaseLib.Utils;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace VegetaMod.VegetaCode.Cards.Token
{
    // Gain 5 Block (upgraded 8). Made only by Metamoran Fusion (VegetaGogetaPower), always upgraded.
    public class VegetaGogetaDefend : VegetaGogetaCard
    {
        protected override HashSet<CardTag> CanonicalTags { get { return new HashSet<CardTag> { CardTag.Defend }; } }

        protected override IEnumerable<DynamicVar> CanonicalVars
        {
            get { return new DynamicVar[] { new BlockVar(5m, ValueProp.Move) }; }
        }

        public VegetaGogetaDefend()
            : base(1, CardType.Skill, TargetType.Self)
        {
        }

        protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
        {
            // his block pose: arms crossed for 0.5 s with lead-in / lead-out frames
            BlockPose(Owner == null ? null : Owner.Creature, 0.5f);
            await CommonActions.CardBlock(this, cardPlay);
        }

        protected override void OnUpgrade()
        {
            DynamicVars.Block.UpgradeValueBy(3m);
        }
    }
}
