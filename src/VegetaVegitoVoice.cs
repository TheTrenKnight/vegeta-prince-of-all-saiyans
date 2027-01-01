using System;
using MegaCrit.Sts2.Core.Combat;
using Godot;
using VegetaMod.VegetaCode.Presentation;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models;
using VegetaMod.VegetaCode.Cards;
using VegetaMod.VegetaCode.Characters;

namespace VegetaMod.VegetaCode.Powers
{
    // Files: res://Vegeta/Audio/voice/vegito_<line>.wav.
    public static class VegetaVegitoVoice
    {
        private const string Voice = "res://Vegeta/Audio/voice/vegito_";
        private const string Card = "VEGETAMOD-VEGETA_";
        private const float Db = -10f;
        private const float AppearDelay = 0.05f;   // after his Potara fusion's reveal
        private const int Strikes = 6;

        private static AudioStreamPlayer s_line;
        private static AudioStreamPlayer s_hurt;
        private static int s_strike;
        private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Creature, object> s_lowHpSaid = new System.Runtime.CompilerServices.ConditionalWeakTable<Creature, object>();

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
                AudioStreamPlayer p = hurt ? s_hurt : s_line;
                if (p == null || !GodotObject.IsInstanceValid(p))
                {
                    p = new AudioStreamPlayer();
                    p.Name = hurt ? "VegitoHurtVoice" : "VegitoVoice";
                    tree.Root.AddChild(p);
                    if (hurt) { s_hurt = p; } else { s_line = p; }
                }
                p.Bus = VegetaMod.VegetaCode.Helpers.VegetaSoundVolume.BusFor(s);
                p.Stream = s;
                p.VolumeDb = 0f;
                p.Play();
                VegetaQuieterPrince.Spoke(who, s);
            }
            catch (Exception ex)
            {
                GD.PrintErr("[Vegeta] Vegito voice failed: " + ex.Message);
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

        // Potara Earrings: his fusion line now (3.96 s, over the Potara fusion), his entrance line when he appears
        public static void FusionStart(Creature me, float reveal)
        {
            Say(Voice + "fusion.wav", false, me);
            SayLater(Voice + "appears.wav", Math.Max(4.1f + VegetaMod.VegetaCode.Helpers.VegetaVoiceLanguage.PotaraExtra, reveal + AppearDelay), me);
        }

        public static void CardPlayed(Creature me, CardModel card)
        {
            string id = card != null && card.Id != null ? card.Id.Entry : null;
            if (me == null || id == null) { return; }
            string line = null;
            if (Is(id, "VEGITO_STRIKE")) { int turn = VegetaSameShout.Turn(me, "vegito_strike", Strikes); if (turn < 0) { s_strike = s_strike % Strikes + 1; turn = s_strike - 1; } line = Voice + "strike_" + (turn + 1) + ".wav"; }
            else if (Is(id, "VEGITO_DEFEND") || Is(id, "VEGITO_SAVAGE_COUNTER")) { line = Voice + "defend.wav"; }
            else if (Is(id, "VEGITO_CHARGE_KI")) { line = Voice + "charge_ki.wav"; }
            else if (Is(id, "VEGITO_PRESSURE_SIGN")) { line = Voice + "pressure_sign.wav"; }
            else if (Is(id, "VEGITO_BANSHEE_BLAST")) { line = Voice + "banshee_blast.wav"; }
            else if (Is(id, "VEGITO_BIG_BANG_FLASH")) { line = Voice + "big_bang_flash.wav"; }
            else if (Is(id, "VEGITO_SPIRIT_SWORD")) { line = Voice + "spirit_sword.wav"; }
            else if (Is(id, "VEGITO_SAIYAN_SHIELD")) { line = Voice + "saiyan_shield.wav"; }
            else if (Is(id, "VEGITO_INSTANT_TRANSMISSION")) { line = Voice + "instant_transmission.wav"; }
            else if (Is(id, "VEGITO_FINAL_KAMEHAMEHA") || Is(id, "VEGITO_GOD_FINAL_KAMEHAMEHA")) { line = Voice + "final_kamehameha.wav"; }
            else if (Is(id, "VEGITO_GALAXY_SPIRIT_SWORD")) { line = Voice + "galaxy_spirit_sword.wav"; }
            else if (Is(id, "VEGITO_SUPER_BAJIT_SWORD")) { line = Voice + "super_bajit_sword.wav"; }
            else if (Is(id, "SUPER_SAIYAN_VEGITO")) { line = Voice + "transform_ssj.wav"; }
            else if (Is(id, "SUPER_SAIYAN4_VEGITO")) { line = Voice + "transform_ssj4.wav"; }
            else if (Is(id, "VEGITO_BLUE")) { line = Voice + "transform_blue.wav"; }
            if (line == null) { return; }
            bool common = Is(id, "VEGITO_STRIKE") || Is(id, "VEGITO_DEFEND") || Is(id, "VEGITO_CHARGE_KI");
            if (common && VegetaQuieterPrince.Quiet(me)) { return; }
            string form = VegetaFormSounds.Of(me, id);
            if (form == null) { Say(line, false, me); }
            else if (!VegetaTransformScene.GoesOn(me, id)) { VegetaFormSounds.Later(me, VegetaFormSounds.LineAt(me, form), delegate { Say(line, false, me); }); }
        }

        // a hit that got through: one of his hurt lines, or (the first time in a fight at half HP or below) his low-HP line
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
                    Say(Voice + "low_hp.wav", true, me);
                    return;
                }
            }
            Say(Voice + "hurt_" + (1 + VegetaSameShout.Roll(me, "vegito_hurt", 3, true)) + ".wav", true);
        }

        public static void Defusion(Creature me) { Say(Voice + "defusion.wav", false, me); }

        public static void Death() { Say(Voice + "death.wav", true); }

        // the fight ended while fused: the next won-fight line is Vegito's (VegetaVoiceLines.Won checks it)
        public static void WinPending()
        {
            VegetaVoiceLines.VegitoWinUntilMs = Time.GetTicksMsec() + 8000;
        }
    }
}
