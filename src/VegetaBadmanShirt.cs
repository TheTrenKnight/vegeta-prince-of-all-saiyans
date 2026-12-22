using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Rooms;
using VegetaMod.VegetaCode.Helpers;

namespace VegetaMod.VegetaCode.Relics
{
    public sealed class VegetaBadmanShirt : VegetaRelic
    {
        public const int CardsNeeded = 2;
        public const int VigorGain = 4;

        private int _exhausted;

        public override RelicRarity Rarity { get { return RelicRarity.Event; } }

        public override bool IsAllowedInShops { get { return false; } }

        public override bool ShowCounter { get { return true; } }

        public override int DisplayAmount { get { return _exhausted % CardsNeeded; } }

        protected override IEnumerable<DynamicVar> CanonicalVars
        {
            get { return new DynamicVar[] { new CardsVar(CardsNeeded), new PowerVar<VigorPower>((decimal)VigorGain) }; }
        }

        public override Task BeforeCombatStart()
        {
            _exhausted = 0;
            InvokeDisplayAmountChanged();
            return Task.CompletedTask;
        }

        public override Task AfterCombatEnd(CombatRoom room)
        {
            _exhausted = 0;
            InvokeDisplayAmountChanged();
            return Task.CompletedTask;
        }

        public override async Task AfterCardExhausted(PlayerChoiceContext choiceContext, CardModel card, bool causedByEthereal)
        {
            if (Owner == null || card == null || card.Owner != Owner || Owner.Creature == null || Owner.Creature.IsDead)
            {
                return;
            }
            _exhausted++;
            InvokeDisplayAmountChanged();
            if (_exhausted % CardsNeeded != 0)
            {
                return;
            }
            Flash();
            Creature me = Owner.Creature;
            await VegetaPowerCmd.Apply<VigorPower>(choiceContext, me, (decimal)VigorGain, me, null, false);
        }
    }
}
