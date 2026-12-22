using System.Collections.Generic;
using System.Threading.Tasks;
using BaseLib.Utils;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using VegetaMod.VegetaCode.Helpers;

namespace VegetaMod.VegetaCode.Cards
{
    public static class VegetaCardsOutingExtenderKiBlast
    {
        // ---------------- Family Outing
        public static Task Outing(CardModel card, PlayerChoiceContext ctx, CardPlay play)
        {
            Creature me = card.Owner.Creature;
            return VegetaPowerCmd.Apply<BufferPower>(ctx, me, card.DynamicVars["BufferPower"].BaseValue, me, card, false);
        }

        // ---------------- Combo Extender
        public static async Task Extender(CardModel card, PlayerChoiceContext ctx, CardPlay play)
        {
            bool afterAttack = VegetaCardMoves.FollowsAttack(card);   // read before this card's own attack counts
            await CommonActions.CardAttack(card, play).Execute(ctx);
            if (afterAttack) { await PlayerCmd.GainEnergy(card.DynamicVars.Energy.BaseValue, card.Owner); }
        }

        // ---------------- Ki Blast
        public static IEnumerable<CardKeyword> KiBlastKeywords(CardModel card)
        {
            return new CardKeyword[] { CardKeyword.Retain };
        }

        public static bool NoGlow(CardModel card)
        {
            return false;
        }

        public static Task KiBlast(CardModel card, PlayerChoiceContext ctx, CardPlay play)
        {
            return VegetaCardRules.KiBlastShot(card, ctx, play, false);
        }
    }
}
