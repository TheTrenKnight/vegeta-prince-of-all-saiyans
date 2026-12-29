using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.Rooms;

namespace VegetaMod.VegetaCode.Presentation
{
    // An enemy's power level for the scan after Vegeta's fly-in.
    internal static class VegetaPowerLevel
    {
        private const int Turns = 8;
        private static readonly Dictionary<string, decimal> Set = new Dictionary<string, decimal>(StringComparer.Ordinal)
        {
            { "Dodoria", 22000m }, { "Android19", 150000000m }, { "CellJunior", 1500000000m },
            { "FriezaGuldo", 10000m }, { "FriezaRecoome", 45000m }, { "FriezaBurterJeice", 90000m }, { "FriezaCaptainGinyu", 120000m }
        };
        private static readonly Dictionary<string, decimal[]> Forms = new Dictionary<string, decimal[]>(StringComparer.Ordinal)
        {
            { "CellBoss", new decimal[] { 800000000m, 3500000000m, 7000000000m } },
            { "FriezaBoss", new decimal[] { 60000000m, 10000000000000000000m, 60000000000000000000000000m } }
        };

        /// <summary>Which form he is in, for the enemies with a number for each form; 0 for all others.</summary>
        internal static int FormOf(Creature foe)
        {
            MonsterModel m = foe == null ? null : foe.Monster;
            decimal[] forms;
            if (m == null || !Forms.TryGetValue(m.GetType().Name, out forms)) { return 0; }
            PropertyInfo phase = m.GetType().GetProperty("Phase", BindingFlags.Public | BindingFlags.Instance);
            object now = phase == null || phase.PropertyType != typeof(int) ? null : phase.GetValue(m, null);
            return now == null ? 1 : Math.Max(1, Math.Min(forms.Length, (int)now));
        }

        internal static decimal Of(Creature foe)
        {
            MonsterModel m = foe == null ? null : foe.Monster;
            if (m == null) { return 0m; }
            int form = FormOf(foe);
            if (form > 0) { return Forms[m.GetType().Name][form - 1]; }
            decimal set;
            if (Set.TryGetValue(m.GetType().Name, out set)) { return set; }
            EncounterModel fight = foe.CombatState == null ? null : foe.CombatState.Encounter;
            double k = fight != null && (fight.RoomType == RoomType.Elite || fight.RoomType == RoomType.Boss) ? 10.0 : 5.0;
            return (long)Math.Round(foe.MaxHp * k * Math.Max(1.0, PerRound(m)) * k);   // one that never hits counts as 1 damage a round
        }

        internal static double PerRound(MonsterModel m)
        {
            MonsterMoveStateMachine moves = null;
            try { moves = m.MoveStateMachine; } catch (Exception) { }
            if (moves == null || moves.States == null) { return 0.0; }
            try { return Walk(m, moves); }
            catch (Exception) { return Flat(moves); }
        }

        // every move once, if its order cannot be read
        private static double Flat(MonsterMoveStateMachine moves)
        {
            double sum = 0.0; int n = 0;
            foreach (MonsterState s in moves.States.Values) { MoveState move = s as MoveState; if (move != null) { sum += Hit(move); n++; } }
            return n == 0 ? 0.0 : sum / n;
        }

        private static double Hit(MoveState move)
        {
            double sum = 0.0;
            if (move.Intents == null) { return sum; }
            foreach (AbstractIntent i in move.Intents)
            {
                AttackIntent a = i as AttackIntent;
                if (a == null || a.DamageCalc == null) { continue; }
                try { sum += (double)a.DamageCalc() * Math.Max(1, a.Repeats); } catch (Exception) { }
            }
            return sum;
        }

        // one way the fight can have gone so far: where it is in its move list, its last moves (newest last), the once-only moves it has used, and how likely
        private sealed class Way
        {
            internal MonsterState At;
            internal List<string> Last = new List<string>();
            internal List<string> Used = new List<string>();
            internal double Share;
        }

        private static double Walk(MonsterModel m, MonsterMoveStateMachine moves)
        {
            int memory = 1;
            HashSet<string> once = new HashSet<string>();
            foreach (MonsterState s in moves.States.Values)
            {
                RandomBranchState random = s as RandomBranchState;
                if (random == null) { continue; }
                foreach (RandomBranchState.StateWeight w in random.States)
                {
                    memory = Math.Max(memory, Math.Max(w.cooldown, w.maxTimes));
                    if (w.repeatType == MoveRepeatType.UseOnlyOnce) { once.Add(w.stateId); }
                }
            }
            MonsterState first = (MonsterState)typeof(MonsterMoveStateMachine).GetField("_initialState", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(moves);
            List<Way> ways = new List<Way> { new Way { At = first, Share = 1.0 } };
            double sum = 0.0;
            for (int turn = 0; turn < Turns; turn++)
            {
                for (int guard = 0; guard < 20 && ways.Exists(w => !(w.At is MoveState)); guard++)
                {
                    Dictionary<string, Way> to = new Dictionary<string, Way>();
                    foreach (Way w in ways)
                    {
                        if (w.At is MoveState) { Put(to, w, w.At, w.Share); }
                        else { Choose(m, moves, w, turn, to); }
                    }
                    ways = new List<Way>(to.Values);
                }
                Dictionary<string, Way> next = new Dictionary<string, Way>();
                foreach (Way w in ways)
                {
                    MoveState move = w.At as MoveState;
                    if (move == null) { continue; }
                    sum += w.Share * Hit(move);
                    w.Last.Add(move.Id);
                    if (w.Last.Count > memory) { w.Last.RemoveAt(0); }
                    if (once.Contains(move.Id) && !w.Used.Contains(move.Id)) { w.Used.Add(move.Id); w.Used.Sort(StringComparer.Ordinal); }
                    Put(next, w, move.FollowUpState ?? (string.IsNullOrEmpty(move.FollowUpStateId) ? first : moves.States[move.FollowUpStateId]), w.Share);
                }
                ways = new List<Way>(next.Values);
            }
            return sum / Turns;
        }

        private static void Put(Dictionary<string, Way> to, Way from, MonsterState at, double share)
        {
            string key = at.Id + "|" + string.Join(",", from.Last) + "|" + string.Join(",", from.Used);
            Way w;
            if (!to.TryGetValue(key, out w))
            {
                w = new Way { At = at, Last = new List<string>(from.Last), Used = new List<string>(from.Used) };
                to[key] = w;
            }
            w.Share += share;
        }

        private static void Choose(MonsterModel m, MonsterMoveStateMachine moves, Way w, int turn, Dictionary<string, Way> to)
        {
            RandomBranchState random = w.At as RandomBranchState; ConditionalBranchState asks = w.At as ConditionalBranchState;
            List<string> ids = new List<string>(); List<double> weights = new List<double>();
            if (random != null)
            {
                foreach (RandomBranchState.StateWeight s in random.States) { ids.Add(s.stateId); weights.Add(Weight(s, w)); }
                double any = 0.0;
                foreach (double x in weights) { any += x; }
                if (any <= 0.0 && ids.Count > 0) { weights[0] = 1.0; }   // nothing allowed: the game takes the first one
            }
            else if (asks != null) { Ask(m, asks, turn, ids, weights); }
            double all = 0.0;
            foreach (double x in weights) { all += x; }
            if (all <= 0.0) { return; }
            for (int i = 0; i < ids.Count; i++) { if (weights[i] > 0.0) { Put(to, w, moves.States[ids[i]], w.Share * weights[i] / all); } }
        }

        // the game's RandomBranchState.GetStateWeight, on the moves made here
        private static double Weight(RandomBranchState.StateWeight s, Way w)
        {
            if (s.repeatType == MoveRepeatType.UseOnlyOnce) { if (w.Used.Contains(s.stateId)) { return 0.0; } }
            else if (s.repeatType != MoveRepeatType.CanRepeatForever)
            {
                int most = s.repeatType == MoveRepeatType.CannotRepeat ? 1 : s.maxTimes;
                int row = 0;
                while (row < w.Last.Count && w.Last[w.Last.Count - 1 - row] == s.stateId) { row++; }
                if (row >= most) { return 0.0; }
            }
            for (int i = 1; i <= s.cooldown && i <= w.Last.Count; i++) { if (w.Last[w.Last.Count - i] == s.stateId) { return 0.0; } }
            return s.weightLambda == null ? 1.0 : Math.Max(0f, s.weightLambda());
        }

        private static void Ask(MonsterModel m, ConditionalBranchState asks, int turn, List<string> ids, List<double> weights)
        {
            IEnumerable list = (IEnumerable)typeof(ConditionalBranchState).GetProperty("States", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public).GetValue(asks);
            bool ours = m.GetType().Assembly == typeof(MonsterModel).Assembly || m.GetType().Assembly == typeof(VegetaPowerLevel).Assembly;
            int sleep = m.Creature == null ? 0 : Math.Max(m.Creature.GetPowerAmount<AsleepPower>(), m.Creature.GetPowerAmount<SlumberPower>());
            bool awakeByThen = sleep > 0 && turn >= sleep;
            int pick = -1;
            foreach (object b in list)
            {
                ids.Add((string)b.GetType().GetField("id").GetValue(b));
                bool holds = ours && (float)b.GetType().GetMethod("Evaluate").Invoke(b, null) > 0f;
                if (pick < 0 && ours && holds != awakeByThen) { pick = ids.Count - 1; }
            }
            for (int i = 0; i < ids.Count; i++) { weights.Add(pick < 0 || pick == i ? 1.0 : 0.0); }
        }
    }
}
