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
using VegetaMod.VegetaCode.Compatibility;

namespace VegetaMod.VegetaCode.Cards.Ancient
{    // Super Saiyan 4 Vegito: offered the turn after Super Vegito (VegetaVegitoPower.FormChoices) - the same rules as
    public class VegetaSuperSaiyan4Vegito : VegetaGogetaCard
    {
        public override IEnumerable<CardKeyword> CanonicalKeywords { get { return new CardKeyword[] { CardKeyword.Retain, CardKeyword.Exhaust }; } }

        protected override IEnumerable<DynamicVar> CanonicalVars
        {
            get
            {
                return new DynamicVar[]
                {
                    new DynamicVar("Strength", VegetaSuperSaiyan4GogetaPower.StrengthInAll),
                    new DynamicVar("Dexterity", VegetaSuperSaiyan4GogetaPower.DexterityInAll)
                };
            }
        }

        public VegetaSuperSaiyan4Vegito()
            : base(0, CardType.Skill, CardRarity.Ancient, TargetType.Self)
        {
        }

        protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
        {
            if (Owner == null || Owner.Creature == null) { return; }
            if (Owner.Creature.HasPower<VegetaSuperSaiyan4GogetaPower>()) { return; }
            VegetaGogetaBluePower blue = Owner.Creature.GetPower<VegetaGogetaBluePower>();
            if (blue != null)
            {
                await PowerCmd.Remove(blue);
                PlayerCombatState state = Owner.PlayerCombatState;
                if (state != null)
                {
                    List<CardModel> old = state.AllCards.Where(c => VegetaFusionCards.IsBlueMove(c)).ToList();
                    if (old.Count > 0) { await CardPileCmd.RemoveFromCombat(old, false); }
                }
            }
            VegetaSuperSaiyanGogetaPower ssj = Owner.Creature.GetPower<VegetaSuperSaiyanGogetaPower>();
            if (ssj != null) { await PowerCmd.Remove(ssj); }   // takes its +6 / +3 back
            await VegetaPowerCmd.Apply<VegetaSuperSaiyan4VegitoPower>(Owner.Creature, 1m, Owner.Creature, this, false);
            if (Owner.Creature.CombatState != null)
            {
                await AddMove(Owner.Creature.CombatState.CreateCard<VegetaVegitoFinalKamehameha>(Owner));
                await AddMove(Owner.Creature.CombatState.CreateCard<VegetaVegitoGalaxySpiritSword>(Owner));
            }
        }

        private async Task AddMove(CardModel move)
        {
            if (move == null) { return; }
            if (move.IsUpgradable) { VegetaBetaCompat.UpgradeInternal(move); move.FinalizeUpgradeInternal(); }
            PlayerCombatState pcs = Owner.PlayerCombatState;
            bool full = pcs != null && pcs.Hand != null && pcs.Hand.Cards.Count >= CardPile.MaxCardsInHand;
            var added = await CardPileCmd.AddGeneratedCardsToCombat(new List<CardModel> { move }, full ? PileType.Draw : PileType.Hand, Owner, CardPilePosition.Top);
            if (full) { VegetaMod.VegetaCode.Characters.VegetaPileCounts.Show(added); }
        }

        protected override void OnUpgrade()
        {
        }
    }
}