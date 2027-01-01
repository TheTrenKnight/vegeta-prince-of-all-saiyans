using System;
using System.Collections.Generic;
using MegaCrit.Sts2.Core.Combat;
using Godot;
using VegetaMod.VegetaCode.Presentation;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models;
using VegetaMod.VegetaCode.Cards;
using VegetaMod.VegetaCode.Characters;

namespace VegetaMod.VegetaCode.Powers
{
    public static class VegetaGogetaVoice
    {
        private const string Voice = "res://Vegeta/Audio/voice/gogeta_";
        private const string Card = "VEGETAMOD-VEGETA_";
        private const float Db = -10f;
        public const float AppearDelay = 0.05f;   // after the dance's reveal

        private static AudioStreamPlayer s_line;
        private static AudioStreamPlayer s_hurt;
        private static AudioStreamPlayer s_beam;
        private const string BeamClip = Voice + "big_bang_x100.wav", TimesClip = Voice + "times_100.wav";
        private const float TimesDelay = 0.45f;   // the shout gets loud 0.1 s in: with the beam, which fires at 0.55 s
        private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Creature, object> s_lowHpSaid = new System.Runtime.CompilerServices.ConditionalWeakTable<Creature, object>();

        private static string One(Creature who, string line, int count, bool hit = false)
        {
            return Voice + line + "_" + (1 + VegetaSameShout.Roll(who, "gogeta_" + line, count, hit)) + ".wav";
        }

        private static bool Is(string id, string card)
        {
            return string.Equals(id, Card + card, StringComparison.OrdinalIgnoreCase);
        }

        // one voice at a time on each channel (move lines / hurt lines); a new line cuts the last
        private static void Say(string path, bool hurt, Creature who = null)      // who: his words, so the "Quieter Prince" gap starts with them
        {
            try
            {
                AudioStream s = VegetaFxKit.Sound(path);
                SceneTree tree = Engine.GetMainLoop() as SceneTree;
                if (s == null || tree == null || tree.Root == null) { return; }
                bool beam = path == BeamClip;
                AudioStreamPlayer p = hurt ? s_hurt : beam ? s_beam : s_line;
                if (!hurt && path != TimesClip)
                {
                    AudioStreamPlayer other = beam ? s_line : s_beam;
                    if (other != null && GodotObject.IsInstanceValid(other)) { other.Stop(); }
                }
                if (p == null || !GodotObject.IsInstanceValid(p))
                {
                    p = new AudioStreamPlayer();
                    p.Name = hurt ? "GogetaHurtVoice" : beam ? "GogetaBeamSound" : "GogetaVoice";
                    tree.Root.AddChild(p);
                    if (hurt) { s_hurt = p; } else if (beam) { s_beam = p; } else { s_line = p; }
                }
                p.Bus = VegetaMod.VegetaCode.Helpers.VegetaSoundVolume.BusFor(s);
                p.Stream = s;
                p.VolumeDb = 0f;
                p.Play();
                VegetaQuieterPrince.Spoke(who, s);
            }
            catch (Exception ex)
            {
                GD.PrintErr("[Vegeta] Gogeta voice failed: " + ex.Message);
            }
        }

        private static void SayLater(string path, float seconds, Creature who)
        {
            SceneTree tree = Engine.GetMainLoop() as SceneTree;
            if (tree == null) { return; }
            ICombatState fight = who == null ? null : who.CombatState;
            tree.CreateTimer(seconds, true, false, false).Timeout += delegate
            {
                CombatManager now = CombatManager.Instance;
                if (now == null || !now.IsInProgress || who == null || who.IsDead || fight == null || who.CombatState != fight) { return; }
                Say(path, false, who);
            };
        }

        // Metamoran Fusion: the dance line now, Gogeta's entrance line when he appears
        public static void FusionStart(Creature me, float reveal)
        {
            Say(Voice + "dance.wav", false, me);
            SayLater(Voice + "appears.wav", Math.Max(2.5f, reveal + AppearDelay), me);
        }

        public static void CardPlayed(Creature me, CardModel card)
        {
            string id = card != null && card.Id != null ? card.Id.Entry : null;
            if (me == null || id == null) { return; }
            bool ssj4 = me.HasPower<VegetaSuperSaiyan4GogetaPower>();
            string line = null;
            if (Is(id, "GOGETA_STRIKE")) { line = ssj4 ? One(me, "strike_ssj4", 4) : One(me, "strike", 5); }
            else if (Is(id, "GOGETA_DEFEND") || Is(id, "GOGETA_PUNISHER_SHIELD")) { line = One(me, "defend", 4); }
            else if (Is(id, "GOGETA_CHARGE_KI")) { line = Voice + "charge_ki.wav"; }
            else if (Is(id, "GOGETA_PUNISHER_DRIVE")) { line = Voice + "punisher_drive.wav"; }
            else if (Is(id, "GOGETA_STARDUST_BREAKER")) { line = Voice + "stardust_breaker.wav"; }
            else if (Is(id, "GOGETA_RISING_VORTEX")) { line = Voice + "rising_vortex.wav"; }
            else if (Is(id, "GOGETA_SPIRIT_FLARE")) { line = Voice + "spirit_flare.wav"; }
            else if (Is(id, "GOGETA_INSTANT_TRANSMISSION")) { line = Voice + "instant_transmission.wav"; }
            else if (Is(id, "GOGETA_KEEP_UP")) { line = Voice + "keep_up.wav"; }
            else if (Is(id, "GOGETA_BIG_BANG_KAMEHAMEHA")) { line = BeamClip; SayLater(TimesClip, TimesDelay, me); }
            else if (Is(id, "GOGETA_FINAL_SHINE_KAMEHAMEHA")) { line = Voice + "final_shine.wav"; }
            else if (Is(id, "GOGETA_METEOR_EXPLOSION")) { line = Voice + "meteor_explosion.wav"; }
            else if (Is(id, "GOGETA_LIMIT_ULTRA_KAMEHAMEHA")) { line = Voice + "limit_ultra_kamehameha.wav"; }
            else if (Is(id, "SUPER_SAIYAN_GOGETA")) { line = Voice + "transform_ssj.wav"; }
            else if (Is(id, "SUPER_SAIYAN4_GOGETA")) { line = Voice + "transform_ssj4.wav"; }
            else if (Is(id, "GOGETA_BLUE")) { line = Voice + "transform_blue.wav"; }
            if (line == null) { return; }
            bool common = Is(id, "GOGETA_STRIKE") || Is(id, "GOGETA_DEFEND") || Is(id, "GOGETA_CHARGE_KI");
            if (common && VegetaQuieterPrince.Quiet(me)) { return; }
            string form = VegetaFormSounds.Of(me, id);
            if (form == null) { Say(line, false, me); }
            else if (!VegetaTransformScene.GoesOn(me, id)) { VegetaFormSounds.Later(me, VegetaFormSounds.LineAt(me, form), delegate { Say(line, false, me); }); }
        }

        // a hit that got through: one of his hurt lines, or (the first time in a fight at half HP or below) one of his low-HP lines
        public static void Hurt(Creature me)
        {
            if (me == null || me.IsDead) { return; }
            if (me.MaxHp > 0 && me.CurrentHp * 2 <= me.MaxHp)
            {
                object fight = me.CombatState;
                object said;
                if (fight != null && !(s_lowHpSaid.TryGetValue(me, out said) && ReferenceEquals(said, fight)))
                {
                    s_lowHpSaid.AddOrUpdate(me, fight);
                    Say(One(me, "low_hp", 3, true), true, me);
                    return;
                }
            }
            Say(One(me, "hurt", 5, true), true);
        }

        public static void Defusion(Creature me) { Say(Voice + "defusion.wav", false, me); }

        public static void Death() { Say(Voice + "death.wav", true); }

        // the fight ended while fused: the next won-fight line is Gogeta's (VegetaVoiceLines.Won checks it)
        public static void WinPending()
        {
            VegetaVoiceLines.GogetaWinUntilMs = Time.GetTicksMsec() + 8000;
        }
    }
}
