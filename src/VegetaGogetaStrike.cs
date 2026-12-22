using System.Collections.Generic;
using System.Threading.Tasks;
using BaseLib.Utils;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace VegetaMod.VegetaCode.Cards.Token
{
    // Deal 6 damage (upgraded 9). Made only by Metamoran Fusion (VegetaGogetaPower), always upgraded.
    public class VegetaGogetaStrike : VegetaGogetaCard
    {
        protected override HashSet<CardTag> CanonicalTags { get { return new HashSet<CardTag> { CardTag.Strike }; } }

        protected override IEnumerable<DynamicVar> CanonicalVars
        {
            get { return new DynamicVar[] { new DamageVar(6m, ValueProp.Move) }; }
        }

        public VegetaGogetaStrike()
            : base(1, CardType.Attack, TargetType.AnyEnemy)
        {
        }

        protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
        {
            await CommonActions.CardAttack(this, cardPlay, 1, null, null, null).Execute(choiceContext);
        }

        protected override void OnUpgrade()
        {
            DynamicVars.Damage.UpgradeValueBy(3m);
        }
    }
}
