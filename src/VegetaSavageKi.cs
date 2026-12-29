using Godot;

namespace VegetaMod.VegetaCode.Presentation
{
    // Units: 1 = his standing height, the middle of the quad = the middle of his body.
    public static class VegetaSavageKi
    {
        private const float Half = 1f;   // the quad reaches this far from the middle, both ways
        private const string Code = "shader_type canvas_item;\nrender_mode blend_premul_alpha, unshaded;\n"
            + "uniform float t = 0.0; uniform float grow = 0.0; uniform float fade = 0.0; uniform float px = 0.003; uniform float spiky = 0.0; uniform float front = 0.0;\n"
            + "uniform vec3 edge = vec3(1.0); uniform vec3 band = vec3(1.0); uniform vec3 pale = vec3(1.0);\n"
            + "float h1(float i, float s) { return fract(i * 0.618034 + s * 0.377); }\n"
            // a pointed line from a to b, thickest (half-width w) at m of the way: x = how deep inside (0 at its rim, 1 on its middle line, below 0 outside), y = the distance to it
            + "vec2 lens(vec2 p, vec2 a, vec2 b, float m, float w) { vec2 ab = b - a; float l = max(length(ab), 0.0001); vec2 d = ab / l; float s = dot(p - a, d) / l; float e = abs(dot(p - a, vec2(-d.y, d.x)));\n"
            + " float pr = clamp(s < m ? s / m : (1.0 - s) / (1.0 - m), 0.0, 1.0); float ww = max(w * pr, 0.0001); float q = (s > 0.0 && s < 1.0) ? 1.0 - e / ww : -1.0; return vec2(q, max(length(p - a - ab * clamp(s, 0.0, 1.0)) - ww, 0.0)); }\n"
            + VegetaKiMoves.Corner
            + "float n2(vec2 p) { vec2 i = floor(p); vec2 f = fract(p); f = f * f * (3.0 - 2.0 * f); vec4 k = vec4(hc(i), hc(i + vec2(1.0, 0.0)), hc(i + vec2(0.0, 1.0)), hc(i + vec2(1.0, 1.0))); return mix(mix(k.x, k.y, f.x), mix(k.z, k.w, f.x), f.y); }\n"
            // one row of flame tips along <c> (one per whole number), 0..1 high
            + "float tips(float c, float s, float tick) { float i = floor(c + 40.0); float f = abs(fract(c + 40.0) - 0.5) * 2.0; return (0.45 + 0.55 * h1(i, s) + 0.16 * (h1(i, tick + s) - 0.5)) * pow(1.0 - f, 1.15); }\n"
            + "void fragment() {\n"
            + " vec2 p = (UV * 2.0 - 1.0) * vec2(1.0, -1.0); float tick = floor(t * 16.0); vec3 col = vec3(0.0); float al = 0.0; vec3 lit = vec3(0.0);\n"
            + " if (spiky > 0.5) {\n"
            + "  if (front < 0.5) {\n"
            // the crown: tall flames behind him, fanning out a little; the two fans: flames sweeping up and out from his feet
            + "   vec2 c = p - vec2(0.0, -1.7); float a = atan(c.x, c.y) + 0.010 * (n2(vec2(p.y * 9.0 - t * 10.0, 3.0)) - 0.5); float kk = abs(a) / 0.225; float k = min(kk, 1.2);\n"
            + "   float top = mix(0.37, -0.10, pow(k, 1.5)) + 0.34 * (1.0 - 0.35 * k) * max(tips(a * 19.0 + 0.5, 1.0, tick), 0.72 * tips(a * 38.0, 4.0, tick)); top = mix(-0.3, top, grow); float bot = mix(-0.50, -0.14, pow(min(k, 1.0), 1.4)) - 0.10 * tips(a * 27.0, 7.0, tick);\n"
            + "   float deep = min(min(top - p.y, (p.y - bot) * 0.7), (1.08 - k) * 0.30); float gl = max(max(p.y - top, (bot - p.y) * 0.7), (kk - 1.08) * 0.36);\n"
            + "   vec2 q = vec2(abs(p.x) - 0.03, p.y + 0.56); float d = length(q); float b = atan(q.x, q.y) + (p.x < 0.0 ? 3.0 : 0.0); float ab = atan(q.x, q.y); float reach = (mix(0.62, 0.40, smoothstep(0.45, 0.95, ab)) * 0.62 + 0.24 * max(tips(b * 6.5, 11.0, tick), 0.7 * tips(b * 13.0, 13.0, tick))) * grow;\n"
            + "   float fan = min(reach - d, min(ab - 0.34, 1.02 - ab) * (0.10 + d) * 0.8); deep = max(deep, fan); gl = min(gl, max(d - reach, -min(ab - 0.34, 1.02 - ab) * (0.10 + d)));\n"
            + "   float ln = n2(vec2((fan > min(top - p.y, 0.2) ? b * 24.0 : a * 95.0), (fan > min(top - p.y, 0.2) ? d : p.y) * 5.0 - t * 12.0)) - 0.5; float v = min(deep, 0.135) + ln * 0.21 * smoothstep(0.0, 0.05, deep);\n"
            + "   al = smoothstep(-px, px, deep); col = mix(edge, band, smoothstep(0.012, 0.020, v)); col = mix(col, pale, smoothstep(0.045, 0.058, v)); col = mix(col, vec3(1.0), smoothstep(0.085, 0.10, v)); lit += edge * exp(-max(gl, 0.0) * 22.0) * 0.55 * grow;\n"
            + "  }\n"
            + "  vec2 q = p - vec2(0.0, -0.02); vec2 rr = vec2(0.345, 0.075) * (0.45 + 0.55 * grow); float el = length(q / rr); float e = abs(el - 1.0) * length(q) / max(el, 0.001) * mix(1.0, 0.75, clamp(abs(q.x) / rr.x, 0.0, 1.0)); float w = 0.0125 * mix(0.65, 1.5, clamp(abs(q.x) / rr.x, 0.0, 1.0));\n"
            + "  float side = front > 0.5 ? step(q.y, 0.0) : step(0.0, q.y); float hoop = (1.0 - smoothstep(w - px, w + px, e)) * side; vec3 hc = mix(vec3(1.0), pale, smoothstep(0.35, 0.8, e / w)); col = mix(col, hc, hoop); al = max(al, hoop); lit += band * exp(-max(e - w, 0.0) * 55.0) * 0.75 * (front > 0.5 ? 0.6 * smoothstep(0.0, 0.03, -q.y) : 1.0) * grow;\n"
            + " } else {\n"
            + "  vec2 q = p - vec2(0.0, 0.05); float rad = 0.335 * (0.45 + 0.55 * grow); float d = length(q); float an = atan(q.y, q.x) / 6.2831853 + 0.5; float side = front > 0.5 ? step(q.y, 0.0) : step(0.0, q.y);\n"
            + "  float w = 0.0125 * (1.0 + 0.55 * sin(an * 6.2831853 + 0.8)); float e = abs(d - rad); float white = (1.0 - smoothstep(w - px, w + px, e)) * side; lit += (band * exp(-max(e - w, 0.0) * 62.0) * 0.85 + edge * exp(-max(e - w, 0.0) * 22.0) * 0.32) * (front > 0.5 ? 0.6 * smoothstep(0.0, 0.06, -q.y) : 1.0);\n"
            + "  if (front < 0.5) { for (int i = 0; i < 13; i++) { float a = (float(i) + 0.75 * (h1(float(i), 1.0) - 0.5)) / 13.0 * 6.2831853; float j = h1(float(i) + 5.0, tick); float lg = h1(float(i), 2.0); vec2 dir = vec2(cos(a), sin(a));\n"
            + "   vec2 r = lens(p, vec2(0.0, 0.05) + dir * (rad - (0.05 + 0.10 * lg) * grow), vec2(0.0, 0.05) + dir * (rad + (0.09 + 0.17 * lg) * (0.75 + 0.5 * j) * grow), 0.40, 0.0125); white = max(white, smoothstep(0.0, 0.35, r.x)); lit = max(lit, (band * exp(-r.y * 60.0) * 0.8 + edge * exp(-r.y * 22.0) * 0.30) * grow); } }\n"
            + "  else { for (int i = 0; i < 4; i++) { vec2 a = i == 0 ? vec2(-0.36, 0.03) : (i == 1 ? vec2(-0.23, -0.13) : (i == 2 ? vec2(0.36, 0.09) : vec2(-0.20, 0.27))); vec2 b = i == 0 ? vec2(-0.02, -0.12) : (i == 1 ? vec2(0.13, -0.24) : (i == 2 ? vec2(0.15, -0.01) : vec2(-0.19, -0.26)));\n"
            + "   float g = clamp(grow * 1.3 - 0.1 * float(i), 0.0, 1.0); vec2 r = lens(p, a, mix(a, b, g), i == 3 ? 0.5 : 0.12, 0.0115); white = max(white, smoothstep(0.0, 0.35, r.x) * step(0.01, g)); lit = max(lit, (band * exp(-r.y * 70.0) * 0.8 + edge * exp(-r.y * 26.0) * 0.25) * g); } }\n"
            + "  al = white; col = vec3(1.0);\n"
            + " }\n"
            + " float rim = smoothstep(1.0, 0.86, max(abs(p.x), abs(p.y))); lit = min(lit, vec3(1.0)) * (1.0 - al) * rim;\n"
            + " COLOR = vec4((col * al + lit) * fade, al * fade);\n"
            + "}\n";
        private static Shader s_shader;
        private static ImageTexture s_dot;

        // one layer for his form (0 base, 1 Super Saiyan, 2 Super Saiyan 4, 3 Blue); hidden until Set
        internal static Sprite2D Make(Node2D root, int form, bool front)
        {
            if (s_shader == null || !GodotObject.IsInstanceValid(s_shader)) { s_shader = new Shader(); s_shader.Code = Code; }
            if (s_dot == null || !GodotObject.IsInstanceValid(s_dot)) { Image im = Image.CreateEmpty(4, 4, false, Image.Format.Rgba8); im.Fill(Colors.White); s_dot = ImageTexture.CreateFromImage(im); }
            Vector3 edge = new Vector3(0.28f, 0.42f, 1f), band = new Vector3(0.55f, 0.68f, 1f), pale = new Vector3(0.86f, 0.91f, 1f);
            if (form == 1) { edge = new Vector3(1f, 0.58f, 0.05f); band = new Vector3(1f, 0.82f, 0.22f); pale = new Vector3(1f, 0.95f, 0.62f); }
            else if (form == 2) { edge = new Vector3(1f, 0.52f, 0.02f); band = new Vector3(1f, 0.80f, 0.05f); pale = new Vector3(1f, 0.94f, 0.45f); }
            else if (form == 3) { edge = new Vector3(0.12f, 0.42f, 0.98f); band = new Vector3(0.40f, 0.72f, 1f); pale = new Vector3(0.80f, 0.93f, 1f); }
            ShaderMaterial m = new ShaderMaterial(); m.Shader = s_shader;
            m.SetShaderParameter("edge", edge); m.SetShaderParameter("band", band); m.SetShaderParameter("pale", pale);
            m.SetShaderParameter("spiky", form >= 2 ? 1f : 0f); m.SetShaderParameter("front", front ? 1f : 0f); m.SetShaderParameter("fade", 0f);
            Sprite2D s = new Sprite2D(); s.Name = front ? "SavageKiFront" : "SavageKiBack"; s.Texture = s_dot; s.Material = m; s.Visible = false;
            root.AddChild(s);
            return s;
        }

        // at <mid> (the middle of his body), <height> = his standing height on screen; grow 0..1, fade 0..1
        internal static void Set(Sprite2D s, Vector2 mid, float height, float side, float t, float grow, float fade)
        {
            ShaderMaterial m = s == null || !GodotObject.IsInstanceValid(s) ? null : s.Material as ShaderMaterial;
            if (m == null) { return; }
            s.Visible = fade > 0f;
            s.GlobalPosition = mid; s.GlobalScale = new Vector2(Half * 2f * height / 4f * side, Half * 2f * height / 4f);
            m.SetShaderParameter("t", t); m.SetShaderParameter("grow", grow); m.SetShaderParameter("fade", fade); m.SetShaderParameter("px", 1.2f / Mathf.Max(height, 1f));
        }
    }
}
