using System;
using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using VegetaMod.VegetaCode.Characters;
using VegetaMod.VegetaCode.Cards;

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
                VegetaFxKit.Play(node.Visuals, slot == 0 ? "KiSfx" : "KiSfx" + slot, Dir + name + ".wav", Volume(name), false);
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
            if (name == "vegeta_ki_blast") { return -8.5f; }
            if (name == "vegeta_energy_rings") { return -8.6f; }
            if (name == "vegeta_galick_gun") { return -6.5f; }
            if (name == "vegeta_final_shine_attack") { return -8.9f; }
            if (name == "vegeta_final_flash") { return -9.7f; }
            if (name == "vegeta_god_final_flash") { return -9.3f; }
            if (name == "vegeta_big_bang_attack") { return -10.3f; }
            if (name == "vegeta_final_explosion") { return -10.1f; }
            if (name == "vegeta_shine_shot") { return -6.5f; }
            if (name == "vegeta_ego_blast") { return -10.3f; }
            if (name == "vegeta_counter_blast") { return -9.3f; }
            if (name == "vegeta_ruthless_elimination") { return -9.1f; }
            if (name == "vegeta_df_boom") { return -8.9f; }
            if (name == "vegeta_power_ball") { return -6.6f; }
            if (name == "vegeta_hakai") { return -10.7f; }
            if (name == "vegeta_prince") { return -5.6f; }
            if (name == "vegeta_great_ape_destruction") { return -8.0f; }
            if (name == "vegeta_high_speed_impact") { return -10.0f; }
            if (name == "gogeta_spirit_flare") { return -6.1f; }
            if (name == "gogeta_drive_start") { return -5.1f; }
            if (name == "gogeta_drive_hit") { return -8.4f; }
            if (name == "gogeta_drive_end") { return -4.3f; }
            if (name == "gogeta_rising_vortex") { return -6.7f; }
            if (name == "gogeta_keep_up") { return -5.9f; }
            if (name == "vegito_blade_ignite") { return -7.7f; }
            if (name == "vegito_swing") { return -4.6f; }
            if (name == "vegito_swing2") { return -8.1f; }
            if (name == "vegito_blade_blast") { return -9.3f; }
            if (name == "vegito_galaxy_roll") { return -9.8f; }
            if (name == "vegito_galaxy_beam") { return -8.4f; }
            if (name == "vegito_saiyan_shield") { return -7.6f; }
            if (name == "vegito_pressure_sign") { return -4.9f; }
            if (name == "vegito_savage_counter") { return -6.6f; }
            if (name == "cell_semi_kamehameha") { return -9.4f; }
            if (name == "cell_perfect_kamehameha") { return -7.8f; }
            if (name == "cell_special_beam_cannon") { return -9.7f; }
            if (name == "cell_big_bang") { return -7.7f; }
            if (name == "cell_big_bang_impact") { return -10.0f; }
            if (name == "cell_finger_beam") { return -6.8f; }
            if (name == "cell_solar_charge") { return -9.5f; }
            if (name == "cell_solar_release") { return -9.1f; }
            if (name == "cell_self_destruct") { return -10.0f; }
            if (name == "cell_solar_flare") { return -7.6f; }
            if (name == "cell_tail_drain") { return -7.5f; }
            if (name == "cell_jr_hit") { return -8.7f; }
            if (name == "gogeta_stardust_breaker") { return -6.6f; }
            if (name == "gogeta_final_shine_kamehameha") { return -8.1f; }
            if (name == "gogeta_meteor_explosion") { return -9.5f; }
            if (name == "vegito_banshee_blast") { return -6.8f; }
            if (name == "vegito_big_bang_flash") { return -10.5f; }
            if (name == "vegito_final_kamehameha") { return -8.5f; }
            if (name == "vegito_god_final_kamehameha") { return -9.0f; }
            if (name == "android19_ki_volley") { return -5.6f; }
            if (name == "android19_steal_lifeforce") { return -6.5f; }
            // LEVELS END
            return -5f;
        }
    }
}
