using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Rooms;
using VegetaMod.VegetaCode.Powers;

namespace VegetaMod.VegetaCode.Cards.Event
{
    // Potara Earrings: the "Meeting the Elder Kai" event's reward, nowhere else (Event rarity).
    public class VegetaPotaraEarrings : VegetaCard
    {
        public override IEnumerable<CardKeyword> CanonicalKeywords { get { return new CardKeyword[] { CardKeyword.Exhaust }; } }

        public override bool CanBeGeneratedInCombat { get { return false; } }

        public override bool CanBeGeneratedByModifiers { get { return false; } }

        protected override IEnumerable<DynamicVar> CanonicalVars
        {
            get
            {
                return new DynamicVar[]
                {
                    new DynamicVar("HpBonus", VegetaGogetaPower.HpBonus),
                    new DynamicVar("Strength", VegetaGogetaPower.StrengthBonus),
                    new DynamicVar("Dexterity", VegetaGogetaPower.DexterityBonus),
                    new DynamicVar("Turns", VegetaGogetaPower.Turns)
                };
            }
        }

        public VegetaPotaraEarrings()
            : base(3, CardType.Skill, CardRarity.Event, TargetType.Self)
        {
        }

        protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
        {
            return VegetaVegitoPower.FuseVegito(this, choiceContext);
        }

        protected override void OnUpgrade()
        {
            EnergyCost.UpgradeBy(-1);
        }

        public override Task AfterCombatEnd(CombatRoom room)
        {
            return VegetaGogetaPower.CombatOver(Owner == null ? null : Owner.Creature);
        }
    }
}
