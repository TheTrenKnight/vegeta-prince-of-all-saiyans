using System;
using System.Collections.Generic;
using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Nodes.Combat;
using VegetaMod.VegetaCode.Presentation;

namespace VegetaMod.VegetaCode.Characters
{
    // ShowBody -> ShowAfterPose), the redraws stop wiping the memory, a restore always goes to his current form's idle
    // (VegetaFrames).
    // This class holds the deferred show and the safety net: any pose picture left on him with nothing running goes back to idle,
    // and says so in the log ("[Vegeta] pose guard"), so a missed cause can still be found. Every pose goes through
    // VegetaFrames.Crossfade, which arms it.
    public static class VegetaPoseGuard
    {
        private const double Tick = 0.5;      // s between checks
        private const ulong QuietMs = 700;    // nothing running for this long, and still not his idle: put him back
        private static readonly HashSet<ulong> s_watched = new HashSet<ulong>();
        private static readonly HashSet<ulong> s_showAfter = new HashSet<ulong>();

        // the game resets the fight: the old fight's sprites are let go
        public static void ForgetSprites() { s_watched.Clear(); s_showAfter.Clear(); }

        // a look change came in during a pose: the pose's end shows it (position, facing, breathing, aura)
        public static void ShowAfterPose(Sprite2D s)
        {
            if (s != null && GodotObject.IsInstanceValid(s)) { s_showAfter.Add(s.GetInstanceId()); }
        }

        // VegetaFrames.Restore, after the picture is back
        public static void AfterRestore(Sprite2D s)
        {
            if (s == null || !GodotObject.IsInstanceValid(s) || !s_showAfter.Remove(s.GetInstanceId())) { return; }
            Creature c = CreatureOf(s);
            if (c != null && !c.IsDead) { VegetaSpriteChooser.Show(c); }
        }

        // busy: frames still playing or his look held through a form change (VegetaFrames.PoseBusy)
        public static void Watch(Sprite2D s, Func<Sprite2D, bool> busy)
        {
            try
            {
                if (s == null || !GodotObject.IsInstanceValid(s) || !s.IsInsideTree()) { return; }
                ulong id = s.GetInstanceId();
                if (s_watched.Add(id)) { Schedule(s, id, busy, Time.GetTicksMsec()); }
            }
            catch (Exception ex) { GD.PrintErr("[Vegeta] pose guard skipped: " + ex.Message); }
        }

        private static void Schedule(Sprite2D s, ulong id, Func<Sprite2D, bool> busy, ulong quietSince)
        {
            SceneTree tree = s.GetTree();
            if (tree == null) { s_watched.Remove(id); return; }
            tree.CreateTimer(Tick, true, false, true).Timeout += delegate { Check(s, id, busy, quietSince); };
        }

        private static void Check(Sprite2D s, ulong id, Func<Sprite2D, bool> busy, ulong quietSince)
        {
            try
            {
                if (!GodotObject.IsInstanceValid(s) || !s.IsInsideTree()) { s_watched.Remove(id); return; }
                Texture2D rest = VegetaPoseRecovery.RestTexture(s, null);   // null: not a living Vegeta
                if (rest == null) { s_watched.Remove(id); return; }
                bool running = !s.Visible || VegetaPoseHold.PoseRunning(s) || busy(s);
                if (!running && s.Texture == rest) { s_watched.Remove(id); return; }
                ulong now = Time.GetTicksMsec();
                if (running) { quietSince = now; }
                else if (now - quietSince >= QuietMs)
                {
                    s_watched.Remove(id);
                    GD.Print("[Vegeta] pose guard: back to idle from " + (s.Texture == null ? "?" : s.Texture.ResourcePath));
                    VegetaCombatPresentation.TryRestoreFromGalickGunPose(s, true);
                    return;
                }
                Schedule(s, id, busy, quietSince);
            }
            catch (Exception ex)
            {
                s_watched.Remove(id);
                GD.PrintErr("[Vegeta] pose guard skipped: " + ex.Message);
            }
        }

        private static Creature CreatureOf(Node node)
        {
            while (node != null)
            {
                NCreature nc = node as NCreature;
                if (nc != null) { return nc.Entity; }
                node = node.GetParent();
            }
            return null;
        }
    }
}
