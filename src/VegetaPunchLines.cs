using System;
using Godot;

namespace VegetaMod.VegetaCode.Presentation
{
    // On his own sprite, so size, lunge and side come from it.
    public static class VegetaPunchLines
    {
        private const string Dir = "res://Vegeta/Images/Charui/vegeta_combat_model", Punch = Dir + "_attack_pose.png", Palm = Dir + "_big_bang_pose.png";
        private const string Lunge = Dir + "_frame_strike_3_lunge.png", Push = Dir + "_frame_bb_1_push.png", Name = "VegetaPunchLines";
        private const float Life = 0.34f, X0 = 1100f, Y0 = 1070f, W = 720f, H = 152f;   // seconds; the patch of the picture the strokes lie in

        internal const string Code = "shader_type canvas_item; render_mode unshaded, blend_premul_alpha;\nuniform float t; uniform float aa;\n"
            // one stroke at height <y> from <a> to <b>, <w> thick, starting <d> seconds late; <tilt> keeps them from being ruled lines
            + "vec4 stroke(vec4 o, vec2 p, float y, float a, float b, float w, float d, float tilt) {\n"
            + " float u = t - d; float h = 1.0 - clamp(u / 0.085, 0.0, 1.0); h = 1.0 - h * h; float q = smoothstep(0.10, 0.27, u); float x0 = a + (b - a) * q; float x1 = a + (b - a) * h; float len = max(x1 - x0, 0.001);\n"
            + " float on = step(0.0, u) * step(6.0, x1 - x0) * step(x0, p.x) * step(p.x, x1); float v = clamp((p.x - x0) / len, 0.0001, 0.9999);\n"
            + " float hw = w * 1.64 * pow(v, 0.85) * pow(1.0 - v, 0.55); float dist = abs(p.y - y - (v - 0.5) * tilt);\n"
            + " float al = on * clamp((hw - dist) / aa + 0.5, 0.0, 1.0) * clamp(hw / (0.55 * aa), 0.0, 1.0) * 0.96 * (1.0 - smoothstep(0.20, 0.30, u)); float co = smoothstep(0.05, 0.45, clamp(1.0 - dist / max(hw, 0.01), 0.0, 1.0));\n"
            + " return vec4(mix(vec3(0.588, 0.784, 1.0), vec3(1.0), co) * al, al) + o * (1.0 - al); }\n"
            + "void fragment() { vec2 p = vec2(1100.0, 1070.0) + UV * vec2(720.0, 152.0); vec4 o = vec4(0.0);\n"
            + " o = stroke(o, p, 1094.0, 1190.0, 1385.0, 5.0, 0.030, -3.0);\n"
            + " o = stroke(o, p, 1125.0, 1130.0, 1590.0, 10.0, 0.0, 3.0);\n"
            + " o = stroke(o, p, 1141.0, 1142.0, 1450.0, 5.0, 0.022, -3.0);\n"
            + " o = stroke(o, p, 1150.0, 1500.0, 1792.0, 11.0, 0.012, 3.0);\n"
            + " o = stroke(o, p, 1186.0, 1465.0, 1710.0, 6.0, 0.030, -3.0);\n"
            + " o = stroke(o, p, 1198.0, 1300.0, 1786.0, 9.0, 0.006, 3.0);\n"
            + " COLOR = o; }\n";

        private static Shader s_shader;

        // <pose>: the picture that is about to be shown (VegetaPoseHold.SwapPose)
        public static void Show(Sprite2D model, string pose)
        {
            try
            {
                bool palm = string.Equals(pose, Palm, StringComparison.Ordinal);
                if ((!palm && !string.Equals(pose, Punch, StringComparison.Ordinal)) || model == null || !GodotObject.IsInstanceValid(model) || !model.IsInsideTree()) { return; }
                Node before = model.GetNodeOrNull(Name);   // the next punch of the same card
                if (before != null) { model.RemoveChild(before); before.QueueFree(); }
                if (s_shader == null || !GodotObject.IsInstanceValid(s_shader)) { s_shader = new Shader(); s_shader.Code = Code; }
                ShaderMaterial m = new ShaderMaterial(); m.Shader = s_shader; m.SetShaderParameter("t", 0f); m.SetShaderParameter("aa", 5f);
                Sprite2D s = VegetaChargeOrb.Make(Name, m);
                s.ZIndex = 0;   // right on top of his picture, under everything else
                model.AddChild(s);
                float began = -1f;
                Tween tw = s.CreateTween();
                tw.TweenMethod(Callable.From<float>((Action<float>)delegate (float u)
                {
                    if (!GodotObject.IsInstanceValid(s) || !GodotObject.IsInstanceValid(model)) { return; }
                    string shown = model.Texture == null ? "" : ((Resource)model.Texture).ResourcePath;
                    bool lead = string.Equals(shown, palm ? Push : Lunge, StringComparison.Ordinal), hit = string.Equals(shown, pose, StringComparison.Ordinal);
                    if (began < 0f)
                    {
                        if (!lead && !hit) { return; }
                        began = u;
                    }
                    float t = u - began;
                    if (t >= Life || (!lead && !hit)) { s.Visible = false; return; }   // done, or he was hit or changed form
                    Set(s, m, model, palm && lead, t);
                }), (Variant)(0f), (Variant)(0.8f), 0.8);
                tw.TweenCallback(Callable.From((Action)delegate { if (GodotObject.IsInstanceValid(s)) { s.QueueFree(); } }));
            }
            catch (Exception ex)
            {
                GD.PrintErr("[Vegeta] punch lines skipped: " + ex.Message);
            }
        }

        private static void Set(Sprite2D s, ShaderMaterial m, Sprite2D model, bool push, float t)
        {
            float k = model.Texture.GetHeight() / 2048f, side = model.FlipH ? -1f : 1f;
            // the picture's own middle is 0, 0; the push picture is the palm picture turned and squeezed a little
            Vector2 ax = push ? new Vector2(0.8984f, -0.0471f) : new Vector2(1f, 0f), ay = push ? new Vector2(0.0506f, 0.9682f) : new Vector2(0f, 1f);
            Vector2 mid = new Vector2(X0 + W / 2f - 1024f, Y0 + H / 2f - 1024f) - (push ? new Vector2(65f, 16f) : Vector2.Zero);
            Vector2 at = ax * mid.X + ay * mid.Y, x = ax * (W / 4f * k), y = ay * (H / 4f * k);
            s.Transform = new Transform2D(new Vector2(side * x.X, x.Y), new Vector2(side * y.X, y.Y), model.Offset + new Vector2(side * at.X, at.Y) * k);
            m.SetShaderParameter("t", t); m.SetShaderParameter("aa", Mathf.Clamp(1.2f / Mathf.Max(k * Mathf.Abs(model.GlobalScale.X), 0.01f), 2f, 10f));
            s.Visible = true;
        }
    }
}
