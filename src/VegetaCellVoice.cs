using System;
using System.Threading;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using VegetaMod.VegetaCode.Characters;
using VegetaMod.VegetaCode.Cards;
using VegetaMod.VegetaCode.Patches;

namespace VegetaMod.VegetaCode.Monsters.Cell
{
    public static class VegetaCellVoice
    {
        private const string Dir = "res://Vegeta/Audio/voice/cell_";
        private const float Db = -4f;
        private const float DetachedDb = -4f;

        private static string s_line = "";
        private static ulong s_until;

        public static async Task Finish(string line, float most)
        {
            ulong now = Time.GetTicksMsec();
            if (s_line != line || s_until <= now || VegetaMod.VegetaCode.Config.VegetaModConfig.VoicesMuted || VegetaMod.VegetaCode.Config.VegetaModConfig.VoiceVolume <= 0) { return; }
            float left = Math.Min(most, (s_until - now) / 1000f);
            await Cmd.CustomScaledWait(left, left, false, default(CancellationToken));
        }

        public static void Say(Creature boss, string line)
        {
            try
            {
                AudioStream sound = VegetaBasics.LoadSound("voice/cell_" + line + ".wav");
                s_line = line;
                s_until = Time.GetTicksMsec() + (ulong)(sound == null ? 0.0 : sound.GetLength() * 1000.0);
                Node2D body = VegetaCellStage.ModelRoot(boss);
                string path = Dir + line + ".wav";
                if (body != null && GodotObject.IsInstanceValid(body)) { VegetaFxKit.Play(body, "CellVoice", path, Db, false); }
                else { SayDetached(line); }
            }
            catch (Exception ex) { GD.PrintErr("[Vegeta][Cell] voice line " + line + " failed: " + ex.Message); }
        }

        // says <line> as soon as <first> is over, if he is still saying that; the fight goes on meanwhile.
        public static void SayAfter(Creature boss, string line, string first)
        {
            ulong now = Time.GetTicksMsec(), until = s_until;
            SceneTree tree = Engine.GetMainLoop() as SceneTree;
            if (tree == null || s_line != first || until <= now) { Say(boss, line); return; }
            tree.CreateTimer((until - now) / 1000.0, false, false, false).Timeout += delegate
            {
                try
                {
                    if (boss == null || boss.IsDead || s_line != first || s_until != until || !CombatManager.Instance.IsInProgress || VegetaCellStage.ModelRoot(boss) == null) { return; }
                    Say(boss, line);
                }
                catch (Exception ex) { GD.PrintErr("[Vegeta][Cell] voice line " + line + " failed: " + ex.Message); }
            };
        }

        public static void SayDetached(string line)
        {
            try
            {
                AudioStream s = VegetaBasics.LoadSound("voice/cell_" + line + ".wav");
                if (s != null) { VegetaBasics.PlayOnce(s, DetachedDb); }
            }
            catch (Exception ex) { GD.PrintErr("[Vegeta][Cell] voice line " + line + " failed: " + ex.Message); }
        }
    }
}
