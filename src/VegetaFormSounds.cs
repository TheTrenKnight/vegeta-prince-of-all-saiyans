using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using VegetaMod.VegetaCode.Powers;

namespace VegetaMod.VegetaCode.Presentation
{
    // A line that has not begun when he plays his next card is left out; so the next card's own line stays clear.
    internal static class VegetaFormSounds
    {
        private const string Voice = "res://Vegeta/Audio/voice/vegeta_";

        private sealed class Last { public ulong Frame; }
        private static readonly ConditionalWeakTable<Creature, Last> s_card = new ConditionalWeakTable<Creature, Last>();

        // the form this card leads to for him, as he is now; null: not a transformation with a sound here (the Great Ape's is in VegetaGreatApeTransform)
        internal static string Of(Creature me, string id)
        {
            if (me == null || id == null) { return null; }
            string name = VegetaTransformScene.NameFor(me, id);
            if (name == null && string.Equals(id, "VEGETAMOD-VEGETA_THE_LEGENDARY_SUPER_SAIYAN", StringComparison.OrdinalIgnoreCase)) { return "super_saiyan_3"; }   // he is there already
            if (name == null && string.Equals(id, "VEGETAMOD-VEGETA_SUPER_SAIYAN_GOD_TRANSFORM", StringComparison.OrdinalIgnoreCase)) { return "super_saiyan_blue_evolved"; }
            return name == VegetaTransformScene.Ape ? null : name;
        }

        // his line of this form when it is not the card's own old one; null: the old one
        internal static string LineOf(Creature me, string form)
        {
            if (form == "super_saiyan_1" || form == "super_saiyan_2" || form == "super_saiyan_3") { return Voice + "transform_" + form + "_" + Flip(me, form) + ".wav"; }
            if (form == "super_saiyan_blue") { return Voice + "transform_blue.wav"; }                   // "This is Super Saiyan Blue! Remember it well!"
            if (form == "super_saiyan_blue_evolved") { return Voice + "transform_blue_evolved.wav"; }
            return null;
        }

        private static int Flip(Creature me, string form)
        {
            return 1 + VegetaMod.VegetaCode.Characters.VegetaSameShout.Roll(me, form, 2);
        }

        // seconds from the card to the line
        internal static float LineAt(Creature me, string form)
        {
            float at = 0f;
            switch (form == null ? "" : form)
            {
                case "super_saiyan_1": at = 0.92f; break;
                case "super_saiyan_2": at = 0.85f; break;
                case "super_saiyan_3": at = 1.27f; break;
                case "super_vegeta": at = 1.90f; break;
                case "super_saiyan_4": at = 5.18f; break;
                case "majin": at = 1.20f; break;
                case "super_saiyan_god": at = 0.42f; break;
                case "super_saiyan_blue": at = 1.70f; break;
                case "super_saiyan_blue_evolved": at = 2.50f; break;
                case "ultra_ego": at = 0.50f; break;
                case "gogeta_super_saiyan": at = 4.05f; break;
                case "gogeta_blue": at = 2.70f; break;
                case "gogeta_super_saiyan_4": at = 1.18f; break;
                case "vegito_super_saiyan": at = 3.05f; break;
                case "vegito_blue": at = 2.74f; break;
                case "vegito_super_saiyan_4": at = 2.00f; break;
            }
            return Mathf.Max(0f, (at - Skipped(me, form)) / VegetaTransformScene.RateOf(form));
        }

        // Super Saiyan 4 out of the Great Ape: the scene begins with the ape, its sound too
        private static float Skipped(Creature me, string form)
        {
            return form == "super_saiyan_4" && me != null && me.HasPower<VegetaGreatApePower>() ? VegetaTransformScene.FromApe : 0f;
        }

        // his card is played: starts the form's sound if it is one. true: done, no other sound for this card
        internal static bool CardPlayed(Creature me, string id)
        {
            string form = Of(me, id);
            if (form != null && VegetaTransformScene.GoesOn(me, id)) { return true; }   // the same card again while its scene runs: that one goes on, and so do its sounds
            Last l = s_card.GetOrCreateValue(me);
            l.Frame = Engine.GetProcessFrames();
            if (form == null) { return false; }
            string name = "vegeta_scene_" + form;
            VegetaKiSfx.Play(me, name);
            float skip = Skipped(me, form) / VegetaTransformScene.RateOf(form);
            if (skip > 0f)
            {
                NCombatRoom room = NCombatRoom.Instance;
                NCreature node = room == null ? null : room.GetCreatureNode(me);
                AudioStreamPlayer p = node == null || node.Visuals == null ? null : node.Visuals.GetNodeOrNull<AudioStreamPlayer>(new NodePath("KiSfx"));
                if (p != null && p.Playing) { p.Seek(skip); }
            }
            return true;
        }

        // says the line of the card being played now when its moment comes; not if the fight is won, he has played another card, is
        // dead, or is not the same person any more
        internal static void Later(Creature me, float seconds, Action say)
        {
            if (seconds <= 0.02f) { say(); return; }
            SceneTree tree = Engine.GetMainLoop() as SceneTree;
            if (tree == null || me == null) { return; }
            ulong now = Engine.GetProcessFrames();
            bool fused = VegetaGogetaPower.IsFused(me);
            tree.CreateTimer(seconds, true, false, false).Timeout += delegate
            {
                try
                {
                    Last l;
                    if (me.IsDead || MegaCrit.Sts2.Core.Combat.CombatManager.Instance.IsOverOrEnding || VegetaGogetaPower.IsFused(me) != fused || (s_card.TryGetValue(me, out l) && l.Frame > now)) { return; }
                    say();
                }
                catch (Exception ex) { GD.PrintErr("[Vegeta] line of the transformation skipped: " + ex.Message); }
            };
        }
    }
}
