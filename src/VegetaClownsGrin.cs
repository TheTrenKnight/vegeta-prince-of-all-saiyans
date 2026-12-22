using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace VegetaMod.VegetaCode.Cards.Curse
{
    // That Clown's Grin: the curse that comes with the Potara Earrings ("the last thing you want is to share bodies with that
    // clown").
    public class VegetaClownsGrin : VegetaCard
    {
        public const int Less = 2;

        public override IEnumerable<CardKeyword> CanonicalKeywords { get { return new CardKeyword[] { CardKeyword.Unplayable }; } }

        public override bool CanBeGeneratedInCombat { get { return false; } }

        public override bool CanBeGeneratedByModifiers { get { return false; } }

        public VegetaClownsGrin()
            : base(-1, CardType.Curse, CardRarity.Curse, TargetType.None)
        {
        }

        protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
        {
            return Task.CompletedTask;
        }

        public override decimal ModifyDamageAdditive(Creature target, decimal amount, ValueProp props, Creature dealer, CardModel cardSource, CardPlay cardPlay)
        {
            if (Pile == null || Pile.Type != PileType.Hand || Owner == null || dealer == null || dealer != Owner.Creature) { return 0m; }
            if (!ValuePropExtensions.IsPoweredAttack(props) || cardSource == null || cardSource.Type != CardType.Attack) { return 0m; }
            return -Less;
        }
    }
}
