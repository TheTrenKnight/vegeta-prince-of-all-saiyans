using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BaseLib.Utils;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Enchantments;
using MegaCrit.Sts2.Core.Models.Powers;
using VegetaMod.VegetaCode.Cards.Ancient;
using VegetaMod.VegetaCode.Cards.Basic;
using VegetaMod.VegetaCode.Cards.Common;
using VegetaMod.VegetaCode.Cards.Rare;
using VegetaMod.VegetaCode.Cards.Token;
using VegetaMod.VegetaCode.Cards.Uncommon;
using VegetaMod.VegetaCode.Helpers;
using VegetaMod.VegetaCode.Powers;
using VegetaMod.VegetaCode.Patches;

namespace VegetaMod.VegetaCode.Cards
{
    public static class VegetaCardsPrinceStepRoarAlienWorld
    {
        private static int OtherHandCards(CardModel card)
        {
            Player p = card.Owner;
            if (p == null || p.PlayerCombatState == null || p.PlayerCombatState.Hand == null) { return 0; }
            return p.PlayerCombatState.Hand.Cards.Count(c => c != card);
        }

        // ---------------- Prince's Step
        public static bool PrinceStepReady(CardModel card, bool baseOk)
        {
            return baseOk && (card.IsUpgraded || OtherHandCards(card) > 0);
        }

        public static async Task PrinceStep(CardModel card, PlayerChoiceContext ctx, CardPlay play)
        {
            if (!card.IsUpgraded && OtherHandCards(card) > 0)
            {
                foreach (CardModel c in (await VegetaBasics.DiscardFromHand(ctx, card.Owner, 1, card)).ToList()) { await CardCmd.Discard(ctx, c); }
            }
            Creature me = card.Owner.Creature;
            await VegetaPowerCmd.Apply<VegetaPrincesStepPower>(ctx, me, 1m, me, card);
        }

        // ---------------- Roar
        public static async Task Roar(CardModel card, PlayerChoiceContext ctx, CardPlay play)
        {
            if (card.CombatState != null)
            {
                foreach (Creature foe in card.CombatState.HittableEnemies.ToList())
                {
                    if (foe != null && foe.IsAlive && foe.HasPower<ArtifactPower>()) { await PowerCmd.Remove<ArtifactPower>(foe); }
                }
            }
            await PlayerCmd.GainStars(card.DynamicVars["Stars"].BaseValue, card.Owner);
        }

        // ---------------- Alien World
        public static async Task AlienWorld(CardModel card, PlayerChoiceContext ctx, CardPlay play)
        {
            IEnumerable<CardModel> drawn = await CardPileCmd.Draw(ctx, card.DynamicVars["Draw"].BaseValue, card.Owner, false);
            if (drawn == null) { return; }
            EnchantmentModel test = ModelDb.Enchantment<Slither>();
            foreach (CardModel c in drawn.ToList())
            {
                if (c == null || !test.CanEnchant(c)) { continue; }
                Slither s = CardCmd.Enchant<Slither>(c, 1m);
                if (s != null) { await s.AfterCardDrawn(ctx, c, false); }   // reroll the cost now, as if drawn with it
            }
        }

        // ---------------- Strange Coupling

        public static async Task StrangeCoupling(CardModel card, PlayerChoiceContext ctx, CardPlay play)
        {
            await CommonActions.CardBlock(card, play);
            Player owner = card.Owner;
            EnchantmentModel test = ModelDb.Enchantment<Sharp>();
            if (owner.PlayerCombatState == null || !owner.PlayerCombatState.Hand.Cards.Any(c => c != card && test.CanEnchant(c))) { return; }
            IEnumerable<CardModel> picked = await CardSelectCmd.FromHand(ctx, owner, new CardSelectorPrefs(CardSelectorPrefs.EnchantSelectionPrompt, 1), c => c != card && test.CanEnchant(c), card);
            foreach (CardModel c in picked.ToList()) { CardCmd.Enchant<Sharp>(c, 2m); }
        }

        // ---------------- Unshakeable Willpower
        public static async Task Willpower(CardModel card, PlayerChoiceContext ctx, CardPlay play)
        {
            await CommonActions.CardBlock(card, play);
            Creature me = card.Owner.Creature;
            await VegetaPowerCmd.Apply<ArtifactPower>(ctx, me, card.DynamicVars["Artifact"].BaseValue, me, card, false);
        }
    }
}
