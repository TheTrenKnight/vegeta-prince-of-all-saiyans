using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Gold;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;
using VegetaMod.VegetaCode.Cards.Uncommon;
using VegetaMod.VegetaCode.Relics;
using VegetaMod.VegetaCode.Cards;

namespace VegetaMod.VegetaCode.Events
{
    public static class VegetaBadmanEvent
    {
        public const int ArmorGold = 250;
        private static EventOption Option(EventModel ev, Func<Task> action, string key, params IHoverTip[] tips)
        {
            return VegetaEventModel.Option(ev, action, key, tips);
        }

        private static IHoverTip[] RelicTips()
        {
            return HoverTipFactory.FromRelic<VegetaBadmanShirt>().ToArray();
        }

        private static IHoverTip[] CardTips()
        {
            return new IHoverTip[] { HoverTipFactory.FromCard<VegetaBattleArmor>(false) };
        }

        private static void Finish(EventModel ev, string page)
        {
            VegetaEventModel.Of(ev).FinishOn(page);
        }

        public static IReadOnlyList<EventOption> BadmanOptions(EventModel ev)
        {
            bool canPay = ev.Owner != null && (decimal)ev.Owner.Gold >= (decimal)ArmorGold;
            List<EventOption> options = new List<EventOption>();
            options.Add(Option(ev, () => TakeShirt(ev), "TAKE_SHIRT", RelicTips()));
            options.Add(canPay ? Option(ev, () => ArmorResearch(ev), "ARMOR_RESEARCH", CardTips()) : Option(ev, null, "ARMOR_RESEARCH_LOCKED", CardTips()));
            options.Add(Option(ev, () => Leave(ev), "LEAVE"));
            return options;
        }

        public static async Task TakeShirt(EventModel ev)
        {
            Player owner = ev.Owner;
            if (owner != null) { await RelicCmd.Obtain(ModelDb.Relic<VegetaBadmanShirt>().ToMutable(), owner, -1); }
            Finish(ev, "TAKE_SHIRT");
        }

        public static async Task ArmorResearch(EventModel ev)
        {
            Player owner = ev.Owner;
            if (owner != null)
            {
                await PlayerCmd.LoseGold((decimal)ArmorGold, owner, GoldLossType.Spent);
                CardModel card = ((ICardScope)owner.RunState).CreateCard(ModelDb.Card<VegetaBattleArmor>(), owner);
                CardPileAddResult result = await CardPileCmd.Add(card, owner.Deck, CardPilePosition.Bottom, ev, false);
                owner.Deck.InvokeCardAddFinished();
                CardCmd.PreviewCardPileAdd(result, 2f);
            }
            Finish(ev, "ARMOR_RESEARCH");
        }

        public static Task Leave(EventModel ev)
        {
            Finish(ev, "LEAVE");
            return Task.CompletedTask;
        }
    }
}
