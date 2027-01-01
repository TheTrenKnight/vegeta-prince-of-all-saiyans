using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using VegetaMod.VegetaCode.Characters;
using VegetaMod.VegetaCode.Powers;

namespace VegetaMod.VegetaCode.Presentation
{
    // The effect sounds themselves are in VegetaKiSfx (levels) and VegetaKiSfxHook (which card has which).
    public static class VegetaSoundPicks
    {
        private const string Card = "VEGETAMOD-VEGETA_";
        private const string Voice = "res://Vegeta/Audio/voice/";
        private const string Yell = "res://Vegeta/Audio/sfx/combat/charge/sfx_transform_ssj_a.wav";
        private const float Db = -4f;   // his voice level; each file already carries its own level from the page

        private sealed class Said { public object Fight; public readonly HashSet<string> Cards = new HashSet<string>(StringComparer.Ordinal); }
        private sealed class Turn { public int Round = -1; }
        private static readonly ConditionalWeakTable<Creature, Said> s_said = new ConditionalWeakTable<Creature, Said>();   // weak keys: a past fight is not kept in memory
        private static readonly ConditionalWeakTable<object, Turn> s_screams = new ConditionalWeakTable<object, Turn>();

        private static string LineFor(string id)
        {
            if (id == null || !id.StartsWith(Card, StringComparison.Ordinal)) { return null; }
            string c = id.Substring(Card.Length);
            if (c == "ITS_OVER_NINE_THOUSAND") { return "over_9000"; }
            if (c == "EXPERIENCE_FEAR") { return "experience_fear"; }                         // "Why you, you worthless piece of junk!"
            if (c == "I_AM_THE_HYPE") { return "the_hype"; }
            if (c == "MY_BULMA") { return "my_bulma"; }
            if (c == "SUPER_ELITE") { return "super_elite"; }
            if (c == "ROAR") { return "roar"; }
            if (c == "SAIYAN_SPEECH") { return "saiyan_speech"; }                             // "We Saiyans grow stronger every time we fight!"
            if (c == "SAIYAN_WRATH") { return "saiyan_wrath"; }                               // "You dare underestimate me?!"
            if (c == "PRINCES_RAMPAGE") { return "princes_rampage"; }
            if (c == "PURE_RAGE") { return "pure_rage"; }
            if (c == "POWER_THROUGH_RAGE") { return "power_through_rage"; }
            if (c == "HUMBLING_EXPERIENCE") { return "humbling_experience"; }                 // "How can this be?!"
            if (c == "HIGH_CLASS_WARRIOR") { return "high_class_warrior"; }                   // "You are nothing compared to me."
            if (c == "TRESPASS_INTO_THE_DOMAIN_OF_THE_GODS") { return "trespass"; }
            if (c == "ME_VEGETA") { return "me_vegeta"; }                                     // "Do not underestimate the power of the Great Vegeta!"
            if (c == "BEST_BUDDIES") { return "best_buddies"; }
            if (c == "SUPER_VEGETA") { return "super_vegeta"; }
            if (c == "SADISTIC") { return "sadistic"; }                                       // a wild laugh
            if (c == "ZENKAI_BOOST") { return "zenkai_boost"; }
            if (c == "ALIEN_WORLD") { return "alien_world"; }                                 // "Screw this planet!"
            if (c == "COMRADE_IN_BATTLE") { return "comrade_in_battle"; }
            if (c == "INSIGHT_ULTRA_EGO") { return "insight_ultra_ego"; }
            if (c == "NATURAL_CONFIDENCE") { return "natural_confidence"; }
            if (c == "GOD_KI") { return "god_ki"; }                                           // "Well, it's about time."
            if (c == "EGO_CHARGE") { return "ego_charge"; }
            if (c == "EGO_BOOST") { return "ego_boost"; }
            if (c == "POTENTIAL") { return "potential"; }
            if (c == "UNLOCKED_POTENTIAL") { return "unlocked_potential"; }                   // "The power's unreal!"
            if (c == "GRAVITY_TRAINING") { return "gravity_training"; }
            return null;
        }

        private static Said Of(Creature me)
        {
            Said s = s_said.GetOrCreateValue(me);
            object fight = me.CombatState;
            if (!ReferenceEquals(s.Fight, fight)) { s.Fight = fight; s.Cards.Clear(); }
            return s;
        }

        private static bool EveryTime(string id)
        {
            return LineFor(id) != null && id != Card + "ITS_OVER_NINE_THOUSAND" && VegetaKiSfxHook.SoundFor(id) == null;
        }

        public static bool LineDue(Creature me, string id)
        {
            string line = LineFor(id);
            return line != null && me != null && !me.IsDead && !VegetaGogetaPower.IsFused(me) && (EveryTime(id) || !Of(me).Cards.Contains(line));
        }

        // the short clip that most skill and power cards share gives way: a sound of the card's own plays, or one with its effect
        public static bool OwnSound(string id)
        {
            return id == Card + "SCOUTER_READING" || id == Card + "ITS_OVER_NINE_THOUSAND"
                || VegetaKiSfxHook.SoundFor(id) != null || LineFor(id) != null || Form(id) || id == Card + "GREAT_APE_FORM" || id == Card + "METAMORAN_FUSION" || id == Card + "POTARA_EARRINGS";
        }

        // Vegeta's own transformation cards (their sounds: VegetaFormSounds)
        private static bool Form(string id)
        {
            return id == Card + "THE_LEGENDARY_SUPER_SAIYAN" || id == Card + "SUPER_VEGETA" || id == Card + "SUPER_SAIYAN_GOD_TRANSFORM" || id == Card + "ARTIFICIAL_MUTATION"
                || id == Card + "ULTRA_EGO" || id == Card + "ULTRA_EGO_DESTROYER" || id == Card + "MAJIN";
        }

        public static void SayLine(Creature me, string id)
        {
            if (!LineDue(me, id) || id == Card + "ITS_OVER_NINE_THOUSAND") { return; }   // that one waits for the number (SayOver)
            string line = LineFor(id);
            string form = VegetaFormSounds.Of(me, id);   // Super Vegeta's line waits for his flash
            if (form != null && VegetaTransformScene.GoesOn(me, id)) { return; }   // the same card again while its scene runs: so does its line
            Of(me).Cards.Add(line);
            if (form == null) { Say(me, "QuoteSfx", "vegeta_quote_" + line); return; }
            string file = VegetaMod.VegetaCode.Characters.VegetaSameShout.Roll(me, "super_vegeta", 2) == 0 ? Voice + "vegeta_quote_" + line + ".wav" : Yell;
            VegetaFormSounds.Later(me, VegetaFormSounds.LineAt(me, form), delegate { SayFile(me, "QuoteSfx", file); });
        }

        internal static void SayOver(Creature me)
        {
            string id = Card + "ITS_OVER_NINE_THOUSAND";
            if (!LineDue(me, id)) { return; }
            Of(me).Cards.Add(LineFor(id));
            Say(me, "QuoteSfx", "vegeta_quote_" + LineFor(id));
        }

        // the first Junior to attack in a turn screams
        public static void JuniorScream(Creature jr)
        {
            try
            {
                if (jr == null || jr.CombatState == null) { return; }
                Turn t = s_screams.GetOrCreateValue(jr.CombatState);
                int round = jr.CombatState.RoundNumber;
                if (t.Round == round) { return; }
                t.Round = round;
                Say(jr, "JuniorVoice", "cell_junior_scream");
            }
            catch (Exception ex) { VegetaLog.Caught(ex, "VegetaSoundPicks.JuniorScream"); }
        }

        private static void Say(Creature who, string player, string file)
        {
            SayFile(who, player, Voice + file + ".wav");
        }

        private static void SayFile(Creature who, string player, string path)
        {
            NCombatRoom room = NCombatRoom.Instance;
            NCreature node = room == null ? null : room.GetCreatureNode(who);
            if (node == null || node.Visuals == null || !GodotObject.IsInstanceValid(node.Visuals)) { return; }
            VegetaFxKit.Play(node.Visuals, player, path, Db, false);
        }

        // Gogeta's and Vegito's cards (whoever is fused): called with their voice lines. Moves with an animation of their own start their
        // sound there.
        public static void FusedCard(Creature me, string id)
        {
            string name = null;
            if (VegetaFormSounds.CardPlayed(me, id)) { return; }
            if (id == Card + "GOGETA_STRIKE" || id == Card + "VEGITO_STRIKE") { name = "fusion_strike"; }
            else if (id == Card + "GOGETA_CHARGE_KI" || id == Card + "VEGITO_CHARGE_KI") { name = "fusion_charge_ki"; }
            if (name != null) { VegetaKiSfx.Play(me, name); }
        }
    }
}
