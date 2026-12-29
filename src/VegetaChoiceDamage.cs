using System.Collections.Generic;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace VegetaMod.VegetaCode.Cards.Token
{
    public class VegetaChoiceDamage : DamageVar
    {
        public Creature Aimed;

        public VegetaChoiceDamage(decimal damage, ValueProp props)
            : base(damage, props)
        {
        }

        public override void UpdateCardPreview(CardModel card, CardPreviewMode previewMode, Creature target, bool runGlobalHooks)
        {
            base.UpdateCardPreview(card, previewMode, target, runGlobalHooks);
            Creature me = card.Owner == null ? null : card.Owner.Creature;
            ICombatState fight = me == null ? null : me.CombatState;
            if (runGlobalHooks || fight == null) { return; }
            IEnumerable<AbstractModel> by;
            PreviewValue = Hook.ModifyDamage(card.Owner.RunState, fight, Aimed != null && Aimed.IsAlive ? Aimed : null, me, BaseValue, Props, card, null, ModifyDamageHookType.All, previewMode, out by);
        }
    }
}
