using System;
using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using VegetaMod.VegetaCode.Characters;
using VegetaMod.VegetaCode.Cards;
using VegetaMod.VegetaCode.Patches;

namespace VegetaMod.VegetaCode.Presentation
{
    public static class VegetaKiSfx
    {
        private const string Dir = "res://Vegeta/Audio/sfx/ki/";

        public const string GogetaFinalShineKamehameha = "gogeta_final_shine_kamehameha";
        public const string GogetaMeteorExplosion = "gogeta_meteor_explosion";
        public const string VegitoBansheeBlast = "vegito_banshee_blast";
        public const string VegitoBigBangFlash = "vegito_big_bang_flash";
        public const string VegitoFinalKamehameha = "vegito_final_kamehameha";
        public const string VegitoGodFinalKamehameha = "vegito_god_final_kamehameha";

        public static void Play(Creature me, string name)
        {
            PlayOn(me, name, 0);
        }

        // on player slot <slot> (sounds that may overlap use different slots)
        public static void PlayOn(Creature me, string name, int slot)
        {
            try
            {
                if (me == null || string.IsNullOrEmpty(name)) { return; }
                NCombatRoom room = NCombatRoom.Instance;
                NCreature node = room == null ? null : room.GetCreatureNode(me);
                if (node == null || node.Visuals == null || !GodotObject.IsInstanceValid(node.Visuals)) { return; }
                string player = slot == 0 ? "KiSfx" : "KiSfx" + slot;
                if (slot == 0) { s_starts.GetOrCreateValue(me).Count++; }
                VegetaFxKit.Play(node.Visuals, player, Dir + name + ".wav", Volume(name), false);
                if (name == "vegeta_hakai") { HakaiLevel(node.Visuals.GetNodeOrNull<AudioStreamPlayer>(new NodePath(player))); }
                float quiet = Silence(name);
                if (quiet > 0f)
                {
                    AudioStreamPlayer p = node.Visuals.GetNodeOrNull<AudioStreamPlayer>(new NodePath(player));
                    if (p != null && p.Playing) { p.Seek(quiet); }
                }
            }
            catch (Exception ex)
            {
                GD.PrintErr("[Vegeta] ki sound skipped: " + ex.Message);
            }
        }

        private static void HakaiLevel(AudioStreamPlayer p)
        {
            if (p == null || p.Stream == null) { return; }
            AudioStream mine = p.Stream;
            float length = (float)mine.GetLength();
            p.VolumeDb = HakaiAt(0f);
            Tween tw = p.CreateTween();
            tw.TweenMethod(Callable.From<float>(delegate (float t)
            {
                if (GodotObject.IsInstanceValid(p) && p.Playing && p.Stream == mine) { p.VolumeDb = HakaiAt(p.GetPlaybackPosition()); }
            }), 0f, length, length);
        }

        private static float HakaiAt(float t)
        {
            return 3f - 3f * VegetaKiPen.Soft(VegetaKiPen.Win(t, 3.75f, 4.2f));
        }

        private static float Silence(string name)
        {
            if (name == "cell_jr_hit") { return 0.32f; }                   // the swing first, the hit .10 s later (VegetaCellJuniorMoves.Swing)
            if (name == "fusion_split") { return 0.20f; }                  // the burst with the picture's (VegetaDefusion)
            if (name == "cell_swell") { return 0.12f; }
            if (name == "fusion_strike") { return 0.10f; }                 // the hit with his fist (VegetaVegitoPunch.HitAt)
            if (name == "vegito_galaxy_spirit_sword") { return 0.05f; }    // its four hits are then exactly his (.31, .56, .81, 1.05)
            if (name == "vegito_super_bajit_sword") { return 0.08f; }
            if (name == "vegeta_df_1") { return 0.085f; }                  // four firecrackers, .25 s apart; his punches are .21 s apart
            return 0f;
        }

        public static void PlayFrom(Creature me, string name, int slot, float from)
        {
            PlayOn(me, name, slot);
            NCombatRoom room = NCombatRoom.Instance;
            NCreature node = room == null || me == null ? null : room.GetCreatureNode(me);
            AudioStreamPlayer p = node == null || node.Visuals == null || !GodotObject.IsInstanceValid(node.Visuals) ? null : node.Visuals.GetNodeOrNull<AudioStreamPlayer>(new NodePath("KiSfx" + slot));
            if (p != null && p.Playing && from > 0f) { p.Seek(from); }
        }

        // on a player of its own, for someone who is dying: his own node may be gone before the sound is over
        public static void PlayFree(string name)
        {
            try
            {
                AudioStream s = VegetaBasics.LoadSound("sfx/ki/" + name + ".wav");
                if (s != null) { VegetaBasics.PlayOnce(s, Volume(name)); }
            }
            catch (Exception ex) { GD.PrintErr("[Vegeta] ki sound skipped: " + ex.Message); }
        }

        private sealed class Starts { internal int Count; }
        private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Creature, Starts> s_starts = new System.Runtime.CompilerServices.ConditionalWeakTable<Creature, Starts>();

        // <delay> s from now on his first player, unless another sound has begun there meanwhile (that one would have replaced this one anyway)
        public static void PlayAfterUnlessNext(Creature me, string name, float delay)
        {
            try
            {
                if (delay <= 0.001f) { PlayOn(me, name, 0); return; }
                SceneTree tree = Engine.GetMainLoop() as SceneTree;
                if (tree == null || me == null) { return; }
                Starts starts = s_starts.GetOrCreateValue(me);
                int before = starts.Count;
                tree.CreateTimer(delay, false, false, false).Timeout += delegate { if (!me.IsDead && starts.Count == before) { PlayOn(me, name, 0); } };
            }
            catch (Exception ex)
            {
                GD.PrintErr("[Vegeta] ki sound skipped: " + ex.Message);
            }
        }

        // <delay> s from now (game time, like the animations), on slot <slot>
        public static void PlayAfter(Creature me, string name, float delay, int slot)
        {
            try
            {
                if (delay <= 0.001f) { PlayOn(me, name, slot); return; }
                SceneTree tree = Engine.GetMainLoop() as SceneTree;
                if (tree == null || me == null) { return; }
                tree.CreateTimer(delay, false, false, false).Timeout += delegate { if (!me.IsDead) { PlayOn(me, name, slot); } };
            }
            catch (Exception ex)
            {
                GD.PrintErr("[Vegeta] ki sound skipped: " + ex.Message);
            }
        }

        // each sound's play volume (dB)
        public static float Volume(string name)
        {
            if (name == "android19_fall" || name == "cell_fall") { return -8.0f; }
            if (name == "vegeta_ki_blast") { return -8.4f; }
            if (name == "vegeta_energy_rings") { return -8.4f; }
            if (name == "vegeta_galick_gun") { return -6.5f; }
            if (name == "vegeta_final_shine_attack") { return -8.5f; }
            if (name == "vegeta_final_flash") { return -8.6f; }
            if (name == "vegeta_god_final_flash") { return -8.6f; }
            if (name == "vegeta_big_bang_attack") { return -8.6f; }
            if (name == "vegeta_final_explosion") { return -8.6f; }
            if (name == "vegeta_shine_shot") { return -8.4f; }
            if (name == "vegeta_ego_blast") { return -8.5f; }
            if (name == "vegeta_counter_blast") { return -8.4f; }
            if (name == "vegeta_ruthless_elimination") { return -8.3f; }
            if (name == "vegeta_df_boom") { return -8.9f; }
            if (name == "vegeta_power_ball") { return -8.6f; }
            if (name == "vegeta_hakai") { return -8.6f; }
            if (name == "vegeta_prince") { return -8.6f; }
            if (name == "vegeta_great_ape_destruction") { return -8.5f; }
            if (name == "vegeta_high_speed_impact") { return -8.5f; }
            if (name == "gogeta_spirit_flare") { return -8.6f; }
            if (name == "gogeta_drive_start") { return -10.9f; }
            if (name == "gogeta_drive_hit") { return -8.4f; }
            if (name == "gogeta_drive_end") { return -12.0f; }
            if (name == "gogeta_rising_vortex") { return -8.5f; }
            if (name == "gogeta_keep_up") { return -8.4f; }
            if (name == "vegito_blade_ignite") { return -7.7f; }
            if (name == "vegito_swing") { return -4.6f; }
            if (name == "vegito_swing2") { return -8.1f; }
            if (name == "vegito_blade_blast") { return -9.3f; }
            if (name == "vegito_galaxy_roll") { return -9.8f; }
            if (name == "vegito_galaxy_beam") { return -8.4f; }
            if (name == "vegito_saiyan_shield") { return -8.3f; }
            if (name == "vegito_pressure_sign") { return -8.5f; }
            if (name == "vegito_savage_counter") { return -8.4f; }
            if (name == "cell_semi_kamehameha") { return -8.6f; }
            if (name == "cell_perfect_kamehameha") { return -8.6f; }
            if (name == "cell_special_beam_cannon") { return -8.4f; }
            if (name == "cell_big_bang") { return -8.6f; }
            if (name == "cell_big_bang_impact") { return -8.6f; }
            if (name == "cell_finger_beam") { return -8.3f; }
            if (name == "cell_solar_charge") { return -8.6f; }
            if (name == "cell_solar_release") { return -8.6f; }
            if (name == "cell_self_destruct") { return -8.6f; }
            if (name == "cell_solar_flare") { return -8.6f; }
            if (name == "cell_tail_drain") { return -8.6f; }
            if (name == "cell_jr_hit") { return -11.7f; }
            if (name == "gogeta_stardust_breaker") { return -8.6f; }
            if (name == "gogeta_final_shine_kamehameha") { return -8.5f; }
            if (name == "gogeta_meteor_explosion") { return -8.6f; }
            if (name == "vegito_banshee_blast") { return -8.3f; }
            if (name == "vegito_big_bang_flash") { return -8.6f; }
            if (name == "vegito_final_kamehameha") { return -8.6f; }
            if (name == "vegito_god_final_kamehameha") { return -9.0f; }
            if (name == "android19_ki_volley") { return -8.5f; }
            if (name == "android19_steal_lifeforce") { return -8.4f; }
            if (name.StartsWith("vegeta_scene_", StringComparison.Ordinal)) { return name == "vegeta_scene_vegito_super_saiyan_4" ? -8.5f : -8.6f; }
            if (name == "vegeta_charge_ki") { return -8.6f; }
            if (name == "vegeta_disrupting_strike") { return -8.5f; }
            if (name == "fusion_dance") { return -8.6f; }
            if (name == "fusion_instant_transmission") { return -8.5f; }
            if (name == "cell_absorb_18") { return -8.6f; }
            if (name == "cell_full_power") { return -8.6f; }
            if (name == "android19_surge") { return -8.6f; }
            if (name == "vegeta_great_ape_form") { return -8.6f; }
            if (name == "vegeta_great_ape_moon") { return -8.6f; }
            if (name == "fusion_potara") { return -8.6f; }
            if (name == "fusion_split") { return -8.6f; }
            if (name == "vegeta_all_out_attack") { return -8.4f; }
            if (name == "vegeta_saibaman") { return -8.6f; }
            if (name == "cell_juniors_arrive") { return -8.5f; }
            if (name == "cell_swell") { return -8.6f; }
            if (name == "android19_punch") { return -8.5f; }
            if (name == "android19_absorption") { return -8.6f; }
            if (name == "vegeta_power_down") { return -12.6f; }
            if (name == "cell_reform") { return -8.6f; }
            if (name == "cell_regeneration") { return -12.0f; }
            if (name == "gogeta_punisher_shield") { return -8.3f; }
            if (name == "fusion_strike") { return -11.9f; }
            if (name == "fusion_charge_ki") { return -8.6f; }
            if (name == "vegeta_beerus_wisdom") { return -12.2f; }
            if (name == "vegeta_ignorance") { return -11.0f; }
            if (name == "vegeta_senzu_bean") { return -10.7f; }
            if (name == "vegeta_spiritual_body") { return -12.1f; }
            if (name == "vegeta_wounded_pride") { return -8.6f; }
            if (name == "vegeta_training") { return -10.8f; }
            if (name == "vegeta_calm") { return -10.2f; }
            if (name == "vegeta_rage") { return -8.5f; }
            if (name == "vegeta_wish") { return -12.6f; }
            if (name == "vegeta_df_1") { return -11.0f; }
            if (name == "vegeta_df_2") { return -11.1f; }
            if (name == "vegeta_df_3") { return -11.2f; }
            if (name == "vegeta_df_4") { return -11.0f; }
            if (name == "gogeta_drive_hit_1") { return -10.4f; }
            if (name == "gogeta_drive_hit_2") { return -10.2f; }
            if (name == "gogeta_drive_hit_3") { return -9.4f; }
            if (name == "gogeta_drive_hit_4") { return -8.3f; }
            if (name == "vegito_spirit_sword") { return -8.7f; }
            if (name == "vegito_super_bajit_sword") { return -7.8f; }
            if (name == "vegito_galaxy_spirit_sword") { return -8.4f; }
            if (name == "dodoria_scan") { return -12.0f; }
            if (name == "dodoria_scouter_boom") { return -8.6f; }
            if (name == "dodoria_punch") { return -8.6f; }
            if (name == "dodoria_tantrum") { return -8.6f; }
            if (name == "dodoria_buster_charge") { return -12.4f; }
            if (name == "dodoria_buster_throw") { return -9.5f; }
            if (name == "dodoria_buster_beams") { return -10.3f; }
            if (name == "dodoria_buster_blast") { return -8.1f; }
            if (name == "dodoria_spikes") { return -8.5f; }
            if (name == "dodoria_breath") { return -12.6f; }
            if (name == "dodoria_wave") { return -8.5f; }
            if (name == "dodoria_rush") { return -8.5f; }
            if (name == "dodoria_plea") { return -11.8f; }
            if (name == "dodoria_flee") { return -12.6f; }
            // LEVELS END
            return -5f;
        }
    }
}
