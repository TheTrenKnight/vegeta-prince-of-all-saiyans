using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using VegetaMod.VegetaCode.Helpers;
using VegetaMod.VegetaCode.Powers;
using VegetaMod.VegetaCode.Patches;

namespace VegetaMod.VegetaCode.Cards
{
    // VegetaCardsTamagamiRestorationInterrogation.DarkBalls is forwarded here.
    public static class VegetaBlackStarBallsPlay
    {
        public static async Task BlackStarBalls(CardModel card, PlayerChoiceContext ctx, CardPlay play)
        {
            Creature me = card.Owner.Creature;
            int n = VegetaCardsTamagamiRestorationInterrogation.Balls(me) + 1;
            if (n > VegetaCardsTamagamiRestorationInterrogation.MaxBalls) { return; }
            await VegetaPowerCmd.Apply<VegetaBlackStarDragonBallsPower>(ctx, me, 1m, me, card, false);
            await VegetaPowerCmd.Apply<VegetaOverwhelmingEvilPower>(ctx, me, (decimal)n, me, card, false);
            if (me.IsAlive) { await VegetaRunAndUiHooks.StrCtx(ctx, me, 1m, me, card, false); }
        }
    }
}
