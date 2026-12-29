using System;
using Godot;
using MegaCrit.Sts2.Core.Helpers;
using VegetaMod.VegetaCode.Monsters.Cell;

namespace VegetaMod.VegetaCode.Presentation
{
    // It follows the tail scene of VegetaCellAbsorb18, from its second 1.95 on, over the whole picture for every player: light runs
    // up through him, the dark sky with lightning in which his tail is drawn in and he changes, white, his red eyes in the dark.
    // Drawing: cell_change_front in VegetaTransformScenes.
    internal static class VegetaCellChange
    {
        internal const float From = 1.95f;
        private const float Changed = 4.04f, Lit = 5.45f, End = 6.20f, Rate = 1.30f;
        private const float Px = 1f / 0.273f;   // one of the drawing's units in pixels of his picture

        // how long after the scene's start the light comes back; the fight goes on then
        internal static float Whole { get { return From + (Lit - From) / Rate; } }

        internal static bool Start(Node layer, Sprite2D s, Texture2D semi, Texture2D perfect, Action change)
        {
            try
            {
                CanvasItem over = layer as CanvasItem;
                Shader code = VegetaTransformScene.Code("cell_change_front");
                if (over == null || code == null || semi == null || perfect == null) { return false; }
                ShaderMaterial m = new ShaderMaterial(); m.Shader = code;
                m.SetShaderParameter("A", semi); m.SetShaderParameter("B", perfect); m.SetShaderParameter("own", 1f); m.SetShaderParameter("fade", 1f);
                Sprite2D quad = VegetaChargeOrb.Make("VegetaCellChange", m); quad.ZIndex = 30;
                layer.AddChildSafely(quad);
                Vector2 feet = s.ToGlobal(new Vector2(0f, 666f) + VegetaCellSemiMoves.RestOffset(s));   // where he stands: 1390 of 1448, from the middle
                float g = Mathf.Abs(s.GlobalScale.Y) * Px, side = s.FlipH != s.GlobalScale.X < 0f ? -1f : 1f;
                bool done = false;
                Action turn = delegate { if (!done) { done = true; change(); } };
                float length = (End - From) / Rate;
                Place(over, quad, m, feet, g, side, From);
                Tween tw = quad.CreateTween();
                tw.TweenMethod(Callable.From<float>(delegate (float x)
                {
                    try
                    {
                        float t = From + x * Rate;
                        if (t >= Changed) { turn(); }
                        if (GodotObject.IsInstanceValid(quad)) { Place(over, quad, m, feet, g, side, t); }
                    }
                    catch (Exception ex) { GD.PrintErr("[Vegeta][Cell] change tick: " + ex.Message); if (GodotObject.IsInstanceValid(quad)) { quad.Visible = false; } }
                }), 0f, length, length);
                tw.TweenCallback(Callable.From(new Action(delegate { turn(); if (GodotObject.IsInstanceValid(quad)) { quad.QueueFreeSafely(); } })));
                return true;
            }
            catch (Exception ex)
            {
                GD.PrintErr("[Vegeta][Cell] change skipped: " + ex.Message);
                return false;
            }
        }

        private static void Place(CanvasItem layer, Sprite2D quad, ShaderMaterial m, Vector2 feet, float g, float side, float t)
        {
            Rect2 v = (layer.GetCanvasTransform().AffineInverse() * layer.GetViewportRect()).Grow(60f);   // a little more for the screen's shaking
            float x0 = (v.Position.X - feet.X) / g * side, x1 = (v.End.X - feet.X) / g * side;
            Rect2 q = new Rect2(Mathf.Min(x0, x1), (v.Position.Y - feet.Y) / g, Mathf.Abs(x1 - x0), v.Size.Y / g);
            m.SetShaderParameter("t", t); m.SetShaderParameter("view", new Vector4(q.Position.X, q.Position.Y, q.Size.X, q.Size.Y));
            Vector2 mid = q.GetCenter();
            quad.GlobalTransform = new Transform2D(new Vector2(q.Size.X * g / 4f * side, 0f), new Vector2(0f, q.Size.Y * g / 4f), feet + new Vector2(mid.X * side, mid.Y) * g);
            quad.Visible = true;
        }
    }
}
