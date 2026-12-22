using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using VegetaMod.VegetaCode.Cards.Rare;
using VegetaMod.VegetaCode.Compatibility;
using VegetaMod.VegetaCode.Helpers;
using VegetaMod.VegetaCode.Cards.Uncommon;
using VegetaMod.VegetaCode.Patches;

namespace VegetaMod.VegetaCode.Cards
{
    public static class VegetaCardsIgnoranceBulmaBigBang
    {
        // ---------------- Ignorance
        public static Task Ignorance(CardModel card, PlayerChoiceContext ctx, CardPlay play)
        {
            Creature me = card.Owner.Creature;
            return VegetaPowerCmd.Apply<BufferPower>(ctx, me, card.DynamicVars["Buffer"].BaseValue, me, card);
        }

        // ---------------- Full Power Final Explosion
        public static async Task FullPower(CardModel card, PlayerChoiceContext ctx, CardPlay play)
        {
            await VegetaCardPlays.FullPowerFinalExplosion(card, ctx, play);
            Creature me = card.Owner.Creature;
            if (me == null || !me.IsAlive) { return; }
            await VegetaBetaCompat.DamageFromCard(ctx, me, 20m, (ValueProp)6, me, card, play);
            ICombatState fight = me.CombatState;
            if (fight == null) { return; }
            foreach (Player other in fight.Players.ToList())
            {
                if (other == null || other == card.Owner || other.Creature == null || !other.Creature.IsAlive) { continue; }
                await VegetaRunAndUiHooks.StrCtx(ctx, other.Creature, 2m, me, card, false);
            }
        }

        // ---------------- Big Bang Attack
        public static async Task BigBang(CardModel card, PlayerChoiceContext ctx, CardPlay play)
        {
            Creature target = play.Target;
            for (int round = 0; round < 20; round++)
            {
                if (target == null || !target.IsAlive) { break; }
                await DamageCmd.Attack(card.DynamicVars.Damage.BaseValue).FromVegetaCard(card, play).Targeting(target)
                    .WithHitFx(null, null, "blunt_attack.mp3").Execute(ctx);
                await PlayerCmd.GainStars(card.DynamicVars["Stars"].BaseValue, card.Owner);
                if (!target.IsDead) { break; }
                List<Creature> standing = card.CombatState.HittableEnemies.Where(e => e != null && e.IsAlive).ToList();
                if (standing.Count == 0) { break; }
                target = standing[card.Owner.RunState.Rng.Niche.NextInt(standing.Count)];
            }
        }

        public static Task Bulma(CardModel card, PlayerChoiceContext ctx, CardPlay play)
        {
            return PlayerCmd.GainStars(card.DynamicVars["Stars"].BaseValue, card.Owner);
        }
    }
}
