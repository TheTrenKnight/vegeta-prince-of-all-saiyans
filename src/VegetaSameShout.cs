using System;
using System.Collections.Generic;
using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Runs;

namespace VegetaMod.VegetaCode.Characters
{
    internal static class VegetaSameShout
    {
        private static object s_fight;
        private static readonly Dictionary<string, int> s_turns = new Dictionary<string, int>();

        internal static bool CoOp
        {
            get
            {
                RunState run = Run();
                return run != null && run.Players != null && run.Players.Count > 1;
            }
        }

        private static RunState Run()
        {
            return RunManager.Instance == null ? null : RunManager.Instance.DebugOnlyGetState();
        }

        // by chance, 0 to count - 1. hit: a grunt goes by his HP after the blow, everything else by the cards played so far
        internal static int Roll(Creature who, string what, int count, bool hit = false)
        {
            try
            {
                RunState run = CoOp ? Run() : null;
                if (run != null)
                {
                    uint h = Start(run, what);
                    if (who != null)
                    {
                        h = Mix(h, who.Player == null ? 0UL : who.Player.NetId);
                        if (who.CombatState != null) { h = Mix(h, (ulong)who.CombatState.RoundNumber); }
                        h = Mix(h, hit ? (ulong)who.CurrentHp : (ulong)Played());
                    }
                    return (int)(End(h) % (uint)count);
                }
            }
            catch (Exception ex) { VegetaLog.Caught(ex, "VegetaSameShout"); }
            return (int)(GD.Randi() % (uint)count);
        }

        // co-op: the next one of a rotation, 0 to count - 1; it starts anew in every fight, so all the games stay together. -1: alone, the caller keeps its own turns
        internal static int Turn(Creature who, string what, int count)
        {
            try
            {
                RunState run = CoOp ? Run() : null;
                object fight = who == null ? null : who.CombatState;
                if (run == null || fight == null) { return -1; }
                if (!ReferenceEquals(fight, s_fight)) { s_fight = fight; s_turns.Clear(); }
                int n;
                n = s_turns.TryGetValue(what, out n) ? (n + 1) % count : (int)(End(Start(run, what)) % (uint)count);
                s_turns[what] = n;
                return n;
            }
            catch (Exception ex) { VegetaLog.Caught(ex, "VegetaSameShout"); }
            return -1;
        }

        private static int Played()
        {
            int n = 0;
            if (CombatManager.Instance != null) { foreach (object one in CombatManager.Instance.History.CardPlaysStarted) { n++; } }
            return n;
        }

        private static uint Start(RunState run, string what)
        {
            uint h = Mix(2166136261u, unchecked((ulong)(int)run.Rng.Seed));
            h = Mix(h, (ulong)run.TotalFloor);
            foreach (char c in what) { h = unchecked((h ^ c) * 16777619u); }
            return h;
        }

        private static uint Mix(uint h, ulong v)
        {
            for (int i = 0; i < 8; i++) { h = unchecked((h ^ (uint)(v & 255UL)) * 16777619u); v >>= 8; }
            return h;
        }

        private static uint End(uint h)
        {
            unchecked { h ^= h >> 16; h *= 0x85ebca6bu; h ^= h >> 13; h *= 0xc2b2ae35u; h ^= h >> 16; }
            return h;
        }
    }
}
