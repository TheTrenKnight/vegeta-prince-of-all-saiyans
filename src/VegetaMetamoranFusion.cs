using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Rooms;
using VegetaMod.VegetaCode.Powers;

namespace VegetaMod.VegetaCode.Cards.Event
{
    // Metamoran Fusion: the Metamoran Training event's reward, nowhere else (Event rarity).
    public class VegetaMetamoranFusion : VegetaCard
    {
        public override IEnumerable<CardKeyword> CanonicalKeywords { get { return new CardKeyword[] { CardKeyword.Exhaust }; } }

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

        public VegetaMetamoranFusion()
            : base(3, CardType.Skill, CardRarity.Event, TargetType.Self)
        {
        }

        protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
        {
            return VegetaGogetaPower.Fuse(this, choiceContext);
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
