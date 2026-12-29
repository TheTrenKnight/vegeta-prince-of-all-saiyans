using System;
using System.Collections.Generic;
using Godot;

namespace VegetaMod.VegetaCode.Presentation
{
    public static class VegetaPowerBallOrb
    {
        private const string Dir = "res://Vegeta/Images/Charui/vegeta_combat_model";
        private const string End = "_power_ball_pose.png", Left = "_support_pose.png";
        private const float Start = 0.05f, Grow = 0.15f, Longest = 1.5f;

        // the middle of the ball and its radius, in picture pixels (2048 px canvas), in the picture that faces right
        private static readonly Dictionary<string, Vector3> Balls = new Dictionary<string, Vector3>(StringComparer.Ordinal)
        {
            { Dir + End, new Vector3(1217f, 478f, 124f) },
            { Dir + "_majin" + End, new Vector3(1113f, 1159f, 104f) },
            { Dir + "_super_saiyan_1" + End, new Vector3(1113f, 1159f, 104f) },
            { Dir + "_super_saiyan_2" + End, new Vector3(1113f, 1159f, 104f) },
            { Dir + "_ultra_ego" + End, new Vector3(1113f, 1159f, 104f) },
            { Dir + "_super_vegeta" + End, new Vector3(1265f, 505f, 108f) },
            { Dir + "_super_saiyan_3" + End, new Vector3(1096f, 1005f, 124f) },
            { Dir + "_super_saiyan_4" + End, new Vector3(1257f, 1060f, 132f) },
            { Dir + "_super_saiyan_god" + End, new Vector3(1310f, 468f, 112f) },
            { Dir + "_super_saiyan_blue" + End, new Vector3(1355f, 500f, 112f) },
            { Dir + "_super_saiyan_blue_evolved" + End, new Vector3(1350f, 465f, 112f) },
            { Dir + "_ultra_ego_destroyer" + End, new Vector3(960f, 890f, 124f) }
        };

        private const float Bigger = 1.2f;

        private sealed class Held { public Sprite2D Ball; public ShaderMaterial Paint; }
        private static readonly Dictionary<ulong, Held> s_held = new Dictionary<ulong, Held>();

        // the game resets the fight (VegetaFightReset): the old fight's balls are let go
        public static void ForgetFights() { s_held.Clear(); }

        private static bool Find(string pose, out Vector3 spot)
        {
            spot = Vector3.Zero;
            if (string.IsNullOrEmpty(pose)) { return false; }
            if (!pose.EndsWith(Left, StringComparison.Ordinal)) { return Balls.TryGetValue(pose, out spot); }
            if (!Balls.TryGetValue(pose.Substring(0, pose.Length - Left.Length) + End, out spot)) { return false; }
            spot.X = 2048f - spot.X;
            return true;
        }

        // the game makes this picture's ball (so a card's own glow in his hands is not needed)
        public static bool Has(string pose)
        {
            Vector3 spot;
            return Find(pose, out spot);
        }

        public static void Show(Sprite2D model, string pose)
        {
            try
            {
                Vector3 spot;
                if (!Find(pose, out spot) || model == null || !GodotObject.IsInstanceValid(model) || !model.IsInsideTree()) { return; }
                Node parent = model.GetParent();
                if (parent == null) { return; }
                ulong id = model.GetInstanceId();
                Drop(id);
                ShaderMaterial m = White();
                Sprite2D ball = VegetaChargeOrb.Make("VegetaPowerBallOrb", m);
                parent.AddChild(ball);
                s_held[id] = new Held { Ball = ball, Paint = m };
                Tween tw = ball.CreateTween();
                tw.TweenMethod(Callable.From<float>(delegate (float t)
                {
                    if (!GodotObject.IsInstanceValid(ball) || ball.IsQueuedForDeletion()) { return; }
                    // once his hands open, he is hit or changes form, the ball is gone with the picture
                    if (!GodotObject.IsInstanceValid(model) || !model.IsInsideTree() || !string.Equals(VegetaFrames.ShownPath(model), pose, StringComparison.Ordinal)) { ball.Visible = false; ball.QueueFree(); return; }
                    ball.Visible = t >= Start;
                    if (t < Start) { return; }
                    float side = model.FlipH ? -1f : 1f;
                    VegetaChargeOrb.Place(ball, m, model.ToGlobal(new Vector2((spot.X - 1024f) * side, spot.Y - 1024f)), spot.Z * Bigger * Mathf.Abs(model.GlobalScale.Y), t, Size(t), Mathf.Clamp((t - Start) / 0.04f, 0f, 1f));
                }), 0f, Longest, Longest);
                tw.TweenCallback(Callable.From(new Action(ball.QueueFree)));
            }
            catch (Exception ex)
            {
                GD.PrintErr("[Vegeta][Vfx] power ball skipped: " + ex.Message);
            }
        }

        // the ball in his hands takes the card's colour
        public static void Tint(Sprite2D model, Color c)
        {
            Held h;
            if (model == null || !GodotObject.IsInstanceValid(model) || !s_held.TryGetValue(model.GetInstanceId(), out h) || !GodotObject.IsInstanceValid(h.Ball)) { return; }
            Dye(h.Paint, c);
        }

        // the thrown ball: rides on <with> (the card's own flying glow) from <from> to <to> seconds after now; <shrink>: its size at the end, as a share
        public static void Fly(Sprite2D model, string pose, Node2D with, float from, float to, float shrink, Color? color)
        {
            try
            {
                Vector3 spot;
                if (!Find(pose, out spot) || model == null || !GodotObject.IsInstanceValid(model) || with == null || !with.IsInsideTree()) { return; }
                ShaderMaterial m = White();
                if (color.HasValue) { Dye(m, color.Value); }
                Sprite2D ball = VegetaChargeOrb.Make("VegetaPowerBallThrown", m);
                ball.ZIndex = 31; ball.ZAsRelative = false;
                with.GetParent().AddChild(ball);
                float unit = spot.Z * Bigger * Mathf.Abs(model.GlobalScale.Y);
                Tween tw = ball.CreateTween();
                tw.TweenMethod(Callable.From<float>(delegate (float t)
                {
                    if (!GodotObject.IsInstanceValid(ball)) { return; }
                    bool on = GodotObject.IsInstanceValid(with) && t >= from;
                    ball.Visible = on;
                    if (!on) { return; }
                    float k = (t - from) / Mathf.Max(to - from, 0.01f);
                    VegetaChargeOrb.Place(ball, m, with.GlobalPosition, unit, t, Mathf.Lerp(1f, shrink, k), Mathf.Clamp((1f - k) / 0.12f, 0f, 1f));
                }), 0f, to, to);
                tw.TweenCallback(Callable.From(new Action(ball.QueueFree)));
            }
            catch (Exception ex)
            {
                GD.PrintErr("[Vegeta][Vfx] thrown power ball skipped: " + ex.Message);
            }
        }

        // swells fast (Power Ball leaves his hands after 0.2 s), then trembles
        private static float Size(float t)
        {
            float k = Mathf.Clamp((t - Start) / Grow, 0f, 1f);
            return (0.35f + 0.65f * (1f - (1f - k) * (1f - k))) * (1f + 0.03f * Mathf.Sin(t * 46f) * k);
        }

        // all white
        private static ShaderMaterial White() { return VegetaChargeOrb.Paint(VegetaKiBall.White, 1f); }

        private static void Dye(ShaderMaterial m, Color c)
        {
            Color pale = c.Lerp(Colors.White, 0.7f);
            m.SetShaderParameter("glow", new Vector3(c.R, c.G, c.B)); m.SetShaderParameter("pale", new Vector3(pale.R, pale.G, pale.B));
        }

        private static void Drop(ulong id)
        {
            Held h;
            if (s_held.TryGetValue(id, out h) && GodotObject.IsInstanceValid(h.Ball)) { h.Ball.Visible = false; h.Ball.QueueFree(); }
            s_held.Remove(id);
        }
    }
}
