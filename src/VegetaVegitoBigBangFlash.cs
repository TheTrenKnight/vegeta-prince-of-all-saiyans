using System;
using VegetaMod.VegetaCode.Compatibility;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using BaseLib.Utils;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Combat.History.Entries;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using VegetaMod.VegetaCode.Characters;
using VegetaMod.VegetaCode.Helpers;
using VegetaMod.VegetaCode.Powers;

namespace VegetaMod.VegetaCode.Cards.Token
{    // Vegito: made only by Potara Earrings (VegetaVegitoPower), always upgraded, removed when the fusion breaks.
    // The same rules and numbers as the Gogeta card it extends; its own name, text and art.
    public class VegetaVegitoBigBangFlash : VegetaGogetaStardustBreaker
    {
        public override int CanonicalStarCost { get { return 4; } }

        public override bool TryModifyEnergyCostInCombat(CardModel card, decimal originalCost, out decimal modifiedCost)
        {
            modifiedCost = originalCost;
            if (card != this || originalCost <= 0m) { return false; }
            int off = (PlayedThisTurn(typeof(VegetaVegitoPressureSign)) ? 1 : 0) + (PlayedThisTurn(typeof(VegetaVegitoBansheeBlast)) ? 1 : 0);
            if (off == 0) { return false; }
            modifiedCost = Math.Max(0m, originalCost - off);
            return true;
        }

        private bool PlayedThisTurn(Type kind)
        {
            try
            {
                CombatManager cm = CombatManager.Instance;
                if (cm == null || cm.History == null || CombatState == null || Owner == null) { return false; }
                foreach (CardPlayStartedEntry e in cm.History.CardPlaysStarted)
                {
                    CardModel played = e.CardPlay == null ? null : e.CardPlay.Card;
                    if (played != null && kind.IsInstanceOfType(played) && played.Owner == Owner && e.HappenedThisTurn(CombatState)) { return true; }
                }
            }
            catch (Exception __caught1) { VegetaMod.VegetaCode.Characters.VegetaLog.Caught(__caught1, "VegetaVegitoBigBangFlash"); }
            return false;
        }

        protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
        {
            Creature me = Owner == null ? null : Owner.Creature;
            Creature foe = cardPlay.Target;
            if (me == null || CombatState == null) { return; }
            CardModel focus = CombatState.CreateCard<VegetaVegitoFlashFocus>(Owner);
            focus.DynamicVars.Damage.BaseValue = DynamicVars.Damage.BaseValue;
            VegetaMod.VegetaCode.Cards.Token.VegetaChoiceDamage shownHit = focus.DynamicVars.Damage as VegetaMod.VegetaCode.Cards.Token.VegetaChoiceDamage;
            if (shownHit != null) { shownHit.Aimed = foe; }
            CardModel wide = CombatState.CreateCard<VegetaVegitoFlashWide>(Owner);
            wide.DynamicVars.Damage.BaseValue = DynamicVars["AllDamage"].BaseValue;
            CardModel picked = await CardSelectCmd.FromChooseACardScreen(choiceContext, new List<CardModel> { focus, wide }, Owner, false);
            if (me.IsDead || !me.HasPower<VegetaMod.VegetaCode.Powers.VegetaVegitoPower>()) { return; }
            bool all = picked == wide || foe == null || foe.IsDead;
            List<Creature> hit = new List<Creature>();
            if (!all) { hit.Add(foe); }
            else { foreach (Creature e in CombatState.HittableEnemies) { if (e.IsAlive) { hit.Add(e); } } }
            bool shown = VegetaVegitoMoves.Play(me, hit, VegetaVegitoMoves.BigBang, all);
            ulong start = Godot.Time.GetTicksMsec();
            if (shown) { await VegetaFusionDance.Wait(VegetaVegitoMoves.HitTime(VegetaVegitoMoves.BigBang, 0)); }
            if (!all)
            {
                AttackCommand one = DamageCmd.Attack(DynamicVars.Damage.BaseValue).FromVegetaCard(this, cardPlay).Targeting(foe);
                if (shown) { one = one.WithNoAttackerAnim(); }
                await one.Execute(choiceContext);
            }
            else
            {
                AttackCommand every = DamageCmd.Attack(DynamicVars["AllDamage"].BaseValue).FromVegetaCard(this, cardPlay).TargetingAllOpponents(CombatState);
                if (shown) { every = every.WithNoAttackerAnim(); }
                await every.Execute(choiceContext);
            }
            if (shown) { await VegetaFusionDance.Wait(VegetaVegitoMoves.Length(VegetaVegitoMoves.BigBang) - (Godot.Time.GetTicksMsec() - start) / 1000f); }
        }    }
}
