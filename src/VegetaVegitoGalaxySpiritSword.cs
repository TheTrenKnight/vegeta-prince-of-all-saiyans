using System;
using VegetaMod.VegetaCode.Compatibility;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using BaseLib.Utils;
using MegaCrit.Sts2.Core.Commands;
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
    public class VegetaVegitoGalaxySpiritSword : VegetaGogetaFinalShineKamehameha
    {
        private const float SlashGap = 0.09f;

        public VegetaVegitoGalaxySpiritSword()
            : base(TargetType.AnyEnemy)
        {
        }

        protected override IEnumerable<DynamicVar> CanonicalVars
        {
            get { return new DynamicVar[] { new DamageVar(3m, ValueProp.Move), new DynamicVar("Repeat", 4m), new DamageVar("AllDamage", 15m, ValueProp.Move) }; }
        }

        protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
        {
            Creature foe = cardPlay.Target;
            if (Owner == null || Owner.Creature == null || CombatState == null || foe == null) { return; }
            const int set = 3;
            int move = VegetaVegitoSwords.Galaxy;
            List<Creature> foes = Foes();
            bool shown = foes.Count > 0 && VegetaVegitoSwords.Play(Owner.Creature, foe, foes, move, set);
            ulong start = Godot.Time.GetTicksMsec();
            float spiral = shown ? VegetaVegitoSwords.HitTime(move, set, -1) : 0f;
            int hits = HitsNow(cardPlay, DynamicVars["Repeat"].IntValue);
            for (int i = 0; i < hits; i++)
            {
                if (shown) { await VegetaFusionDance.Wait(spiral - SlashGap * (hits - i) - (Godot.Time.GetTicksMsec() - start) / 1000f); }
                if (foe.IsDead) { break; }
                await CommonActions.CardAttack(this, cardPlay, 1, null, null, null).WithNoAttackerAnim().Execute(choiceContext);
            }
            if (shown) { await VegetaFusionDance.Wait(spiral - (Godot.Time.GetTicksMsec() - start) / 1000f); }
            await DamageCmd.Attack(DynamicVars["AllDamage"].BaseValue).FromVegetaCard(this, cardPlay).WithNoAttackerAnim().TargetingAllOpponents(CombatState).Execute(choiceContext);
            if (shown) { await VegetaFusionDance.Wait(VegetaVegitoSwords.Length(move, set) - (Godot.Time.GetTicksMsec() - start) / 1000f); }
        }

        // the living enemies (for the ALL hit's flashes)
        private List<Creature> Foes()
        {
            List<Creature> foes = new List<Creature>();
            if (CombatState != null) { foreach (Creature e in CombatState.HittableEnemies) { if (e.IsAlive) { foes.Add(e); } } }
            return foes;
        }
    }
}
