using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using VegetaMod.VegetaCode.Presentation;

namespace VegetaMod.VegetaCode.Cards
{
    public static class VegetaCounterBlastTarget
    {
        private static Creature s_blastTarget;

        public static async Task CounterBlastOne(CardModel card, PlayerChoiceContext ctx, CardPlay play)
        {
            Creature foe = play == null ? null : play.Target;
            if (foe != null && foe.IsAlive && foe.Monster != null)
            {
                await CreatureCmd.Stun(foe, (string)null);
            }
        }

        public static void RememberBlastTarget(CardPlay play)
        {
            s_blastTarget = play == null ? null : play.Target;
        }

        public static void KeepBlastTarget(List<Creature> targets)
        {
            Creature keep = s_blastTarget;
            s_blastTarget = null;
            if (targets == null || keep == null || !targets.Contains(keep)) { return; }
            targets.Clear();
            targets.Add(keep);
        }
    }
}
