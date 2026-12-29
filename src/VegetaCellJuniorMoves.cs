using System;
using MegaCrit.Sts2.Core.Commands;
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using VegetaMod.VegetaCode.Helpers;
using VegetaMod.VegetaCode.Monsters.Cell;
using VegetaMod.VegetaCode.Cards;
using VegetaMod.VegetaCode.Presentation;

namespace VegetaMod.VegetaCode.Monsters.Cell
{
    public static class VegetaCellJuniorMoves
    {
        private const float Swing = 0.10f;   // the hit in cell_jr_hit.wav

        public static MonsterMoveStateMachine JuniorRotation(CellJunior self)
        {
            MoveState rush = new MoveState("JUNIOR_RUSH", delegate (IReadOnlyList<Creature> t) { return Rush(self); }, new AbstractIntent[] { new SingleAttackIntent(CellJunior.RushDamage) });
            MoveState kick = new MoveState("JUNIOR_KICK", delegate (IReadOnlyList<Creature> t) { return Kick(self, t); }, new AbstractIntent[] { new SingleAttackIntent(CellJunior.KickDamage), new DebuffIntent() });
            rush.FollowUpState = kick;
            kick.FollowUpState = rush;
            bool kickFirst = OthersAlready(self) % 2 == 1;
            MoveState first = kickFirst ? kick : rush;
            return new MonsterMoveStateMachine(new MonsterState[] { rush, kick }, first);
        }

        // Cell Jr. already in the fight besides this one
        private static int OthersAlready(CellJunior self)
        {
            int n = 0;
            try
            {
                foreach (Creature e in self.CombatState.Enemies)
                {
                    if (e.IsAlive && e.Monster is CellJunior && e.Monster != self) { n++; }
                }
            }
            catch (Exception __caught1) { VegetaMod.VegetaCode.Characters.VegetaLog.Caught(__caught1, "VegetaCellJuniorMoves"); }
            return n;
        }

        private static async Task Rush(CellJunior self)
        {
            float due = VegetaCellJrPoses.Rush(self.Creature);
            VegetaSoundPicks.JuniorScream(self.Creature);
            float swing = Math.Max(0f, due - Swing);
            if (swing > 0f) { await Cmd.CustomScaledWait(swing, swing, false, default(System.Threading.CancellationToken)); }
            VegetaKiSfx.Play(self.Creature, "cell_jr_hit");
            if (due > swing) { await Cmd.CustomScaledWait(due - swing, due - swing, false, default(System.Threading.CancellationToken)); }
            await VegetaCellBrood.JuniorBlow(self, CellJunior.RushDamage, 1, null, null, false, VegetaKiHits.Junior(false));
        }

        private static async Task Kick(CellJunior self, IReadOnlyList<Creature> targets)
        {
            float due = VegetaCellJrPoses.Kick(self.Creature);
            VegetaSoundPicks.JuniorScream(self.Creature);
            float swing = Math.Max(0f, due - Swing);
            if (swing > 0f) { await Cmd.CustomScaledWait(swing, swing, false, default(System.Threading.CancellationToken)); }
            VegetaKiSfx.Play(self.Creature, "cell_jr_hit");
            if (due > swing) { await Cmd.CustomScaledWait(due - swing, due - swing, false, default(System.Threading.CancellationToken)); }
            await VegetaCellBrood.JuniorBlow(self, CellJunior.KickDamage, 1, null, null, false, VegetaKiHits.Junior(true));
            await VegetaPowerCmd.Apply<VulnerablePower>(targets, 1m, self.Creature, null);
        }
    }
}
