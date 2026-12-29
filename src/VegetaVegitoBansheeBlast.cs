using System;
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
    public class VegetaVegitoBansheeBlast : VegetaGogetaPunisherDrive
    {
        protected override IEnumerable<DynamicVar> CanonicalVars
        {
            get { return new DynamicVar[] { new DamageVar(4m, ValueProp.Move | ValueProp.Unblockable), new DynamicVar("Repeat", 4m) }; }
        }

        public override int CanonicalStarCost { get { return 1; } }

        public override bool TryModifyEnergyCostInCombat(CardModel card, decimal originalCost, out decimal modifiedCost)
        {
            modifiedCost = originalCost;
            if (card != this || originalCost < 1m || !PressureSignPlayedThisTurn()) { return false; }
            modifiedCost = originalCost - 1m;
            return true;
        }

        private bool PressureSignPlayedThisTurn()
        {
            try
            {
                CombatManager cm = CombatManager.Instance;
                if (cm == null || cm.History == null || CombatState == null || Owner == null) { return false; }
                foreach (CardPlayStartedEntry e in cm.History.CardPlaysStarted)
                {
                    CardModel played = e.CardPlay == null ? null : e.CardPlay.Card;
                    if (played is VegetaVegitoPressureSign && played.Owner == Owner && e.HappenedThisTurn(CombatState)) { return true; }
                }
            }
            catch (Exception __caught1) { VegetaMod.VegetaCode.Characters.VegetaLog.Caught(__caught1, "VegetaVegitoBansheeBlast"); }
            return false;
        }

        protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
        {
            Creature me = Owner == null ? null : Owner.Creature;
            Creature foe = cardPlay.Target;
            if (me == null || foe == null) { return; }
            bool shown = VegetaVegitoMoves.Play(me, new List<Creature> { foe }, VegetaVegitoMoves.Banshee, false);
            ulong start = Godot.Time.GetTicksMsec();
            int hits = HitsNow(cardPlay, DynamicVars["Repeat"].IntValue);
            for (int i = 0; i < hits; i++)
            {
                if (shown) { await VegetaFusionDance.Wait(VegetaVegitoMoves.HitTime(VegetaVegitoMoves.Banshee, i) - (Godot.Time.GetTicksMsec() - start) / 1000f); }
                if (foe.IsDead) { break; }
                AttackCommand attack = CommonActions.CardAttack(this, cardPlay, 1, null, null, null);
                if (shown) { attack = attack.WithNoAttackerAnim(); }
                await attack.Execute(choiceContext);
            }
            if (shown) { await VegetaFusionDance.Wait(VegetaVegitoMoves.Length(VegetaVegitoMoves.Banshee) - (Godot.Time.GetTicksMsec() - start) / 1000f); }
        }    }
}
