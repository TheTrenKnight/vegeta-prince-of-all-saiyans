using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using VegetaMod.VegetaCode.Helpers;
using VegetaMod.VegetaCode.Powers;
using VegetaMod.VegetaCode.Ego;

namespace VegetaMod.VegetaCode.Cards
{
    public static class VegetaAwakeningCard
    {
        public const int AwakeningPride = 2;

        // replaces VegetaFormPlays.Awakening (was: Apply VegetaAwakeningToTheDivineRealmPower 5 = 1 Pride per turn for 5 turns)
        public static Task Awakening(CardModel card, PlayerChoiceContext ctx, CardPlay play)
        {
            return VegetaSaiyanPrideHandler.AddProgressAndResolve(ctx, card.Owner, card, AwakeningPride);
        }

        // replaces VegetaFormPlays.AwakeningUpgrade (was: -1 Energy and Innate)
    }
}
