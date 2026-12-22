// VegetaEventModel: the base of the mod's 7 events (Cell Games, Badman, Elder Kai, Memories of Cruelty, Other-Worldly Training,
// Senzu Beans at Korin's Tower, Shenron Dragon Ritual).
using System.Collections.Generic;
using BaseLib.Abstracts;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rewards;

namespace VegetaMod.VegetaCode.Events
{
    public abstract class VegetaEventModel : CustomEventModel
    {
        protected VegetaEventModel(bool autoAdd = true)
            : base(autoAdd)
        {
        }

        // "<event id>.pages.<page>.description"
        internal LocString PageText(string page)
        {
            return L10NLookup(Id.Entry + ".pages." + page + ".description");
        }

        // the event ends on <page>'s text
        internal void FinishOn(string page)
        {
            SetEventFinished(PageText(page));
        }

        // BaseLib's page lookup (CustomEventModel.PageDescription)
        internal LocString BaseLibPage(string page)
        {
            return PageDescription(page);
        }

        internal void FinishWith(LocString text)
        {
            SetEventFinished(text);
        }

        internal void ShowState(LocString text, IEnumerable<EventOption> options)
        {
            SetEventState(text, options);
        }

        internal void EnterFight<T>(IReadOnlyList<Reward> rewards, bool flag) where T : EncounterModel
        {
            EnterCombatWithoutExitingEvent<T>(rewards, flag);
        }

        // an option of the event's first page: "<event id>.pages.INITIAL.options.<key>"
        internal static EventOption Option(EventModel ev, System.Func<System.Threading.Tasks.Task> action, string key, params IHoverTip[] tips)
        {
            return new EventOption(ev, action, ev.Id.Entry + ".pages.INITIAL.options." + key, tips ?? new IHoverTip[0]);
        }

        // the cast every helper uses: all 7 of the mod's events derive from this class
        internal static VegetaEventModel Of(EventModel ev)
        {
            return (VegetaEventModel)ev;
        }
    }
}
