using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace VegetaMod.VegetaCode.Cards.Token
{
    public class VegetaVegitoFlashFocus : VegetaGogetaCard
    {
        protected override IEnumerable<DynamicVar> CanonicalVars
        {
            get { return new DynamicVar[] { new VegetaChoiceDamage(24m, ValueProp.Move) }; }
        }

        public VegetaVegitoFlashFocus()
            : base(0, CardType.Attack, TargetType.AnyEnemy)
        {
        }

        protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
        {
            return Task.CompletedTask;
        }
    }
}