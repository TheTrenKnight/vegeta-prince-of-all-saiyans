using System;
using Godot;

namespace VegetaMod.VegetaCode.Presentation
{
    public static class VegetaDragonThrowSwoosh
    {
        private const string Dir = "res://Vegeta/Images/Charui/vegeta_combat_model", End = "_dragonthrow_pose.png";
        private const float Life = 0.33f, Reach = 1.2f;   // seconds; the square's half size in arc radii

        private sealed class Row
        {
            internal readonly string Pose, Swing; internal readonly float X, Y, Rx, Ry; internal readonly bool Ego;
            internal Row(string form, string prefix, float x, float y, float rx, float ry, bool ego = false) { Pose = Dir + form + End; Swing = Dir + "_frame_" + prefix + "dragonthrow_3_swing.png"; X = x; Y = y; Rx = rx; Ry = ry; Ego = ego; }
        }

        private static readonly Row[] Rows =
        {
            new Row("", "", -15f, 46f, 1016f, 642f),
            new Row("_majin", "majin_", 62f, 227f, 1062f, 561f),
            new Row("_super_saiyan_1", "ssj1_", 62f, 227f, 1062f, 561f),
            new Row("_super_vegeta", "sv_", 22f, 274f, 1065f, 482f),
            new Row("_super_saiyan_2", "ssj2_", 62f, 227f, 1062f, 561f),
            new Row("_super_saiyan_3", "ssj3_", -47f, 282f, 1041f, 604f),
            new Row("_super_saiyan_4", "ssj4_", 10f, -179f, 1079f, 631f),
            new Row("_super_saiyan_god", "god_", -46f, 343f, 842f, 531f),
            new Row("_super_saiyan_blue", "blue_", 14f, 263f, 844f, 587f),
            new Row("_super_saiyan_blue_evolved", "evolved_", -54f, 295f, 864f, 549f),
            new Row("_ultra_ego", "ue_", 61f, 228f, 1063f, 562f, true),
            new Row("_ultra_ego_destroyer", "ued_", 40f, 271f, 1228f, 665f, true),
            new Row("_great_ape", "ape_", -75f, -330f, 889f, 428f)
        };

        internal const string Code = "shader_type canvas_item; render_mode unshaded, blend_premul_alpha;\nuniform float b; uniform float e; uniform float fade; uniform float px; uniform vec3 edge; uniform vec3 mid;\n"
            + "float h1(float i, float k) { return fract(sin(i * 12.9898 + k * 78.233) * 43758.5453); }\n"
            + "float n1(float x, float k) { float i = floor(x); float f = x - i; f = f * f * (3.0 - 2.0 * f); return mix(h1(i, k), h1(i + 1.0, k), f); }\n"
            // one stroke along the arc from <s0> to <s1>: how solid (x), how white (y)
            + "vec2 stroke(float r, float s, float s0, float s1, float rim, float w, float k) {\n"
            + " float v = (s - s0) / max(s1 - s0, 0.001); float on = step(s0 + 0.02, s1) * step(0.0, v) * step(v, 1.0); v = clamp(v, 0.0001, 0.9999);\n"
            + " float wide = max(w * pow(v, 1.15) * pow(1.0 - v, 0.42) * 1.9 * min(1.0, (s1 - s0) / 0.35), 0.0001); float d = clamp((rim - r) / wide, -0.5, 1.6); float aa = px / wide;\n"
            + " float rag = 0.16 * (n1(s * 9.0 + k, k) - 0.5) * (1.0 - v);\n"
            + " float al = on * smoothstep(0.0, aa, d + rag * 0.2) * (1.0 - smoothstep(0.93 - aa, 1.0, d + rag)); float fib = n1((d + 1.0) * 11.0, k + 3.0);\n"
            + " al *= max(smoothstep(fib * 0.62 - 0.10, fib * 0.62 + 0.12, v), smoothstep(0.45, 0.70, v));\n"
            + " float core = smoothstep(0.07, 0.24, d) * (1.0 - smoothstep(0.55, 0.95, d + 0.22 * (fib - 0.5))) * smoothstep(0.06, 0.42, v + 0.25 * (fib - 0.5)); return vec2(al, core); }\n"
            + "vec4 over(vec4 o, vec2 c, float f) { vec3 col = mix(edge, vec3(1.0), c.y); col += (mid - col) * (4.0 * c.y * (1.0 - c.y) * 0.55); float al = c.x * f; return vec4(col * al, al) + o * (1.0 - al); }\n"
            + "void fragment() { vec2 p = (UV - 0.5) * 2.4; float r = length(p); float a = atan(p.y, p.x) * 57.29578; a -= 360.0 * step(120.0, a); float s = (a + 182.0) / 218.0;\n"
            + " vec4 o = over(vec4(0.0), stroke(r, s, max(b, 0.30), min(e, 0.93), 1.09, 0.045, 5.0), 0.85);\n"
            + " o = over(o, stroke(r, s, b, e, 1.0, 0.215, 1.0), 1.0);\n"
            + " o = over(o, stroke(r, s, max(b, 0.42), min(e, 0.90), 0.80, 0.05, 9.0), 0.85);\n"
            + " COLOR = o * fade; }\n";

        private static Shader s_shader;

        private static float Ease(float a, float b, float x) { x = Mathf.Clamp((x - a) / (b - a), 0f, 1f); return x * x * (3f - 2f * x); }

        // <pose>: the throw picture that is about to be shown; <again>: the second throw of the same card (it starts from the swing, the throw picture of the first may still be up)
        public static void Start(Sprite2D model, string pose, bool again)
        {
            try
            {
                Row row = null;
                foreach (Row r in Rows) { if (string.Equals(r.Pose, pose, StringComparison.Ordinal)) { row = r; break; } }
                if (row == null || model == null || !GodotObject.IsInstanceValid(model) || !model.IsInsideTree()) { return; }
                if (s_shader == null || !GodotObject.IsInstanceValid(s_shader)) { s_shader = new Shader(); s_shader.Code = Code; }
                ShaderMaterial m = new ShaderMaterial(); m.Shader = s_shader; m.SetShaderParameter("fade", 0f);
                m.SetShaderParameter("edge", row.Ego ? new Vector3(0.769f, 0.188f, 0.922f) : new Vector3(0.149f, 0.518f, 0.961f));
                m.SetShaderParameter("mid", row.Ego ? new Vector3(0.941f, 0.647f, 1f) : new Vector3(0.588f, 0.831f, 1f));
                Sprite2D s = VegetaChargeOrb.Make("VegetaDragonThrowSwoosh", m);
                s.ZIndex = 0; s.ShowBehindParent = true;
                model.AddChild(s);
                float began = -1f, late = again ? 0.12f : 0.21f;
                Tween tw = s.CreateTween();
                tw.TweenMethod(Callable.From<float>((Action<float>)delegate (float u)
                {
                    if (!GodotObject.IsInstanceValid(s) || !GodotObject.IsInstanceValid(model)) { return; }
                    string shown = model.Texture == null ? "" : ((Resource)model.Texture).ResourcePath;
                    bool swing = string.Equals(shown, row.Swing, StringComparison.Ordinal), thrown = string.Equals(shown, row.Pose, StringComparison.Ordinal);
                    if (began < 0f)
                    {
                        if (swing) { began = u; }
                        else if (thrown && u > late) { began = u - 0.08f; }   // a stall skipped the swing picture
                        else { return; }
                    }
                    float t = u - began;
                    if (t >= Life || (!swing && !thrown)) { s.Visible = false; return; }   // done, or he was hit or changed form
                    Set(s, m, model, row, t);
                }), (Variant)(0f), (Variant)(1.2f), 1.2);
                tw.TweenCallback(Callable.From((Action)delegate { if (GodotObject.IsInstanceValid(s)) { s.QueueFree(); } }));
            }
            catch (Exception ex)
            {
                GD.PrintErr("[Vegeta] Dragon Throw swoosh skipped: " + ex.Message);
            }
        }

        // <t>: seconds after the swing started. Everything is in his own picture's measure, so the size, the lunge and the side he faces come from his sprite
        private static void Set(Sprite2D s, ShaderMaterial m, Sprite2D model, Row row, float t)
        {
            float k = model.Texture.GetHeight() / 2048f, side = model.FlipH ? -1f : 1f;
            s.Transform = new Transform2D(new Vector2(side * row.Rx * k * Reach * 2f / 4f, 0f), new Vector2(0f, row.Ry * k * Reach * 2f / 4f), model.Offset + new Vector2(side * row.X * k, row.Y * k));
            float seen = Mathf.Max(row.Rx * k * Mathf.Abs(model.GlobalScale.X), 1f);
            m.SetShaderParameter("px", Mathf.Clamp(1.5f / seen, 0.003f, 0.03f));
            m.SetShaderParameter("e", 1f - Mathf.Pow(1f - Mathf.Min(t / 0.115f, 1f), 1.7f)); m.SetShaderParameter("b", 0.93f * Ease(0.09f, 0.30f, t));
            m.SetShaderParameter("fade", 1f - Ease(0.20f, Life, t));
            s.Visible = t > 0.001f;
        }
    }
}
