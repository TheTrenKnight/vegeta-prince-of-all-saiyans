using System;
using System.Collections.Generic;
using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using VegetaMod.VegetaCode.Characters;
using VegetaMod.VegetaCode.Monsters.Cell;
using VegetaMod.VegetaCode.Patches;

namespace VegetaMod.VegetaCode.Monsters.Androids
{
    public static class Android19Voice
    {
        private const string Dir = "res://Vegeta/Audio/voice/android19_";
        private const float Db = -4f, DetachedDb = -4f;
        private static readonly string[] Punch = { "punch_1", "punch_2", "punch_3" };
        private static readonly string[] HurtLines = { "hurt_1", "hurt_2", "hurt_3", "hurt_4" };
        private static int s_punch, s_hurt;
        private static ulong s_lastLineMs;
        private static readonly HashSet<Creature> s_halfSaid = new HashSet<Creature>(), s_apeSaid = new HashSet<Creature>();

        public static void Say(Creature me, string line)
        {
            try
            {
                Node2D body = VegetaCellStage.ModelRoot(me);
                if (body != null && GodotObject.IsInstanceValid(body)) { VegetaFxKit.Play(body, "A19Voice", Dir + line + ".wav", Db, false); }
                else { SayDetached(line); }
                s_lastLineMs = Time.GetTicksMsec();
            }
            catch (Exception ex) { GD.PrintErr("[Vegeta][Android19] voice line " + line + " failed: " + ex.Message); }
        }

        public static void SayDetached(string line)
        {
            try
            {
                AudioStream s = VegetaBasics.LoadSound("voice/android19_" + line + ".wav");
                if (s != null) { VegetaBasics.PlayOnce(s, DetachedDb); }
                s_lastLineMs = Time.GetTicksMsec();
            }
            catch (Exception ex) { GD.PrintErr("[Vegeta][Android19] voice line " + line + " failed: " + ex.Message); }
        }

        private static AudioStreamPlayer s_victory;

        public static void Victory()
        {
            try
            {
                if (s_victory != null && GodotObject.IsInstanceValid(s_victory) && !s_victory.IsQueuedForDeletion() && s_victory.Playing) { return; }
                AudioStream s = VegetaBasics.LoadSound("voice/android19_victory.wav");
                s_victory = s == null ? null : VegetaBasics.PlayOnce(s, DetachedDb);
                s_lastLineMs = Time.GetTicksMsec();
            }
            catch (Exception ex) { GD.PrintErr("[Vegeta][Android19] voice line victory failed: " + ex.Message); }
        }

        public static void Intro(Creature me)
        {
            s_halfSaid.Clear(); s_apeSaid.Clear(); s_punch = 0; s_hurt = 0;
            Say(me, "intro");
        }

        public static void PunchShout(Creature me)
        {
            Say(me, Punch[s_punch % Punch.Length]); s_punch++;
        }

        // HP loss: the half-HP line the first time he drops under half, otherwise a hurt sound in turn, but never over a line that started
        // in the last 0.9 s (his move lines, Steal Lifeforce's laugh, another hurt sound from the same multi-hit card)
        public static void Hurt(Creature me)
        {
            if (me == null || !me.IsAlive) { return; }
            if (!s_halfSaid.Contains(me) && me.CurrentHp * 2 < me.MaxHp)
            {
                s_halfSaid.Add(me); Say(me, "half_hp"); return;
            }
            if (Time.GetTicksMsec() - s_lastLineMs < 900) { return; }
            Say(me, HurtLines[s_hurt % HurtLines.Length]); s_hurt++;
        }

        public static void GreatApe(Creature me)
        {
            if (me == null || !me.IsAlive || s_apeSaid.Contains(me)) { return; }
            s_apeSaid.Add(me); Say(me, "great_ape");
        }
    }
}
