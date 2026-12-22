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
    // Meeting the Elder Kai: a random event in Act 3 only (like Other Worldly Training, CurrentActIndex 2) while Vegeta is in the
    // run.
    [CustomID("VEGETA_ELDER_KAI")]
    public sealed class VegetaElderKai : VegetaEventModel
    {
        public override string CustomInitialPortraitPath { get { return "res://images/events/vegeta_elder_kai.png"; } }

        public override bool IsAllowed(IRunState runState)
        {
            return runState != null && runState.CurrentActIndex >= 2 && VegetaSmallCode.ExtraEventAllowed(runState);
        }

        protected override IReadOnlyList<EventOption> GenerateInitialOptions()
        {
            return VegetaElderKaiOptions.Options(this);
        }

        public VegetaElderKai()
            : base(true)
        {
        }
    }
}
