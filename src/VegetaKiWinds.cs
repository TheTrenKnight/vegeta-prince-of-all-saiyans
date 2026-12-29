using System;
using Godot;

namespace VegetaMod.VegetaCode.Presentation
{
    public static class VegetaKiWinds
    {
        private const float High = 960f;   // the square's height, in move units
        private const string Code =
            "shader_type canvas_item; render_mode unshaded, blend_premul_alpha;\n"
            + "uniform float t; uniform float len; uniform float high; uniform float blen; uniform float wd; uniform float fade; // lengths in move units; wd: 0..1 how far the coils have opened\n"
            + "uniform float r1; uniform float orb; // the wave's own shape (VegetaStripBeams.Smooth)\n"
            + VegetaKiMoves.Corner
            + "float noise(vec2 p) { vec2 i = floor(p); vec2 f = p - i; f = f * f * (3.0 - 2.0 * f);\n"
            + " return mix(mix(hc(i), hc(i + vec2(1.0, 0.0)), f.x), mix(hc(i + vec2(0.0, 1.0)), hc(i + vec2(1.0, 1.0)), f.x), f.y); }\n"
            + "void fragment() {\n"
            + " float x = UV.x * len; float y = (UV.y - 0.5) * high;\n"
            + " float r = mix(orb, r1, clamp(x / len, 0.0, 1.0));\n"
            + " float ends = smoothstep(orb * 0.3, orb * 1.6, x) * (1.0 - smoothstep(blen - r * 1.5, blen - r * 0.3, x)) * (1.0 - fade); vec4 o = vec4(0.0);\n"
            + " if (ends > 0.002) { for (int n = 0; n < 6; n++) {\n"
            + "  float i = float(n % 3); float ph = x * 0.0105 - t * 13.5 + i * 2.0943951 + 0.35 * sin(x * 0.004 + i * 2.0); float z = cos(ph);\n"
            + "  float front = smoothstep(-0.25, 0.25, z); float dep = (n < 3 ? (1.0 - front) * 0.34 : front) * ends; if (dep < 0.003) { continue; }\n"
            + "  float amp = r * (0.55 + 0.47 * wd); float sl = z * amp * 0.0105; float d0 = (y - sin(ph) * amp) / sqrt(1.0 + sl * sl); float s = x - t * 1290.0 + i * 777.0;\n"
            + "  float body = smoothstep(0.22, 0.60, noise(vec2(s * 0.0060, i * 9.0 + 3.5))); float w0 = (6.0 + 0.075 * r) * (0.35 + 0.65 * wd) * (0.30 + 0.70 * body); float u = 5.0 + 0.42 * w0;\n"
            + "  if (abs(d0) > w0 * 1.9 + u * 6.0) { continue; }\n"
            + "  float far = 9.0; float core = 0.0; float lick = 0.0;\n"
            + "  for (int j = 0; j < 3; j++) {\n"   // three flames twisted together, each torn by its own noise
            + "   float e = float(j); vec4 a = j == 0 ? vec4(0.34, 0.011, 0.0, 0.0) : (j == 1 ? vec4(0.20, 0.015, 0.75, 0.016) : vec4(0.13, 0.019, -0.70, 0.021));\n"
            + "   vec3 b = j == 0 ? vec3(0.013, 0.4, 4.6) : (j == 1 ? vec3(0.026, 0.3, 3.0) : vec3(0.040, 0.2, 2.2));\n"
            + "   float w = w0 * a.x * (0.10 + 0.90 * smoothstep(0.20, 0.62, noise(vec2(s * a.y, i * 5.0 + e * 11.0 + 21.0))));\n"
            + "   float d = d0 + w0 * (a.z * sin(s * a.w + i + e) + (noise(vec2(s * (0.018 + 0.006 * e), i * 4.0 + e * 7.0 + 50.0)) - 0.5) * 1.5);\n"
            + "   float av = abs(d) - w; float q = max(av, 0.0); float sd = (d < 0.0 ? 31.0 : 0.0) + i * 13.0 + e * 5.0;\n"
            + "   far = min(far, q / u); core = max(core, 1.0 - smoothstep(-0.30, 0.22, av / u));\n"
            + "   float p = s - q * 3.0; float g = clamp((noise(vec2(p * b.x + 2.0, sd + 2.0)) - 0.25) / 0.6, 0.0, 1.0); float l = b.y + (b.z - b.y) * g * g;\n"
            + "   lick = max(lick, pow(clamp(1.0 - q / u / l, 0.0, 1.0), 1.2) * smoothstep(0.30, 0.62, noise(vec2(p * b.x * 2.7 + 6.0, sd + 80.0))));\n"
            + "  }\n"
            + "  float tight = exp(-far * 1.5); float al = clamp(core + tight * 0.78 + lick * 0.85, 0.0, 1.0) * dep * (0.35 + 0.65 * body);\n"
            + "  vec3 c = mix(vec3(1.0, 0.50, 0.02), vec3(1.0, 0.70, 0.06), smoothstep(0.10, 0.62, max(tight, lick * 0.7)));\n"
            + "  c = mix(c, vec3(1.0, 0.93, 0.55), clamp(exp(-far * 5.0) + core, 0.0, 1.0) * 0.65); c = mix(c, vec3(1.0, 1.0, 0.93), smoothstep(0.35, 0.95, core));\n"
            + "  o = o * (1.0 - al) + vec4(c * al, al);\n"
            + " } }\n"
            + " COLOR = o;\n"
            + "}\n";
        private static Shader s_shader;
        private static ImageTexture s_dot;

        public static Sprite2D Make()
        {
            if (s_shader == null || !GodotObject.IsInstanceValid(s_shader)) { s_shader = new Shader(); s_shader.Code = Code; }
            if (s_dot == null || !GodotObject.IsInstanceValid(s_dot)) { Image im = Image.CreateEmpty(4, 4, false, Image.Format.Rgba8); im.Fill(Colors.White); s_dot = ImageTexture.CreateFromImage(im); }
            ShaderMaterial m = new ShaderMaterial(); m.Shader = s_shader;
            m.SetShaderParameter("t", 0f); m.SetShaderParameter("len", 1f); m.SetShaderParameter("high", High); m.SetShaderParameter("blen", 0f); m.SetShaderParameter("wd", 0f); m.SetShaderParameter("fade", 1f);
            m.SetShaderParameter("r1", 1f); m.SetShaderParameter("orb", 1f);
            Sprite2D s = new Sprite2D(); s.Name = "VegetaKiWinds"; s.Texture = s_dot; s.Material = m; s.Centered = false; s.Visible = false;
            return s;
        }

        // round the wave of the shape r1, orb (move units) that leaves <from> to <side> (1 right, -1 left) and is <blen> of <reach> long; <unit>: one move unit in the parent's units
        public static void Set(Sprite2D s, Vector2 from, float side, float blen, float reach, float unit, float t, float open, float fade, float r1, float orb)
        {
            if (s == null || !GodotObject.IsInstanceValid(s)) { return; }
            float u = Mathf.Max(unit, 0.001f), len = Mathf.Max(reach, 1f);
            s.Transform = new Transform2D(new Vector2(side * len / 4f, 0f), new Vector2(0f, High * u / 4f), from + new Vector2(0f, -High * u * 0.5f));
            ShaderMaterial m = (ShaderMaterial)s.Material;
            m.SetShaderParameter("t", t); m.SetShaderParameter("len", len / u); m.SetShaderParameter("blen", blen / u); m.SetShaderParameter("wd", open); m.SetShaderParameter("fade", Mathf.Clamp(fade, 0f, 1f));
            m.SetShaderParameter("r1", r1); m.SetShaderParameter("orb", orb);
            s.Visible = true;
        }
    }
}
