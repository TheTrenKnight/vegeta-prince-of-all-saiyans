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
            Creature speaker = null;
            bool line = false;      // words or a shout of his, not a grunt or an effect
            try
            {
                speaker = OwnerOf(visualsRoot);
                if (path != null && path.StartsWith(Combat, StringComparison.Ordinal) && Fused(speaker)) { return; }
                string swapped = Swap(path, speaker);
                if (swapped != null && swapped.Length == 0) { delayedShout = null; return; }   // he is still cursing about the last hit
                if (path != null && path.StartsWith(Combat + "charge/", StringComparison.Ordinal) && noteFrame == Engine.GetProcessFrames() && noteWho == speaker)
                {
                    string form = VegetaFormSounds.Of(speaker, noteCard);
                    if (form != null && !Is(noteCard, "SUPER_VEGETA"))
                    {
                        if (VegetaTransformScene.GoesOn(speaker, noteCard)) { return; }
                        string mine = VegetaFormSounds.LineOf(speaker, form);
                        AudioStream own = mine == null ? null : VegetaFxKit.Sound(mine);
                        if (own == null) { own = VegetaFxKit.Sound(swapped); }
                        if (own == null) { own = VegetaFxKit.Sound(path); }
                        Creature he = speaker;
                        VegetaFormSounds.Later(he, VegetaFormSounds.LineAt(he, form), delegate
                        {
                            if (own == null || visualsRoot == null || !GodotObject.IsInstanceValid(visualsRoot) || !visualsRoot.IsInsideTree()) { return; }
                            Emit(visualsRoot, playerName, own, volumeDb, false);
                            VegetaQuieterPrince.Spoke(he, own);
                        });
                        return;
                    }
                }
                line = Line(swapped);
                if (line && Common(swapped) && VegetaQuieterPrince.Quiet(speaker)) { delayedShout = null; return; }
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
            if (line) { VegetaQuieterPrince.Spoke(speaker, s); }
            if (shout != null)
            {
                Shout(visualsRoot, shout, volumeDb, varyPitch);
            }
        }

        internal static bool Line(string path)
        {
            if (path == null) { return false; }
            if (path.StartsWith(Voice + "hurt_", StringComparison.Ordinal)) { return false; }   // a grunt
            if (path.StartsWith(Voice, StringComparison.Ordinal)) { return true; }
            return path.StartsWith(Combat, StringComparison.Ordinal) && path != Combat + "hit/sfx_hit_light_a.wav" && path != Combat + "skill/sfx_battle_armor.wav";
        }

        // the shouts that come again and again on ordinary cards ("Quieter Prince" leaves some of them out)
        internal static bool Common(string path)
        {
            return path.StartsWith(Voice + "attack_", StringComparison.Ordinal) || path.StartsWith(Voice + "defend_", StringComparison.Ordinal)
                || path == Voice + "charge_ki_line.wav" || path == Combat + "charge/sfx_charge_up_a.wav" || path == Combat + "skill/sfx_skill_generic_a.wav"
                || path == Combat + "attack_windup/sfx_attack_windup_a.wav" || path == Combat + "defend/sfx_defend_a.wav";
        }

        private static void Emit(Node visualsRoot, string playerName, AudioStream s, float volumeDb, bool varyPitch)
        {
            AudioStreamPlayer p = visualsRoot.GetNodeOrNull<AudioStreamPlayer>(playerName);
            if (p == null)
            {
                p = new AudioStreamPlayer();
                p.Name = playerName;
                visualsRoot.AddChild(p);
            }
            p.Bus = VegetaMod.VegetaCode.Helpers.VegetaSoundVolume.BusFor(s);
            p.Stream = s;
            p.VolumeDb = 0f;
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
        private static string Next(Creature who, string line, int count)
        {
            int n = VegetaSameShout.Turn(who, line, count);
            if (n >= 0) { return Voice + line + "_" + (n + 1) + ".wav"; }
            n = turns.TryGetValue(line, out n) ? (n + 1) % count : (int)(GD.Randi() % (uint)count);
            turns[line] = n;
            return Voice + line + "_" + (n + 1) + ".wav";
        }

        private static string OneOf(Creature who, string line, int count, bool hit = false)
        {
            return Voice + line + "_" + (1 + VegetaSameShout.Roll(who, line, count, hit)) + ".wav";
        }

        private static string Swap(string path, Creature speaker)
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
                return Hurt(hitFrame == frame ? hitWho : null, speaker);
            }
            if (file == "defend/sfx_defend_a.wav")
            {
                if (Is(card, "SAIYAN_PRIDE"))
                {
                    return Voice + "saiyan_pride.wav";
                }
                return prince ? OneOf(speaker, "prince", 2) : Next(speaker, "defend", 4);
            }
            if (file == "attack_windup/sfx_attack_windup_a.wav")
            {
                if (Is(card, "FULL_POWER_FINAL_EXPLOSION"))
                {
                    return Voice + "final_explosion.wav";
                }
                if (prince)
                {
                    return OneOf(speaker, "prince", 2);
                }
                return God(who) ? Next(speaker, "attack_god", 5) : Next(speaker, "attack", 6);
            }
            if (file == "skill/sfx_skill_generic_a.wav" || file == "charge/sfx_charge_up_a.wav")
            {
                return Is(card, "CHARGE_KI") ? Voice + "charge_ki_line.wav" : prince ? OneOf(speaker, "prince", 2) : path;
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
            tree.CreateTimer(BuildUp + VegetaMod.VegetaCode.Helpers.VegetaVoiceLanguage.FlashExtra, true, false, false).Timeout += delegate
            {
                try
                {
                    if (GodotObject.IsInstanceValid(visualsRoot) && visualsRoot.IsInsideTree())
                    {
                        Emit(visualsRoot, "FinalFlashShout", s, volumeDb, varyPitch);
                        VegetaQuieterPrince.Spoke(OwnerOf(visualsRoot), s);
                    }
                }
                catch (Exception __caught3) { VegetaMod.VegetaCode.Characters.VegetaLog.Caught(__caught3, "VegetaVoiceLines");
                }
            };
        }

        private const ulong CurseMs = 1300, CurseJapaneseMs = 1750;   // the Japanese "Damn it!" is 1.7 s long
        private sealed class HurtNote { internal ulong CurseUntil, LowHpUntil; internal int SinceCurse; }
        private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Creature, HurtNote> hurtNotes = new System.Runtime.CompilerServices.ConditionalWeakTable<Creature, HurtNote>();

        private static string Hurt(Creature who, Creature speaker)
        {
            ulong now = Time.GetTicksMsec();
            if (who == null) { return OneOf(speaker, "hurt", 3, true); }
            HurtNote note = hurtNotes.GetOrCreateValue(who);
            bool low = LowHp(who);
            if (low) { note.LowHpUntil = now + 4000; }
            bool together = VegetaSameShout.CoOp;
            if (together) { note.SinceCurse++; }
            if (now < note.CurseUntil && !low) { return ""; }
            if (!together) { note.SinceCurse++; }
            if (now >= note.LowHpUntil && note.SinceCurse > 6 && VegetaSameShout.Roll(who, "damn_it", 5, true) == 0)
            {
                note.SinceCurse = 0; note.CurseUntil = now + (VegetaMod.VegetaCode.Helpers.VegetaVoiceLanguage.Japanese ? CurseJapaneseMs : CurseMs);
                return Voice + "damn_it.wav";
            }
            note.CurseUntil = 0;
            return OneOf(who, "hurt", 3, true);   // any of the three, by chance
        }

        internal static void Fell(NCreature node)
        {
            Creature c = node == null ? null : node.Entity;
            if (c == null || node.Visuals == null || !VegetaFxKit.IsVegeta(c) || Fused(c) || VegetaGogetaPower.FellFused(c)) { return; }
            Play(node.Visuals, "HitSfx", Voice + "last_words.wav", -4f, false);
        }

        // the first time in a fight he is at half HP or below after a hit; true: he says it now
        private static bool LowHp(Creature c)
        {
            if (c == null || c.IsDead || !VegetaFxKit.IsVegeta(c) || c.MaxHp <= 0 || c.CurrentHp * 2 > c.MaxHp)
            {
                return false;
            }
            object fight = c.CombatState;
            object said;
            if (fight == null || (lowHpSaid.TryGetValue(c, out said) && ReferenceEquals(said, fight)))
            {
                return false;
            }
            lowHpSaid.AddOrUpdate(c, fight);
            NCombatRoom room = NCombatRoom.Instance;
            NCreature node = room != null ? room.GetCreatureNode(c) : null;
            if (node != null && node.Visuals != null)
            {
                Play(node.Visuals, "VoiceSfx", Voice + "low_hp.wav", -4f, false);
            }
            return true;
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
                    string g = vegito ? "res://Vegeta/Audio/voice/vegito_win.wav" : "res://Vegeta/Audio/voice/gogeta_win_" + (1 + VegetaSameShout.Roll(null, "gogeta_win", 4)) + ".wav";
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
                string line = OneOf(null, "win", 2);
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
