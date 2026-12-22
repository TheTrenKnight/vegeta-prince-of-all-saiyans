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
    [CustomID("VEGETA_OTHER_WORLDLY_TRAINING")]
    public sealed class VegetaOtherWorldlyTraining : VegetaEventModel
    {
        public override string CustomInitialPortraitPath { get { return "res://images/events/vegeta_other_worldly_training.png"; } }

        public override bool IsAllowed(IRunState runState)
        {
            return runState != null && runState.CurrentActIndex >= 2 && VegetaSmallCode.ExtraEventAllowed(runState);
        }

        protected override IReadOnlyList<EventOption> GenerateInitialOptions()
        {
            return VegetaOtherWorldlyTrainingOptions.Options(this);
        }

        public VegetaOtherWorldlyTraining()
            : base(true)
        {
        }
    }
}
