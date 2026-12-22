using System;
using Godot;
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

        public static void Say(Creature boss, string line)
        {
            try
            {
                Node2D body = VegetaCellStage.ModelRoot(boss);
                string path = Dir + line + ".wav";
                if (body != null && GodotObject.IsInstanceValid(body)) { VegetaFxKit.Play(body, "CellVoice", path, Db, false); }
                else { SayDetached(line); }
            }
            catch (Exception ex) { GD.PrintErr("[Vegeta][Cell] voice line " + line + " failed: " + ex.Message); }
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
