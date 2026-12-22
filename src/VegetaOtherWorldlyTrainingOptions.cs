using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.Runs;
using VegetaMod.VegetaCode.Cards.Event;
using VegetaMod.VegetaCode.Cards;

namespace VegetaMod.VegetaCode.Events
{
    // Metamoran Training event.
    // - Train with King Kai: remove 2 cards from your deck.
    // - A Saiyan prince doesn't dance: nothing.
    // Options are built like the Badman event's (VegetaBadmanEvent).
    public static class VegetaOtherWorldlyTrainingOptions
    {
        private static EventOption Option(EventModel ev, Func<Task> action, string key, params IHoverTip[] tips)
        {
            return VegetaEventModel.Option(ev, action, key, tips);
        }

        private static IHoverTip[] FusionTips()
        {
            return new IHoverTip[] { HoverTipFactory.FromCard<VegetaMetamoranFusion>(false), HoverTipFactory.FromCard<Shame>(false) };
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
            options.Add(Option(ev, () => LearnDance(ev), "LEARN_DANCE", FusionTips()));
            options.Add(Option(ev, () => Practice(ev), "PRACTICE"));
            options.Add(Option(ev, () => Refuse(ev), "REFUSE"));
            return options;
        }

        public static async Task LearnDance(EventModel ev)
        {
            Player owner = ev.Owner;
            if (owner != null)
            {
                await AddToDeck(ev, owner, ModelDb.Card<VegetaMetamoranFusion>());
                await AddToDeck(ev, owner, ModelDb.Card<Shame>());
            }
            Finish(ev, "LEARN_DANCE");
        }

        // Train with King Kai: remove 2 cards from your deck
        public static async Task Practice(EventModel ev)
        {
            Player owner = ev.Owner;
            if (owner != null)
            {
                IEnumerable<CardModel> picked = await CardSelectCmd.FromDeckForRemoval(owner, new CardSelectorPrefs(CardSelectorPrefs.RemoveSelectionPrompt, 2), null);
                List<CardModel> list = picked == null ? new List<CardModel>() : picked.ToList();
                if (list.Count > 0) { await CardPileCmd.RemoveFromDeck(list, true); }
            }
            Finish(ev, "PRACTICE");
        }

        public static Task Refuse(EventModel ev)
        {
            Finish(ev, "REFUSE");
            return Task.CompletedTask;
        }
    }
}
