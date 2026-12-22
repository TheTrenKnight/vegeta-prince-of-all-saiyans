using System;
using System.Collections.Generic;
using Godot;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Rooms;
using VegetaMod.VegetaCode.Cards;
using VegetaMod.VegetaCode.Encounters;
using VegetaMod.VegetaCode.Powers;
using VegetaMod.VegetaCode.Presentation;
using VegetaMod.VegetaCode.Patches;

namespace VegetaMod.VegetaCode.Characters
{
    // Vegeta's voice lines.
    // Files are res://Vegeta/Audio/voice/vegeta_<line>.wav.
    public static class VegetaVoiceLines
    {
        private const string Voice = "res://Vegeta/Audio/voice/vegeta_";
        private const string Combat = "res://Vegeta/Audio/sfx/combat/";
        private const string Card = "VEGETAMOD-VEGETA_";

        private static string noteCard;
        private static Creature noteWho;
        private static ulong noteFrame = ulong.MaxValue;
        private static Creature hitWho;
        private static ulong hitFrame = ulong.MaxValue;
        private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Creature, object> lowHpSaid = new System.Runtime.CompilerServices.ConditionalWeakTable<Creature, object>();
        private static readonly Dictionary<string, int> turns = new Dictionary<string, int>();
        // Final Flash / God Final Flash: his build-up line plays as the charge starts and the shout BuildUp seconds later
        private const float BuildUp = 2f;
        private static string delayedShout;
        private const float WinDb = -10f;

        // Gogeta: while a Vegeta is fused his own voice shouts are muted (Gogeta has his lines, VegetaGogetaVoice), and a fight won
        // while fused ends on one of Gogeta's lines (set by VegetaGogetaVoice.WinPending at the fight's end; the fusion itself ends
        // with the fight, so it is a time window).
        public static ulong GogetaWinUntilMs;
        public static ulong VegitoWinUntilMs;

        private static bool Fused(Creature c)
        {
            if (c == null) { return false; }
            foreach (PowerModel p in c.Powers) { if (p != null && (p is VegetaGogetaPower || p is VegetaVegitoPower)) { return true; } }
            return false;
        }

        private static Creature OwnerOf(Node n)
        {
            for (Node at = n; at != null; at = at.GetParent()) { NCreature c = at as NCreature; if (c != null) { return c.Entity; } }
            return null;
        }

        public static void Note(Player player, CardPlay cardPlay)
        {
            try
            {
                CardModel card = cardPlay != null ? cardPlay.Card : null;
                noteCard = card != null && card.Id != null ? card.Id.Entry : null;
                noteWho = player != null ? player.Creature : null;
                noteFrame = Engine.GetProcessFrames();
            }
            catch (Exception __caught1) { VegetaMod.VegetaCode.Characters.VegetaLog.Caught(__caught1, "VegetaVoiceLines");
                noteFrame = ulong.MaxValue;
            }
        }

        public static void NoteHit(Creature creature)
        {
            hitWho = creature;
            hitFrame = Engine.GetProcessFrames();
        }

        // VegetaFxKit.Play's body, with the path swapped first
        public static void Play(Node visualsRoot, string playerName, string path, float volumeDb, bool varyPitch)
        {
            AudioStream s = null;
            delayedShout = null;
            try
            {
                if (path != null && path.StartsWith(Combat, StringComparison.Ordinal) && Fused(OwnerOf(visualsRoot))) { return; }
                string swapped = Swap(path);
                if (swapped != path)
                {
                    s = VegetaFxKit.Sound(swapped);
                }
            }
            catch (Exception __caught2) { VegetaMod.VegetaCode.Characters.VegetaLog.Caught(__caught2, "VegetaVoiceLines");
                s = null;
            }
            string shout = s != null ? delayedShout : null;   // a missing build-up file falls back to the old shout, right away
            delayedShout = null;
            if (s == null)
            {
                s = VegetaFxKit.Sound(path);
            }
            if (s == null || visualsRoot == null)
            {
                return;
            }
            Emit(visualsRoot, playerName, s, volumeDb, varyPitch);
            if (shout != null)
            {
                Shout(visualsRoot, shout, volumeDb, varyPitch);
            }
        }

        private static void Emit(Node visualsRoot, string playerName, AudioStream s, float volumeDb, bool varyPitch)
        {
            AudioStreamPlayer2D p = visualsRoot.GetNodeOrNull<AudioStreamPlayer2D>(playerName);
            if (p == null)
            {
                p = new AudioStreamPlayer2D();
                p.Bus = "SFX";
                p.Attenuation = 0f;
                p.MaxDistance = 100000f;
                p.Name = playerName;
                p.VolumeDb = volumeDb;
                visualsRoot.AddChild(p);
            }
            p.Stream = s;
            p.VolumeDb = volumeDb;
            p.PitchScale = varyPitch ? (float)GD.RandRange(0.97, 1.03) : 1f;
            p.Play();
        }

        private static bool Is(string id, string card)
        {
            return string.Equals(id, Card + card, StringComparison.OrdinalIgnoreCase);
        }

        private static bool God(Creature c)
        {
            return c != null && (c.HasPower<VegetaSuperSaiyanGodPower>() || c.HasPower<VegetaSuperSaiyanBluePower>() || c.HasPower<VegetaSuperSaiyanBlueEvolvedPower>()
                || c.HasPower<VegetaUltraEgoPower>() || c.HasPower<VegetaUltraEgoDestroyerPower>());
        }

        private static bool SuperSaiyan(Creature c)
        {
            return c != null && !c.HasPower<VegetaMajinPower>() && (c.HasPower<VegetaSuperSaiyanPower>() || c.HasPower<VegetaSuperVegetaPower>() || c.HasPower<VegetaSuperSaiyan4Power>());
        }

        // the next line of a rotation: they take turns, starting from a random one
        private static string Next(string line, int count)
        {
            int n;
            n = turns.TryGetValue(line, out n) ? (n + 1) % count : (int)(GD.Randi() % (uint)count);
            turns[line] = n;
            return Voice + line + "_" + (n + 1) + ".wav";
        }

        private static string OneOf(string line, int count)
        {
            return Voice + line + "_" + (1 + (int)(GD.Randi() % (uint)count)) + ".wav";
        }

        private static string Swap(string path)
        {
            if (path == null || !path.StartsWith(Combat, StringComparison.Ordinal))
            {
                return path;
            }
            ulong frame = Engine.GetProcessFrames();
            string card = noteFrame == frame ? noteCard : null;
            Creature who = noteFrame == frame ? noteWho : null;
            string file = path.Substring(Combat.Length);
            bool prince = Is(card, "PRINCE_OF_ALL_SAIYANS");
            if (file == "hit/sfx_hit_light_a.wav")
            {
                if (hitFrame == frame)
                {
                    LowHp(hitWho);
                }
                return path;
            }
            if (file == "defend/sfx_defend_a.wav")
            {
                if (Is(card, "SAIYAN_PRIDE"))
                {
                    return Voice + "saiyan_pride.wav";
                }
                return prince ? OneOf("prince", 2) : Next("defend", 4);
            }
            if (file == "attack_windup/sfx_attack_windup_a.wav")
            {
                if (Is(card, "FULL_POWER_FINAL_EXPLOSION"))
                {
                    return Voice + "final_explosion.wav";
                }
                if (prince)
                {
                    return OneOf("prince", 2);
                }
                return God(who) ? Next("attack_god", 5) : Next("attack", 6);
            }
            if (file == "skill/sfx_skill_generic_a.wav" || file == "charge/sfx_charge_up_a.wav")
            {
                return prince ? OneOf("prince", 2) : path;
            }
            if (file == "attack_windup/sfx_big_bang_attack_a.wav")
            {
                return God(who) ? Voice + "big_bang_god.wav" : SuperSaiyan(who) ? Voice + "big_bang_ssj.wav" : path;
            }
            if (file == "attack_windup/sfx_final_flash_a.wav")
            {
                if (Is(card, "GOD_FINAL_FLASH") || Is(card, "FINAL_FLASH"))
                {
                    delayedShout = Is(card, "GOD_FINAL_FLASH") ? Voice + "god_final_flash.wav" : path;
                    return Voice + "final_flash_buildup.wav";
                }
                return path;
            }
            if (file == "attack_windup/sfx_final_explosion_a.wav")
            {
                return Voice + "final_explosion.wav";
            }
            if (file == "attack_windup/sfx_final_shine_attack_a.wav")
            {
                return Voice + "final_shine.wav";
            }
            if (file == "charge/sfx_transform_divine_a.wav")
            {
                return Is(card, "SUPER_SAIYAN_GOD_TRANSFORM") ? Voice + "transform_god.wav" : path;
            }
            if (file == "charge/sfx_transform_ui_a.wav")
            {
                return Is(card, "ULTRA_EGO_DESTROYER") ? Voice + "ultra_ego_destroyer.wav" : Voice + "ultra_ego.wav";
            }
            return path;
        }

        // the Final Flash shout, BuildUp seconds after the build-up line (keeps time through hit-stop, like the beam's tween)
        private static void Shout(Node visualsRoot, string path, float volumeDb, bool varyPitch)
        {
            SceneTree tree = visualsRoot.IsInsideTree() ? visualsRoot.GetTree() : null;
            AudioStream s = VegetaFxKit.Sound(path);
            if (tree == null || s == null)
            {
                return;
            }
            tree.CreateTimer(BuildUp, true, false, false).Timeout += delegate
            {
                try
                {
                    if (GodotObject.IsInstanceValid(visualsRoot) && visualsRoot.IsInsideTree())
                    {
                        Emit(visualsRoot, "FinalFlashShout", s, volumeDb, varyPitch);
                    }
                }
                catch (Exception __caught3) { VegetaMod.VegetaCode.Characters.VegetaLog.Caught(__caught3, "VegetaVoiceLines");
                }
            };
        }

        // the first time in a fight he is at half HP or below after a hit
        private static void LowHp(Creature c)
        {
            if (c == null || c.IsDead || !VegetaFxKit.IsVegeta(c) || c.MaxHp <= 0 || c.CurrentHp * 2 > c.MaxHp)
            {
                return;
            }
            object fight = c.CombatState;
            object said;
            if (fight == null || (lowHpSaid.TryGetValue(c, out said) && ReferenceEquals(said, fight)))
            {
                return;
            }
            lowHpSaid.AddOrUpdate(c, fight);
            NCombatRoom room = NCombatRoom.Instance;
            NCreature node = room != null ? room.GetCreatureNode(c) : null;
            if (node != null && node.Visuals != null)
            {
                Play(node.Visuals, "VoiceSfx", Voice + "low_hp.wav", -4f, false);
            }
        }

        // a fight won: one of his two lines, after Cell's last words in the Cell Games
        public static void Won(CombatRoom room)
        {
            try
            {
                bool vegito = Time.GetTicksMsec() < VegitoWinUntilMs;
                if (vegito || Time.GetTicksMsec() < GogetaWinUntilMs)
                {
                    GogetaWinUntilMs = 0;
                    VegitoWinUntilMs = 0;
                    string g = vegito ? "res://Vegeta/Audio/voice/vegito_win.wav" : "res://Vegeta/Audio/voice/gogeta_win_" + (1 + (int)(GD.Randi() % 4u)) + ".wav";
                    SceneTree gt = Engine.GetMainLoop() as SceneTree;
                    float gw = 0.35f;
                    if (room != null && room.Encounter is CellBossEncounter)
                    {
                        AudioStream cl = VegetaFxKit.Sound("res://Vegeta/Audio/voice/cell_defeat.wav");
                        gw = (cl != null ? (float)cl.GetLength() : 3f) + 0.4f;
                    }
                    if (gt != null) { gt.CreateTimer(gw, false, false, false).Timeout += delegate { AudioStream a = VegetaFxKit.Sound(g); if (a != null) { VegetaBasics.PlayOnce(a, WinDb); } }; }
                    return;
                }
                bool vegeta = false;
                if (room != null && room.Allies != null)
                {
                    foreach (Creature c in room.Allies)
                    {
                        if (c != null && !c.IsDead && VegetaFxKit.IsVegeta(c))
                        {
                            vegeta = true;
                            break;
                        }
                    }
                }
                if (!vegeta)
                {
                    return;
                }
                string line = OneOf("win", 2);
                float wait = 0.35f;
                if (room.Encounter is CellBossEncounter)
                {
                    AudioStream last = VegetaFxKit.Sound("res://Vegeta/Audio/voice/cell_defeat.wav");
                    wait = (last != null ? (float)last.GetLength() : 3f) + 0.4f;
                }
                SceneTree tree = Engine.GetMainLoop() as SceneTree;
                if (tree == null)
                {
                    return;
                }
                tree.CreateTimer(wait, false, false, false).Timeout += delegate
                {
                    try
                    {
                        AudioStream s = VegetaFxKit.Sound(line);
                        if (s != null)
                        {
                            VegetaBasics.PlayOnce(s, WinDb);
                        }
                    }
                    catch (Exception __caught4) { VegetaMod.VegetaCode.Characters.VegetaLog.Caught(__caught4, "VegetaVoiceLines");
                    }
                };
            }
            catch (Exception ex)
            {
                GD.PrintErr("[Vegeta] win line failed: " + ex.Message);
            }
        }
    }
}
