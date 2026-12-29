using System;
using Godot;
using VegetaMod.VegetaCode.Characters;
using MegaCrit.Sts2.Core.Entities.Creatures;

namespace VegetaMod.VegetaCode.Presentation
{
    public static class VegetaBallThrow
    {
        private const string Ball = "_power_ball_pose.png";
        private const string Left = "_support_pose.png";

        // the picture for the moment the ball leaves, or null (the Great Ape's charge pose has no ball in it)
        public static string ThrowPose(Sprite2D model, string pose)
        {
            if (string.IsNullOrEmpty(pose)) { return null; }
            string next = null;
            if (pose.EndsWith(Ball, StringComparison.Ordinal)) { next = VegetaGreatApeBeamPoses.ThrowPoseFor(model); }
            else if (pose.EndsWith(Left, StringComparison.Ordinal)) { next = pose.Substring(0, pose.Length - Left.Length) + "_support_throw_pose.png"; }
            return next != null && ResourceLoader.Exists(next, "") ? next : null;
        }

        public static string OpenHandsPose(string pose)
        {
            if (string.IsNullOrEmpty(pose) || !pose.EndsWith(Ball, StringComparison.Ordinal)) { return null; }
            string stem = pose.Substring(0, pose.Length - Ball.Length);
            foreach (string end in new string[] { "_hakai_pose.png", "_taunt_pose.png" })
            {
                if (ResourceLoader.Exists(stem + end, "")) { return stem + end; }
            }
            return null;
        }

        // where his palms are in that picture, on screen; without one, the ball's own spot
        public static Vector2 Palms(Sprite2D model, string pose, Vector2 ball)
        {
            if (ThrowPose(model, pose) == null) { return ball; }
            Vector2 palm = VegetaGreatApeBeamPoses.Fire(model);
            bool left = pose.EndsWith(Left, StringComparison.Ordinal) != model.FlipH;
            return model.ToGlobal(new Vector2((palm.X - 1024f) * (left ? -1f : 1f), palm.Y - 1024f));
        }

        // after `at` seconds: `next` for `hold` seconds, unless another pose has taken over since
        public static void After(Creature me, Sprite2D model, string pose, string next, float at, float hold)
        {
            if (me == null || model == null || next == null || !model.IsInsideTree()) { return; }
            model.GetTree().CreateTimer(at, true, false, false).Timeout += delegate
            {
                try
                {
                    if (me.IsDead || !GodotObject.IsInstanceValid(model) || !string.Equals(VegetaFrames.ShownPath(model), pose, StringComparison.Ordinal)) { return; }
                    VegetaCombatPresentation.TrySwapToPose(me, model, next, hold);
                }
                catch (Exception ex)
                {
                    GD.PrintErr("[Vegeta] ball throw pose skipped: " + ex.Message);
                }
            };
        }
    }
}
