using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace VegetaMod.VegetaCode.Cards.Token
{
    // Shown on the choose-a-card screen only; never put in a pile (see VegetaStardustFling).
    public class VegetaStardustScatter : VegetaGogetaCard
    {
        protected override IEnumerable<DynamicVar> CanonicalVars
        {
            get { return new DynamicVar[] { new VegetaChoiceDamage(12m, ValueProp.Move) }; }
        }

        public VegetaStardustScatter()
            : base(0, CardType.Attack, TargetType.AllEnemies)
        {
        }

        protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
        {
            return Task.CompletedTask;
        }
    }
}
