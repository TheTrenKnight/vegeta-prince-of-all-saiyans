using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using VegetaMod.VegetaCode.Helpers;
using VegetaMod.VegetaCode.Powers;
using VegetaMod.VegetaCode.Cards.Token;
using VegetaMod.VegetaCode.Cards;

namespace VegetaMod.VegetaCode.Cards.Ancient
{
    public class VegetaSuperSaiyanVegito : VegetaGogetaCard
    {
        public override IEnumerable<CardKeyword> CanonicalKeywords { get { return new CardKeyword[] { CardKeyword.Retain, CardKeyword.Exhaust }; } }

        protected override IEnumerable<DynamicVar> CanonicalVars
        {
            get
            {
                return new DynamicVar[]
                {
                    new DynamicVar("Strength", VegetaSuperSaiyanGogetaPower.StrengthBonus),
                    new DynamicVar("Dexterity", VegetaSuperSaiyanGogetaPower.DexterityBonus)
                };
            }
        }

        public VegetaSuperSaiyanVegito()
            : base(1, CardType.Skill, CardRarity.Ancient, TargetType.Self)
        {
        }

        protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
        {
            if (Owner == null || Owner.Creature == null || Owner.Creature.HasPower<VegetaSuperSaiyanGogetaPower>()) { return; }
            bool fromHigher = false;
            VegetaSuperSaiyan4GogetaPower ss4 = Owner.Creature.GetPower<VegetaSuperSaiyan4GogetaPower>();
            VegetaGogetaBluePower blue = Owner.Creature.GetPower<VegetaGogetaBluePower>();
            PlayerCombatState state = Owner.PlayerCombatState;
            if (ss4 != null)
            {
                fromHigher = true;
                await PowerCmd.Remove(ss4);
                if (state != null)
                {
                    List<CardModel> old = state.AllCards.Where(c => VegetaFusionCards.IsSsj4Move(c)).ToList();
                    if (old.Count > 0) { await CardPileCmd.RemoveFromCombat(old, false); }
                }
            }
            if (blue != null)
            {
                fromHigher = true;
                await PowerCmd.Remove(blue);
                if (state != null)
                {
                    List<CardModel> old = state.AllCards.Where(c => VegetaFusionCards.IsBlueMove(c)).ToList();
                    if (old.Count > 0) { await CardPileCmd.RemoveFromCombat(old, false); }
                }
            }
            await VegetaPowerCmd.Apply<VegetaSuperSaiyanVegitoPower>(Owner.Creature, 1m, Owner.Creature, this, false);
            if (fromHigher)
            {
                VegetaSuperSaiyanGogetaPower ssj = Owner.Creature.GetPower<VegetaSuperSaiyanGogetaPower>();
                if (ssj != null) { ssj.ChoiceOffered = true; }
            }
        }

        protected override void OnUpgrade()
        {
        }
    }
}