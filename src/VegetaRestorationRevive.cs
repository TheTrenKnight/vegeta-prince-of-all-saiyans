using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;

namespace VegetaMod.VegetaCode.Cards.Token
{
    public class VegetaRestorationRevive : VegetaCard
    {
        public override bool CanBeGeneratedInCombat { get { return false; } }

        public override bool CanBeGeneratedByModifiers { get { return false; } }

        protected override IEnumerable<DynamicVar> CanonicalVars
        {
            get { return new DynamicVar[] { new DynamicVar("Percent", 25m) }; }
        }

        public VegetaRestorationRevive()
            : base(0, CardType.Skill, CardRarity.Token, TargetType.Self)
        {
        }

        protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
        {
            return Task.CompletedTask;
        }
    }
}
