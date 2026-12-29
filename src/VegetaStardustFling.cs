using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace VegetaMod.VegetaCode.Cards.Token
{
    // Shown on the choose-a-card screen only (like Dragon Ball Wish: Restoration's choices); never put in a pile. Picking it only
    // tells VegetaGogetaStardustBreaker what to do. The damage on it is set from the Stardust Breaker that was played.
    public class VegetaStardustFling : VegetaGogetaCard
    {
        protected override IEnumerable<DynamicVar> CanonicalVars
        {
            get { return new DynamicVar[] { new VegetaChoiceDamage(24m, ValueProp.Move) }; }
        }

        public VegetaStardustFling()
            : base(0, CardType.Attack, TargetType.AnyEnemy)
        {
        }

        protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
        {
            return Task.CompletedTask;
        }
    }
}
