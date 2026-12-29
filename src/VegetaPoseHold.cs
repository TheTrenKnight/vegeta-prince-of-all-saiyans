using System;
using System.Collections.Generic;
using System.Reflection;
using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using VegetaMod.VegetaCode.Presentation;

namespace VegetaMod.VegetaCode.Characters
{
    // Poses no longer get stuck.
    // A pose (hurt, Final Flash raise / throw, Power Ball, the Great Ape tail cut) swaps his picture and a timer puts him back.
    // Two ways it could stay up for good:
    // 1. "Is this the latest pose?" was a counter: +1 per pose, -1 when its timer fires, back to standing only at 0 (or after 3 s
    // without a new pose). VegetaFxMotion.SwapPose added 1 BEFORE its checks, so a swap that bailed out (no creature, picture not
    // loaded, an error, off the scene tree) never took it back: from then on every hurt pose's timer saw "another pose is running"
    // and skipped the restore.
    // 2. A restore that came during a hold (Full Power Final Explosion keeps his pose ~0.45 s) was dropped, not retried.
    // Now each pose records when it ends; a timer puts him back once the last running pose has ended (time-based, so a missed timer
    // can never block later ones), and a restore that meets a hold runs again when the hold is over.
    public static class VegetaPoseHold
    {
        private const ulong Slack = 40;   // ms: a timer that fires a hair early still counts as "ended"
        private static readonly Dictionary<ulong, ulong> s_endMs = new Dictionary<ulong, ulong>();

        // the game resets the fight: the old fight's sprites are let go
        public static void ForgetSprites() { s_endMs.Clear(); }

        private static bool Valid(Sprite2D s)
        {
            return s != null && GodotObject.IsInstanceValid(s);
        }

        private static void Extend(Sprite2D s, float seconds)
        {
            ulong id = s.GetInstanceId();
            ulong end = Time.GetTicksMsec() + (ulong)(Math.Max(0f, seconds) * 1000f);
            ulong cur;
            if (!s_endMs.TryGetValue(id, out cur) || cur < end) { s_endMs[id] = end; }
        }

        public static bool PoseRunning(Sprite2D s)
        {
            if (!Valid(s)) { return false; }
            ulong end;
            return s_endMs.TryGetValue(s.GetInstanceId(), out end) && Time.GetTicksMsec() < end;
        }

        public static void Release(Sprite2D s)
        {
            if (!Valid(s)) { return; }
            s_endMs.Remove(s.GetInstanceId());
            RestoreIfLatest(s, true);
        }

        // VegetaFxMotion.SwapPose: show the pose, back to standing after `seconds` (if no later pose is still running)
        public static void SwapPose(Creature creature, Sprite2D s, string posePath, float seconds)
        {
            try
            {
                if (creature == null || !Valid(s) || string.IsNullOrEmpty(posePath)) { return; }
                Texture2D tex = ResourceLoader.Load<Texture2D>(posePath, null, ResourceLoader.CacheMode.Reuse);
                if (tex == null) { return; }
                ulong id = s.GetInstanceId();
                if (!VegetaCombatPresentation.GalickGunPoseOriginalTextures.ContainsKey(id))
                {
                    VegetaCombatPresentation.GalickGunPoseOriginalTextures[id] = s.Texture;
                }
                SceneTree tree = s.IsInsideTree() ? s.GetTree() : null;
                if (tree == null)
                {
                    VegetaFxMotion.Crossfade(s, tex, 0.1f);
                    VegetaFxMotion.Restore(s, false);
                    return;
                }
                Extend(s, seconds);
                VegetaFxMotion.Crossfade(s, tex, 0.1f);
                VegetaPowerBallOrb.Show(s, posePath);
                VegetaPunchLines.Show(s, posePath);
                Sprite2D model = s;
                tree.CreateTimer(seconds, true, false, false).Timeout += delegate { RestoreIfLatest(model, true); };
            }
            catch (Exception ex)
            {
                GD.PrintErr("[Vegeta] pose swap skipped: " + ex.Message);
            }
        }

        public static bool Cut(Sprite2D s, string posePath, float seconds)
        {
            try
            {
                SceneTree tree = Valid(s) && s.IsInsideTree() ? s.GetTree() : null;
                Texture2D tex = tree == null ? null : ResourceLoader.Load<Texture2D>(posePath, null, ResourceLoader.CacheMode.Reuse);
                if (tex == null) { return false; }
                Extend(s, seconds);
                VegetaFrames.Cut(s, tex);
                tree.CreateTimer(seconds, true, false, false).Timeout += delegate { RestoreIfLatest(s, true); };
                return true;
            }
            catch (Exception ex)
            {
                GD.PrintErr("[Vegeta] pose cut skipped: " + ex.Message);
                return false;
            }
        }

        // VegetaPoseEventAndVfxFixes.Bump: a pose run by its own code (the Great Ape tail cut) lasts `durationSeconds`
        public static void Bump(Sprite2D staticModel, string posePath, float durationSeconds)
        {
            try
            {
                if (Valid(staticModel)) { Extend(staticModel, durationSeconds); }
            }
            catch (Exception __caught1) { VegetaMod.VegetaCode.Characters.VegetaLog.Caught(__caught1, "VegetaPoseHold");
            }
        }

        // VegetaPoseEventAndVfxFixes.RestoreIfLatest: back to standing unless another pose is still running
        public static void RestoreIfLatest(Sprite2D staticModel, bool crossfade)
        {
            // Retry early timers instead of losing the only restoration callback.
            VegetaPoseRecovery.RestoreIfLatest(staticModel, crossfade, s_endMs, RestoreGuarded);
        }

        // VegetaFullPowerHitHold.RestoreGuarded: a restore that meets a hold runs again when the hold ends
        public static void RestoreGuarded(Sprite2D staticModel, bool crossfade)
        {
            if (Valid(staticModel))
            {
                try
                {
                    Dictionary<ulong, ulong> holds = VegetaMod.VegetaCode.Presentation.VegetaFullPowerHitHold.s_holdUntilMs;
                    ulong id = staticModel.GetInstanceId();
                    ulong until;
                    if (holds != null && holds.TryGetValue(id, out until))
                    {
                        ulong now = Time.GetTicksMsec();
                        if (now + Slack < until)
                        {
                            SceneTree tree = staticModel.IsInsideTree() ? staticModel.GetTree() : null;
                            if (tree != null)
                            {
                                Sprite2D model = staticModel;
                                bool fade = crossfade;
                                tree.CreateTimer((until - now) / 1000.0 + 0.02, true, false, false).Timeout += delegate { RestoreIfLatest(model, fade); };
                                return;
                            }
                        }
                        holds.Remove(id);
                    }
                }
                catch (Exception __caught2) { VegetaMod.VegetaCode.Characters.VegetaLog.Caught(__caught2, "VegetaPoseHold");
                }
            }
            VegetaCombatPresentation.TryRestoreFromGalickGunPose(staticModel, crossfade);
        }
    }
}
