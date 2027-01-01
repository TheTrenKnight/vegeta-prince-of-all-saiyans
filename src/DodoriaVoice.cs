using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Nodes.Vfx;
using VegetaMod.VegetaCode.Characters;
using VegetaMod.VegetaCode.Config;
using VegetaMod.VegetaCode.Monsters.Cell;
using VegetaMod.VegetaCode.Patches;

namespace VegetaMod.VegetaCode.Monsters.FriezaForce
{
    internal static class DodoriaVoice
    {
        private const string Dir = "res://Vegeta/Audio/voice/dodoria_", Talk = "VEGETAMOD-DODORIA.talk.";
        private const float Db = -4f;

        // <delay> s from now, like the pictures of the move it belongs to
        internal static void SayAfter(Creature me, string line, float delay)
        {
            try
            {
                SceneTree tree = Engine.GetMainLoop() as SceneTree;
                if (me == null || tree == null) { return; }
                tree.CreateTimer(delay, false, false, false).Timeout += delegate { if (!me.IsDead) { Say(me, line); } };
            }
            catch (Exception ex) { VegetaLog.Caught(ex, "DodoriaVoice"); }
        }

        private static void Say(Creature me, string line)
        {
            try
            {
                Node2D body = VegetaCellStage.ModelRoot(me);
                if (body != null && GodotObject.IsInstanceValid(body)) { VegetaFxKit.Play(body, "DodoriaVoice", Dir + line + ".wav", Db, false); return; }
                AudioStream s = VegetaBasics.LoadSound("voice/dodoria_" + line + ".wav");
                if (s != null) { VegetaBasics.PlayOnce(s, Db); }
            }
            catch (Exception ex) { VegetaLog.Caught(ex, "DodoriaVoice"); }
        }

        private static Creature Vegeta(IEnumerable<Creature> players)
        {
            if (players == null) { return null; }
            foreach (Creature c in players)
            {
                if (c != null && c.IsPlayer && c.IsAlive && c.Player != null && c.Player.Character is VegetaMod.VegetaCode.Characters.Vegeta) { return c; }
            }
            return null;
        }

        // a speech bubble; returns how long it needs to be read (0: none was shown). <least>: at least so long
        private static float Bubble(string key, Creature who, VfxColor colour, float least = 0f)
        {
            try
            {
                string text = new LocString("monsters", Talk + key).GetFormattedText();
                float letter = 0f;
                foreach (char ch in text) { letter += ch > 0x2E80 ? 0.09f : 0.04f; }                 // a Chinese or Japanese sign says as much as two or three letters
                float seconds = Mathf.Max(least, 0.5f + letter);
                NSpeechBubbleVfx b = NSpeechBubbleVfx.Create(text, who, seconds, colour);
                Node place = b == null ? null : who.GetVfxContainer();
                if (place == null) { return 0f; }
                place.AddChildSafely(b);
                return seconds;
            }
            catch (Exception ex) { VegetaLog.Caught(ex, "DodoriaVoice"); return 0f; }
        }

        private static Task Read(float seconds, bool ending = false) { return seconds <= 0f ? Task.CompletedTask : Cmd.CustomScaledWait(seconds * 0.8f, seconds, ending, default(CancellationToken)); }

        // the whole talk of his plea
        internal static async Task Beg(Dodoria self, IReadOnlyList<Creature> players)
        {
            Creature me = self.Creature, vegeta = Vegeta(players);
            await Cmd.CustomScaledWait(0.55f, 0.55f, false, default(CancellationToken));
            if (VegetaModConfig.QuieterPrince) { Bubble(vegeta == null ? "PLEA_OTHER" : "PLEA", me, VfxColor.Purple); return; }
            if (vegeta == null) { await Read(Bubble("PLEA_OTHER", me, VfxColor.Purple)); return; }
            float longer = VegetaMod.VegetaCode.Helpers.VegetaVoiceLanguage.PleaExtra;
            Say(me, "plea_line");
            float first = Bubble("PLEA", me, VfxColor.Purple, 7.6f + longer);
            if (first > 0f) { await Cmd.CustomScaledWait(5.5f + longer, 5.5f + longer, false, default(CancellationToken)); }          // his voice and bubble go on to the end (7.6 s), Vegeta answers over it
            await Read(0.8f * Bubble("VEGETA_ASKS", vegeta, VfxColor.Blue));
            if (Bubble("REVEAL", me, VfxColor.Purple) > 0f) { await Cmd.CustomScaledWait(0.8f, 1f, false, default(CancellationToken)); }      // read while the next turn begins
        }

        // Vegeta's shout after him; how long it stays
        internal static float Shout(IReadOnlyList<Creature> players)
        {
            Creature vegeta = VegetaModConfig.QuieterPrince ? null : Vegeta(players);
            return vegeta == null ? 0f : Bubble("VEGETA_ESCAPED", vegeta, VfxColor.Blue);
        }

        // Vegeta over the fallen Dodoria
        internal static async Task LastWord(Creature him)
        {
            if (VegetaModConfig.QuieterPrince) { return; }
            ICombatState fight = him.CombatState;
            Creature vegeta = fight == null ? null : Vegeta(fight.PlayerCreatures);
            if (vegeta != null) { await Read(0.85f * Bubble("VEGETA_KILLS", vegeta, VfxColor.Blue), true); }
        }
    }
}
