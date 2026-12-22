using System.Collections.Generic;
using BaseLib.Abstracts;
using BaseLib.Utils.Attributes;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;
using VegetaMod.VegetaCode.Cards;
using VegetaMod.VegetaCode.Patches;

namespace VegetaMod.VegetaCode.Events
{
    // Badman: a random event while Vegeta is in the run (same rule as the other Vegeta events).
    [CustomID("VEGETA_BADMAN")]
    public sealed class VegetaBadman : VegetaEventModel
    {
        public override string CustomInitialPortraitPath { get { return "res://images/events/vegeta_badman.png"; } }

        public override bool IsAllowed(IRunState runState)
        {
            return VegetaSmallCode.ExtraEventAllowed(runState);   // = VegetaEventEligibility.AllowsExtraEvent (internal)
        }

        protected override IReadOnlyList<EventOption> GenerateInitialOptions()
        {
            return VegetaBadmanEvent.BadmanOptions(this);
        }

        public VegetaBadman()
            : base(true)
        {
        }
    }
}
