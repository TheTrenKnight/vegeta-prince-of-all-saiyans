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
{
    // Gogeta Blue: one of the two cards offered the turn after Super Saiyan Gogeta (VegetaGogetaPower.AfterPlayerTurnStart), in the
    // full-art frame (Ancient rarity, never in rewards).
    // Skill, 0 Energy, Retain, Exhaust, always upgraded.
    // Its special moves: entering the form adds them to the hand (top of the draw pile if the hand is full), made upgraded.
    public class VegetaGogetaBlue : VegetaGogetaCard
    {
        public override IEnumerable<CardKeyword> CanonicalKeywords { get { return new CardKeyword[] { CardKeyword.Retain, CardKeyword.Exhaust }; } }

        protected override IEnumerable<DynamicVar> CanonicalVars
        {
            get
            {
                return new DynamicVar[]
                {
                    new DynamicVar("Strength", VegetaGogetaBluePower.StrengthInAll),
                    new DynamicVar("Dexterity", VegetaGogetaBluePower.DexterityInAll),
                    new DynamicVar("Stars", VegetaGogetaBluePower.KiPerTurn)
                };
            }
        }

        public VegetaGogetaBlue()
            : base(0, CardType.Skill, CardRarity.Ancient, TargetType.Self)
        {
        }

        protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
        {
            if (Owner == null || Owner.Creature == null) { return; }
            if (Owner.Creature.HasPower<VegetaGogetaBluePower>()) { return; }
            VegetaSuperSaiyan4GogetaPower ss4 = Owner.Creature.GetPower<VegetaSuperSaiyan4GogetaPower>();
            if (ss4 != null)
            {
                await PowerCmd.Remove(ss4);
                PlayerCombatState state = Owner.PlayerCombatState;
                if (state != null)
                {
                    List<CardModel> old = state.AllCards.Where(c => VegetaFusionCards.IsSsj4Move(c)).ToList();
                    if (old.Count > 0) { await CardPileCmd.RemoveFromCombat(old, false); }
                }
            }
            VegetaSuperSaiyanGogetaPower ssj = Owner.Creature.GetPower<VegetaSuperSaiyanGogetaPower>();
            if (ssj != null) { await PowerCmd.Remove(ssj); }   // takes its +6 / +3 back
            await VegetaPowerCmd.Apply<VegetaGogetaBluePower>(Owner.Creature, 1m, Owner.Creature, this, false);
            if (Owner.Creature.CombatState != null)
            {
                await AddMove(Owner.Creature.CombatState.CreateCard<VegetaGogetaMeteorExplosion>(Owner));
                await AddMove(Owner.Creature.CombatState.CreateCard<VegetaGogetaLimitUltraKamehameha>(Owner));
            }
        }

        // one special move into the hand (top of the draw pile if the hand is full), made upgraded like every Gogeta card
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
