using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using VegetaMod.VegetaCode.Compatibility;

namespace VegetaMod.VegetaCode.Cards
{
    // Same hit as VegetaCardsGodKiInsightFinalFlash.FinalFlashPlay (one blast, lands at 3.45 s with the beam), but X = Energy spent.
    public static class VegetaFinalFlashEnergy
    {
        public static async Task FlashEnergyPlay(CardModel card, PlayerChoiceContext ctx, CardPlay cardPlay)
        {
            decimal damage = card.ResolveEnergyXValue() * card.DynamicVars["PerX"].BaseValue;
            if (damage <= 0m)
            {
                return;
            }
            await DamageCmd.Attack(damage).FromVegetaCard(card, cardPlay).TargetingAllOpponents(card.CombatState)
                .WithHitFx(null, null, null)
                .WithWaitBeforeHit(3.45f + VegetaMod.VegetaCode.Helpers.VegetaVoiceLanguage.FlashExtra, 3.45f + VegetaMod.VegetaCode.Helpers.VegetaVoiceLanguage.FlashExtra)
                .Execute(ctx);
        }

        public static bool Yes(CardModel card) { return true; }

        public static bool No(CardModel card) { return false; }

        public static int ThreeKi(CardModel card) { return 3; }
    }
}
