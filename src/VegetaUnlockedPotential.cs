using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using VegetaMod.VegetaCode.Helpers;

namespace VegetaMod.VegetaCode.Cards.Event
{
    // Unlocked Potential: the Elder Kai's Unlock Ability, from the "Meeting the Elder Kai" event only (Event rarity).
    public class VegetaUnlockedPotential : VegetaCard
    {
        public override IEnumerable<CardKeyword> CanonicalKeywords { get { return new CardKeyword[] { CardKeyword.Innate }; } }

        protected override IEnumerable<DynamicVar> CanonicalVars { get { return new DynamicVar[] { new DynamicVar("Strength", 2m) }; } }

        public override bool CanBeGeneratedInCombat { get { return false; } }

        public override bool CanBeGeneratedByModifiers { get { return false; } }

        public VegetaUnlockedPotential()
            : base(0, CardType.Power, CardRarity.Event, TargetType.Self)
        {
        }

        protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
        {
            if (Owner == null || Owner.Creature == null) { return; }
            await VegetaPowerCmd.Apply<StrengthPower>(choiceContext, Owner.Creature, DynamicVars["Strength"].BaseValue, Owner.Creature, this);
        }

        protected override void OnUpgrade()
        {
            DynamicVars["Strength"].UpgradeValueBy(1m);
        }
    }
}
