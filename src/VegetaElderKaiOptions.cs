using System;
using VegetaMod.VegetaCode.Compatibility;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using VegetaMod.VegetaCode.Cards.Event;
using VegetaMod.VegetaCode.Cards.Curse;
using VegetaMod.VegetaCode.Cards;

namespace VegetaMod.VegetaCode.Events
{
    // Meeting the Elder Kai event.
    // - Potara Earrings: add Potara Earrings (the Vegito fusion, 3 / 2 Energy) and the curse That Clown's Grin to your deck.
    // - Elder Kai's Unlock Ability: add Unlocked Potential (Innate 0-cost Power: 2 Strength) to your deck; lose 8 Max HP (the day
    //   spent waiting through his ritual).
    // - Leave: nothing.
    public static class VegetaElderKaiOptions
    {
        public const int MaxHpLoss = 8;
        private static EventOption Option(EventModel ev, Func<Task> action, string key, params IHoverTip[] tips)
        {
            return VegetaEventModel.Option(ev, action, key, tips);
        }

        private static async Task AddToDeck(EventModel ev, Player owner, CardModel canonical)
        {
            CardModel card = ((ICardScope)owner.RunState).CreateCard(canonical, owner);
            CardPileAddResult result = await CardPileCmd.Add(card, owner.Deck, CardPilePosition.Bottom, ev, false);
            owner.Deck.InvokeCardAddFinished();
            CardCmd.PreviewCardPileAdd(result, 2f);
        }

        private static void Finish(EventModel ev, string page)
        {
            VegetaEventModel.Of(ev).FinishOn(page);
        }

        public static IReadOnlyList<EventOption> Options(EventModel ev)
        {
            List<EventOption> options = new List<EventOption>();
            options.Add(Option(ev, () => Earrings(ev), "EARRINGS", HoverTipFactory.FromCard<VegetaPotaraEarrings>(false), HoverTipFactory.FromCard<VegetaClownsGrin>(false)));
            options.Add(Option(ev, () => Unlock(ev), "UNLOCK", HoverTipFactory.FromCard<VegetaUnlockedPotential>(false)).ThatDecreasesMaxHp((decimal)MaxHpLoss));
            options.Add(Option(ev, () => Leave(ev), "LEAVE"));
            return options;
        }

        public static async Task Earrings(EventModel ev)
        {
            Player owner = ev.Owner;
            if (owner != null)
            {
                await AddToDeck(ev, owner, ModelDb.Card<VegetaPotaraEarrings>());
                await AddToDeck(ev, owner, ModelDb.Card<VegetaClownsGrin>());
            }
            Finish(ev, "EARRINGS");
        }

        public static async Task Unlock(EventModel ev)
        {
            Player owner = ev.Owner;
            if (owner != null)
            {
                await AddToDeck(ev, owner, ModelDb.Card<VegetaUnlockedPotential>());
                if (owner.Creature != null) { await VegetaBetaCompat.LoseMaxHp(new ThrowingPlayerChoiceContext(), owner.Creature, (decimal)MaxHpLoss); }
            }
            Finish(ev, "UNLOCK");
        }

        public static Task Leave(EventModel ev)
        {
            Finish(ev, "LEAVE");
            return Task.CompletedTask;
        }
    }
}
