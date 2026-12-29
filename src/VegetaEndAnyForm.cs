using System;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Models;
using VegetaMod.VegetaCode.Cards.Ancient;
using VegetaMod.VegetaCode.Cards.Token;
using VegetaMod.VegetaCode.Characters;
using VegetaMod.VegetaCode.Helpers;
using VegetaMod.VegetaCode.Powers;
using VegetaMod.VegetaCode.Cards;

namespace VegetaMod.VegetaCode.Forms
{
    // End Transformation works in every form.
    // - Ready (forward of VegetaCardRules.EndTransformReady): playable whenever he is in a form.
    // - VegetaEndFormGrantPatch: after every card a Vegeta player plays, if he is in a form and has no End Transformation anywhere
    //   in his combat cards, one is added to his hand (not while fused as Gogeta / Vegito: their forms have their own cards).
    public static class VegetaEndAnyForm
    {
        public static bool InAnyForm(Creature c)
        {
            if (c == null) { return false; }
            return c.HasPower<VegetaGreatApePower>() || c.HasPower<VegetaSuperVegetaPower>() || c.HasPower<VegetaUltraEgoDestroyerPower>()
                || c.HasPower<VegetaUltraEgoPower>() || c.HasPower<VegetaSuperSaiyan4Power>() || c.HasPower<VegetaSuperSaiyanBlueEvolvedPower>()
                || c.HasPower<VegetaSuperSaiyanBluePower>() || c.HasPower<VegetaSuperSaiyanGodPower>() || c.GetPower<VegetaSuperSaiyanPower>() != null
                || c.HasPower<VegetaMajinPower>();
        }

        public static bool Fused(Creature c)
        {
            return c != null && c.Powers.Any(p => p is VegetaGogetaPower);
        }

        public static bool Ready(CardModel card, bool baseOk)
        {
            if (!baseOk) { return false; }
            Creature me = card == null || card.Owner == null ? null : card.Owner.Creature;
            if (me == null) { return baseOk; }
            return InAnyForm(me) && !Fused(me);
        }

        public static async Task Play(CardModel card, PlayerChoiceContext ctx, CardPlay play)
        {
            Player player = card.Owner;
            Creature me = player == null ? null : player.Creature;
            if (me == null || Fused(me)) { return; }
            if (me.HasPower<VegetaGreatApePower>()) { await PowerCmd.Remove<VegetaGreatApePower>(me); }
            else if (me.HasPower<VegetaSuperVegetaPower>()) { await PowerCmd.Remove<VegetaSuperVegetaPower>(me); }
            else if (me.HasPower<VegetaUltraEgoDestroyerPower>()) { await PowerCmd.Remove<VegetaUltraEgoDestroyerPower>(me); }
            else if (me.HasPower<VegetaUltraEgoPower>()) { await PowerCmd.Remove<VegetaUltraEgoPower>(me); }
            else if (me.HasPower<VegetaSuperSaiyan4Power>()) { await PowerCmd.Remove<VegetaSuperSaiyan4Power>(me); }
            else if (me.HasPower<VegetaSuperSaiyanBlueEvolvedPower>() || me.HasPower<VegetaSuperSaiyanBluePower>() || me.HasPower<VegetaSuperSaiyanGodPower>())
            {
                // the God line ends whole (the card's text: any form but Super Saiyan ends)
                await PowerCmd.Remove<VegetaSuperSaiyanBlueEvolvedPower>(me);
                await PowerCmd.Remove<VegetaSuperSaiyanBluePower>(me);
                await PowerCmd.Remove<VegetaSuperSaiyanGodPower>(me);
                ReloadIcons(me);
            }
            else if (me.GetPower<VegetaSuperSaiyanPower>() != null)
            {
                VegetaSuperSaiyanPower power = me.GetPower<VegetaSuperSaiyanPower>();
                int tier = power.Amount;
                bool kiDone = power.FirstAttackBonusKiGrantedThisTurn;
                await PowerCmd.Remove<VegetaSuperSaiyanPower>(me);
                if (tier > 1)
                {
                    VegetaSuperSaiyanPower lower = (VegetaSuperSaiyanPower)ModelDb.Power<VegetaSuperSaiyanPower>().ToMutable(0);
                    lower.ConfigureTier(tier - 1, kiDone);
                    await VegetaPowerCmd.Apply(ctx, lower, me, tier - 1, me, card);
                }
            }
            else if (me.HasPower<VegetaMajinPower>()) { await PowerCmd.Remove<VegetaMajinPower>(me); }
            VegetaFormVisuals.Refresh(me);
        }

        // the God line's step-down redraws his power icons the same way its upkeep does (VegetaGodEnergy.Reload, private)
        private static void ReloadIcons(Creature me)
        {
            try
            {
                VegetaGodEnergy.Reload(me);
            }
            catch (Exception __caught1) { VegetaMod.VegetaCode.Characters.VegetaLog.Caught(__caught1, "VegetaEndAnyForm"); }
        }

        public static async Task GrantAfter(Task first, CardPlay play)
        {
            await first;
            if (play.Card.Owner != null) { VegetaAura.CardDone(play.Card.Owner.Creature); }
            await Grant(play);
        }

        public static async Task FullHandAfter(Task first, CardPlay play)
        {
            await first;
            await FullHand(play);
        }

        private static async Task FullHand(CardPlay play)
        {
            CardModel card = play.Card;
            if (!play.IsLastInSeries || !(card is VegetaSuperSaiyanGodTransform || card is VegetaTheLegendarySuperSaiyan)) { return; }
            PlayerCombatState pcs = card.Owner == null ? null : card.Owner.PlayerCombatState;
            if (pcs == null || card.Pile == null || card.Pile.Type != PileType.Play || pcs.Hand.Cards.Count < CardPile.MaxCardsInHand) { return; }
            await CardPileCmd.Add(card, PileType.Draw, CardPilePosition.Top);
        }

        private static async Task Grant(CardPlay play)
        {
            try
            {
                CardModel card = play == null ? null : play.Card;
                Player player = card == null ? null : card.Owner;
                Creature me = player == null ? null : player.Creature;
                if (me == null || me.IsDead || !(player.Character is VegetaMod.VegetaCode.Characters.Vegeta) || player.PlayerCombatState == null || me.CombatState == null) { return; }
                if (!CombatManager.Instance.IsInProgress || Fused(me) || !InAnyForm(me)) { return; }
                ModelId end = ModelDb.Card<VegetaEndTransformation>().Id;
                PlayerCombatState pcs = player.PlayerCombatState;
                if (new CardPile[] { pcs.Hand, pcs.DrawPile, pcs.DiscardPile, pcs.PlayPile }.Any(p => p != null && p.Cards.Any(c => c.Id == end))) { return; }
                await CardPileCmd.AddGeneratedCardToCombat(me.CombatState.CreateCard<VegetaEndTransformation>(player), (PileType)2, player, (CardPilePosition)1);
            }
            catch (Exception ex) { GD.PrintErr("[Vegeta] End Transformation grant skipped: " + ex.Message); }
        }
    }
}
