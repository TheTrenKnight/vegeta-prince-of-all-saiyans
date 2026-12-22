using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;

namespace VegetaMod.VegetaCode.Cards.Token
{
    public class VegetaRestorationHeal : VegetaCard
    {
        public override bool CanBeGeneratedInCombat { get { return false; } }

        public override bool CanBeGeneratedByModifiers { get { return false; } }

        protected override IEnumerable<DynamicVar> CanonicalVars
        {
            get { return new DynamicVar[] { new DynamicVar("Heal", 5m) }; }
        }

        public VegetaRestorationHeal()
            : base(0, CardType.Skill, CardRarity.Token, TargetType.Self)
        {
        }

        protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
        {
            return Task.CompletedTask;
        }
    }
}
