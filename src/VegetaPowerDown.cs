using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using VegetaMod.VegetaCode.Characters;
using VegetaMod.VegetaCode.Powers;
using VegetaMod.VegetaCode.Cards;

namespace VegetaMod.VegetaCode.Presentation
{
    // Vegeta's power-down.
    // VegetaFrames.RefreshLook (every look change goes through it) asks Intercept before showing his look: when the look steps DOWN
    // and none of his cards was played in the last 3.5 s (card changes - End Transformation, transformation cards - keep their own
    // charge pose), this plays instead and shows the new look at its end. Not for the Great Ape (his tail cut), fused Gogeta /
    // Vegito, a dead Vegeta, or outside combat. The card-play time comes from run from VegetaCardPoses, right after
    // VegetaFxDirector.CardPlayed.
    public static class VegetaPowerDown
    {
        private const string Dir = "res://Vegeta/Images/Charui/";
        private const string Model = "vegeta_combat_model";
        private const ulong CardWindowMs = 3500;
        private const float Tight = 0.08f, Swap = 0.46f, End = 0.83f;
        private sealed class Seen { public object Fight; public string Last; public bool HasCard; public ulong CardAt; public bool Playing; public ulong Stamp; }
        private static readonly ConditionalWeakTable<Creature, Seen> States = new ConditionalWeakTable<Creature, Seen>();

        private static Seen Of(Creature c)
        {
            Seen s = States.GetOrCreateValue(c);
            object fight = c.CombatState;
            if (!ReferenceEquals(s.Fight, fight)) { s.Fight = fight; s.Last = null; s.HasCard = false; s.Playing = false; }
            return s;
        }

        public static void AfterCardPlayed(Player player, CardPlay cardPlay)
        {
            try { if (player != null && player.Creature != null) { Seen s = Of(player.Creature); s.CardAt = Time.GetTicksMsec(); s.HasCard = true; } } catch (Exception __caught1) { VegetaMod.VegetaCode.Characters.VegetaLog.Caught(__caught1, "VegetaPowerDown"); }
        }

        // true: the power-down is playing (or just started) and will show his look itself - the caller must not show it now
        public static bool Intercept(Creature c)
        {
            try
            {
                if (c == null) { return false; }
                Seen s = Of(c);
                if (s.Playing) { return true; }
                string now = null;
                try { now = c.IsDead ? null : VegetaSpriteChooser.IdleSprite(c); } catch (Exception __caught2) { VegetaMod.VegetaCode.Characters.VegetaLog.Caught(__caught2, "VegetaPowerDown"); }
                string before = s.Last;
                s.Last = now;
                if (now == null || before == null || now == before) { return false; }
                if (!CombatManager.Instance.IsInProgress || !VegetaFxKit.IsVegeta(c) || VegetaGogetaPower.IsFused(c)) { return false; }
                if (VegetaFusionDance.Playing(c) || VegetaVegitoFusion.Playing(c)) { return false; }
                if (s.HasCard && Time.GetTicksMsec() - s.CardAt < CardWindowMs) { return false; }
                string from = Stem(before), to = Stem(now);
                if (from == null || to == null || from == "" || Rank(to) >= Rank(from)) { return false; }
                return Play(c, from, to);
            }
            catch (Exception ex)
            {
                GD.PrintErr("[Vegeta] power-down skipped: " + ex.Message);
                return false;
            }
        }

        // "" = base; the form's part of the standing picture's name, or null for anything else (Great Ape, Gogeta, poses...)
        private static string Stem(string idle)
        {
            if (idle == null || !idle.StartsWith(Dir + Model, StringComparison.Ordinal) || !idle.EndsWith(".png", StringComparison.Ordinal)) { return null; }
            string s = idle.Substring((Dir + Model).Length, idle.Length - (Dir + Model).Length - 4);
            return FramePrefix(s) == null ? null : s;
        }

        private static string FramePrefix(string stem)
        {
            if (stem == "") { return ""; }
            if (stem == "_majin") { return "majin"; }
            if (stem == "_super_saiyan_1") { return "ssj1"; }
            if (stem == "_super_vegeta") { return "sv"; }
            if (stem == "_super_saiyan_2") { return "ssj2"; }
            if (stem == "_super_saiyan_3") { return "ssj3"; }
            if (stem == "_super_saiyan_4") { return "ssj4"; }
            if (stem == "_super_saiyan_god") { return "god"; }
            if (stem == "_super_saiyan_blue") { return "blue"; }
            if (stem == "_super_saiyan_blue_evolved") { return "evolved"; }
            if (stem == "_ultra_ego") { return "ue"; }
            if (stem == "_ultra_ego_destroyer") { return "ued"; }
            return null;
        }

        private static int Rank(string stem)
        {
            if (stem == "") { return 0; }
            if (stem == "_super_saiyan_2") { return 2; }
            if (stem == "_super_saiyan_3") { return 3; }
            if (stem == "_super_saiyan_4" || stem == "_super_saiyan_god") { return 4; }
            if (stem == "_super_saiyan_blue") { return 5; }
            if (stem == "_super_saiyan_blue_evolved") { return 6; }
            if (stem == "_ultra_ego") { return 7; }
            if (stem == "_ultra_ego_destroyer") { return 8; }
            return 1;   // Majin, Super Saiyan 1, Super Vegeta
        }

        private static string Frame(string stem, string which)
        {
            string p = FramePrefix(stem);
            return Dir + Model + "_frame_" + (p == "" ? "" : p + "_") + which + ".png";
        }

        private static bool Play(Creature c, string from, string to)
        {
            NCombatRoom room = NCombatRoom.Instance;
            NCreature node = room == null ? null : room.GetCreatureNode(c);
            Sprite2D model = node == null || node.Visuals == null ? null : node.Visuals.GetNodeOrNull<Sprite2D>(new NodePath("StaticModel"));
            if (model == null || !GodotObject.IsInstanceValid(model)) { return false; }
            Texture2D tight = Load(Frame(from, "charge_1_tighten")), pose = Load(Dir + Model + from + "_charge_pose.png"), ease = Load(Frame(to, "charge_3_ease"));
            if (tight == null || pose == null || ease == null) { return false; }
            SceneTree tree = Engine.GetMainLoop() as SceneTree;
            if (tree == null) { return false; }
            ulong stamp = Time.GetTicksUsec();
            Seen state = Of(c);
            state.Playing = true; state.Stamp = stamp;
            VegetaKiSfx.Play(c, "vegeta_power_down");
            VegetaPoseHold.Bump(model, null, End - 0.05f);
            Vector2 home = model.Position;
            model.Texture = tight;
            Texture2D t0 = model.Texture;
            Vector2 size = t0 == null ? new Vector2(2048, 2048) : t0.GetSize();
            VegetaKiBuffs.PowerDown(room.CombatVfxContainer, model, from);
            Tween tw = model.CreateTween();
            tw.SetParallel(true);
            // the flex and the shake
            tw.TweenCallback(Callable.From(() => { if (GodotObject.IsInstanceValid(model)) { model.Texture = pose; } })).SetDelay(Tight);
            for (int i = 0; i < 18; i++)
            {
                float at = Tight + i * (Swap - Tight) / 18f;
                float amp = (1f + 2.5f * i / 18f) * size.X * 0.0016f * (i % 2 == 0 ? 1f : -1f);
                tw.TweenProperty(model, "position", home + new Vector2(amp, 0), 0.02f).SetDelay(at);
            }
            tw.TweenProperty(model, "position", home, 0.02f).SetDelay(Swap - 0.02f);
            // the swap under the flash, the sag
            tw.TweenCallback(Callable.From(() => { if (GodotObject.IsInstanceValid(model)) { model.Texture = ease; } })).SetDelay(Swap + 0.01f);
            tw.TweenProperty(model, "position", home + new Vector2(0, size.Y * 0.002f), 0.15f).SetDelay(Swap + 0.03f);
            tw.TweenProperty(model, "position", home, 0.18f).SetDelay(Swap + 0.18f);
            // the end: his lower form shown, the glows gone
            tree.CreateTimer(End, true, false, true).Timeout += delegate { Finish(c, model, stamp, home); };
            tree.CreateTimer(End + 1.5f, true, false, true).Timeout += delegate { Finish(c, model, stamp, home); };   // safety net
            return true;
        }

        private static void Finish(Creature c, Sprite2D model, ulong stamp, Vector2 home)
        {
            try
            {
                Seen s;
                if (!States.TryGetValue(c, out s) || !s.Playing || s.Stamp != stamp) { return; }
                s.Playing = false;
                if (model != null && GodotObject.IsInstanceValid(model))
                {
                    model.Position = home;
                }
                VegetaSpriteChooser.Show(c);
            }
            catch (Exception ex) { GD.PrintErr("[Vegeta] power-down end: " + ex.Message); }
        }

        private static Texture2D Load(string path)
        {
            try { return ResourceLoader.Exists(path, "") ? ResourceLoader.Load<Texture2D>(path, null, ResourceLoader.CacheMode.Reuse) : null; } catch (Exception __caught3) { VegetaMod.VegetaCode.Characters.VegetaLog.Caught(__caught3, "VegetaPowerDown"); return null; }
        }
    }
}
