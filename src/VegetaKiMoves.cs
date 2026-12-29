using System;
using Godot;
using VegetaMod.VegetaCode.Characters;

namespace VegetaMod.VegetaCode.Presentation
{
    // Used by Shine Shot, Ego Blast, Ruthless Elimination, Prince of All Saiyans, Final Explosion, Full Power Final Explosion, Dirty
    // Fireworks, Vegito's Banshee Blast and Big Bang Flash, Gogeta's Punisher Shield and Spirit Flare.
    // All sizes in screen units.
    public static class VegetaKiMoves
    {
        // glow colour, pale colour next to the white
        internal static readonly Vector3[] Gold = { new Vector3(1f, 0.72f, 0.10f), new Vector3(1f, 0.95f, 0.62f) };
        internal static readonly Vector3[] Pink = { new Vector3(1f, 0.16f, 0.72f), new Vector3(1f, 0.74f, 0.95f) };
        internal static readonly Vector3[] Purple = { new Vector3(0.66f, 0.16f, 1f), new Vector3(0.90f, 0.72f, 1f) };
        internal static readonly Vector3[] Blue = { new Vector3(0.10f, 0.58f, 1f), new Vector3(0.70f, 0.93f, 1f) };
        internal static readonly Vector3[] White = { new Vector3(0.30f, 0.50f, 1f), new Vector3(0.82f, 0.90f, 1f) };   // base Vegito's blue-white
        internal static readonly Vector3[] Fire = { new Vector3(1f, 0.50f, 0.06f), new Vector3(1f, 0.90f, 0.55f) };
        internal static readonly Vector3[] Sun = { new Vector3(1f, 0.62f, 0.08f), new Vector3(1f, 0.95f, 0.60f) };

        private const float Tall = 1.6f;   // half the tail's square, in ball radii

        internal const string Corner =
            "float hc(vec2 p) { uvec2 hc_at = uvec2(ivec2(p)); uint hc_n = hc_at.x * 374761393u + hc_at.y * 668265263u; hc_n = (hc_n ^ (hc_n >> 13u)) * 1274126177u; hc_n = hc_n ^ (hc_n >> 16u); return float(hc_n & 16777215u) / 16777216.0; }\n";

        internal const string Noise = Corner
            + "float noise(vec2 p) { vec2 i = floor(p); vec2 f = p - i; f = f * f * (3.0 - 2.0 * f);\n"
            + " return mix(mix(hc(i), hc(i + vec2(1.0, 0.0)), f.x), mix(hc(i + vec2(0.0, 1.0)), hc(i + vec2(1.0, 1.0)), f.x), f.y); }\n";
        private const string Head = "shader_type canvas_item; render_mode unshaded, blend_premul_alpha;\nuniform float t; uniform float fade; uniform vec3 glow; uniform vec3 pale;\n";

        internal const string BallCode = Head + "uniform float room; uniform float hole; // in ball radii; hole: how far it has burnt away\n"
            + Noise + VegetaKiBall.Look
            + "void fragment() { vec2 p = (UV - 0.5) * 2.0 * room; vec4 k4 = ki(p, t, glow, pale, 0.9, room);\n"
            + " if (hole > 0.0) { float d = length(p); float hn = 0.40 * noise(vec2(p.x * 2.6 + 30.0, p.y * 2.6 - t * 3.0 + 50.0)) + 0.32 * noise(vec2(p.x * 6.0 + 29.0, p.y * 6.0 + t * 4.0 + 70.0))\n"
            + "  + 0.18 * noise(vec2(p.x * 13.0 + 69.0, p.y * 13.0 - t * 5.0 + 90.0)) + 0.10 * noise(vec2(p.x * 29.0 + 133.0, p.y * 29.0 + 190.0)); float hv = d * 0.72 + hn * 0.55 - hole;\n"
            + "  float kk = (1.0 - smoothstep(0.0, 0.16, hv)) * (1.0 - smoothstep(0.95, 1.06, d)); k4.rgb = mix(k4.rgb, (glow * 0.6 + pale * 0.4) * k4.a, kk); k4 *= smoothstep(-0.10, 0.0, hv); }\n"
            + " COLOR = k4 * fade; }\n";

        // from the ball (right edge) back to where it came from
        internal const string TailCode = Head + "uniform float len; uniform float tall; uniform float px; uniform float tip; // len, tall: the square's length and half height in ball radii\n"
            + Noise
            + "void fragment() {\n"
            + " float k = 1.0 - UV.x; float x = k * len; float y = (UV.y - 0.5) * 2.0 * tall; float ay = abs(y);\n"
            + " float e = pow(max(1.0 - k, 0.0), 0.42) * (0.90 + 0.24 * (noise(vec2(x * 1.6 - t * 12.0 + 60.0, y > 0.0 ? 3.5 : 9.5)) - 0.5) * min(k * 5.0, 1.0)); e = max(e * mix(1.0, pow(clamp(k / 0.16, 0.0, 1.0), 0.6), tip), 0.001);\n"
            + " float w = ay / e; float aa = 1.3 * px / e; float re = 0.42 + 0.80 * (0.6 * noise(vec2(y * 4.5 + 30.0, t * 6.0 + 5.0)) + 0.4 * noise(vec2(y * 12.0 + 70.0, t * 10.0 + 9.0)));\n"
            + " float b = (1.0 - smoothstep(1.0 - aa, 1.0 + aa, w)) * (1.0 - smoothstep(re - 0.10, re, k * (1.0 + 0.25 * w)));\n"
            + " float m = w * 0.75 + k * 1.05 + (noise(vec2(x * 0.55 - t * 8.0 + 60.0, y * 8.0 + 40.0)) - 0.5) * 0.75;\n"
            + " vec3 col = mix(glow * vec3(0.62, 0.55, 0.85), glow, 1.0 - smoothstep(0.78, 0.90, m)); col = mix(col, pale, 1.0 - smoothstep(0.50, 0.60, m)); col = mix(col, vec3(1.0), 1.0 - smoothstep(0.34, 0.42, m));\n"
            + " float al = b * (1.0 - smoothstep(0.62, 1.0, k) * 0.8); float gl = exp(-max(w - 1.0, 0.0) * 4.0) * 0.34 * (1.0 - smoothstep(0.35, 0.9, k)) * exp(-max(ay - 1.2, 0.0) * 3.0) * (1.0 - smoothstep(0.75, 1.0, ay / tall));\n"
            + " COLOR = vec4(col * al + glow * gl * (1.0 - al), al) * fade;\n"
            + "}\n";

        // Banshee Blast: a long thin tail lying along the curve the ball flies. way: the whole way's length, bow: how far it swings out, both in ball radii; at: how far the ball is, 0..1
        internal const string ArcCode = Head + "uniform float way; uniform float bow; uniform float at; uniform float tail; uniform float wide; uniform float px;\n"
            + Noise
            + "void fragment() {\n"
            + " float s = (UV.x * (way + 4.0) - 2.0) / way; float q = clamp(s, 0.0, 1.0); float y = (UV.y - 0.5) * 2.0 * wide - bow * 4.0 * q * (1.0 - q); float ay = abs(y);\n"
            + " float x = (at - s) * way; float ln = max(min(tail, at * way), 0.05); float k = x / ln; float on = step(0.0, k) * step(k, 1.0); k = clamp(k, 0.0, 1.0);\n"
            + " float e = max(pow(max(1.0 - k, 0.0), 0.55) * (0.85 + 0.24 * (noise(vec2(x * 0.8 - t * 12.0 + 60.0, y > 0.0 ? 3.5 : 9.5)) - 0.5) * min(k * 8.0, 1.0)), 0.001); float w = ay / e; float aa = 1.2 * px / e;\n"
            + " float re = 0.50 + 0.70 * (0.6 * noise(vec2(y * 4.5 + 30.0, t * 6.0 + 5.0)) + 0.4 * noise(vec2(y * 12.0 + 70.0, t * 10.0 + 9.0)));\n"
            + " float b = (1.0 - smoothstep(1.0 - aa, 1.0 + aa, w)) * (1.0 - smoothstep(re - 0.12, re, k * (1.0 + 0.25 * w)));\n"
            + " float m = w * 0.7 + k * 0.75 + (noise(vec2(x * 0.35 - t * 8.0 + 60.0, y * 6.0 + 40.0)) - 0.5) * 0.5;\n"
            + " vec3 col = mix(glow, pale, 1.0 - smoothstep(0.62, 0.76, m)); col = mix(col, vec3(1.0), 1.0 - smoothstep(0.36, 0.46, m));\n"
            + " float al = b * (1.0 - smoothstep(0.70, 1.0, k) * 0.7) * on; float gl = exp(-max(w - 1.0, 0.0) * 1.6) * 0.42 * (1.0 - smoothstep(0.5, 1.0, k)) * on * exp(-max(ay - 1.0, 0.0) * 1.1);\n"
            + " COLOR = vec4(col * al + glow * gl * (1.0 - al), al) * fade;\n"
            + "}\n";

        internal const string RingCode = Head + "uniform float width; uniform float cut; // the square reaches 1.5 ring radii; cut 1: only the near half\n"
            + Noise
            + "void fragment() {\n"
            + " vec2 p = (UV - 0.5) * 3.0; float d = length(p); vec2 c = p / max(d, 0.001);\n"
            + " float n = noise(vec2(c.x * 7.0 + 30.0 + t * 5.0, c.y * 7.0 + 30.0 - d * 3.0)); float n2 = noise(vec2(c.x * 19.0 + 60.0 - t * 7.0, c.y * 19.0 + 60.0 + d * 2.0)); float w = (0.055 + 0.11 * n) * width; float e = abs(d - 0.90);\n"
            + " float core = (1.0 - smoothstep(w * 0.30, w * 0.44, e)) * 0.9; float band = 1.0 - smoothstep(w * 0.95, w * 1.15, e);\n"
            + " float lick = smoothstep(0.90, 0.95, d) * pow(clamp(1.0 - (d - 0.90) / (0.04 + 0.20 * n2 * n2), 0.0, 1.0), 1.3) * 0.9 + smoothstep(0.45, 0.9, d) * (1.0 - step(0.90, d)) * smoothstep(0.60, 0.75, n2) * 0.45;\n"
            + " float b = clamp(max(band, lick), 0.0, 1.0); vec3 col = glow * 0.85 + pale * 0.15; col = mix(col, pale, 1.0 - smoothstep(w * 0.55, w * 0.72, e)); col = mix(col, vec3(1.0), core);\n"
            + " float rim = 1.0 - smoothstep(0.85, 1.0, max(abs(UV.x - 0.5), abs(UV.y - 0.5)) * 2.0); float gl = exp(-e * 8.0) * 0.7;\n"
            + " COLOR = vec4(col * b + glow * gl * (1.0 - b), b) * rim * fade * (1.0 - cut * step(p.y, 0.0));\n"
            + "}\n";

        private const string FlameCode = "shader_type canvas_item; render_mode unshaded, blend_premul_alpha;\nuniform float t; uniform float fade; uniform float rise; uniform vec4 box; // x from, y from, width, height; 0,0 = his feet, y up\n"
            + Noise
            + "vec4 tongue(vec4 c, float au, float up, float ft, float s, float b, float amp, float f, float lean, float speed, vec3 paint, float s0, float swell, float show) {\n"
            + " float q = up - au * lean - ft * speed; float n = pow(clamp((noise(vec2(q * f + s + s0, au * f * 1.2 + s0 + 20.0)) - 0.18) / 0.64, 0.0, 1.0), 1.5); float n2 = noise(vec2(q * f * 2.9 + s + s0 + 9.0, au * f * 2.6 + s0 + 60.0));\n"
            + " float m = smoothstep(-2.0, 4.0, (b - amp * 0.45 + amp * n + amp * 0.30 * (n2 - 0.5)) * swell - au) * show; return vec4(c.rgb * (1.0 - m) + paint * m, c.a * (1.0 - m) + m);\n"
            + "}\n"
            + "void fragment() {\n"
            + " float u = box.x + UV.x * box.z; float up = box.y + (1.0 - UV.y) * box.w; float s = u < 0.0 ? 37.0 : 0.0; float top = 1400.0 * rise;\n"
            + " float au = abs(u + 22.0 * (noise(vec2(up * 0.006 - t * 5.0 + 20.0, 9.0)) - 0.5) * smoothstep(0.0, 200.0, up));\n"
            + " float show = smoothstep(-3.0, 4.0, up + 16.0 * sqrt(clamp(1.0 - (u / 420.0) * (u / 420.0), 0.0, 1.0)));\n"
            + " if (rise < 0.999) { show *= 1.0 - smoothstep(-90.0, 0.0, up - top + 120.0 * (noise(vec2(u * 0.02 + 5.0, t * 14.0)) - 0.5)); }\n"
            + " float swell = 1.0 + 0.5 * exp(-max(up, 0.0) / 80.0); float cur = noise(vec2(u * 0.022 + 50.0, up * 0.0012 - t * 2.2 + 20.0)) * 0.6 + noise(vec2(u * 0.06 + 90.0, up * 0.002 - t * 3.0 + 40.0)) * 0.4;\n"
            + " float a0 = (1.0 - smoothstep(120.0, 430.0, au + 90.0 * (cur - 0.5))) * (0.45 + 0.55 * cur) * 0.80 * show; vec4 c = vec4(mix(vec3(0.90, 0.34, 0.03), vec3(1.0, 0.60, 0.12), smoothstep(0.35, 0.75, cur)) * a0, a0);\n"
            + " c = tongue(c, au, up, t, s, 205.0, 150.0, 0.0075, 1.5, 1500.0, vec3(1.0, 0.52, 0.06), 3.0, swell, show);\n"
            + " c = tongue(c, au, up, t, s, 150.0, 120.0, 0.0095, 1.6, 1700.0, vec3(1.0, 0.74, 0.20), 17.0, swell, show);\n"
            + " c = tongue(c, au, up, t, s, 98.0, 85.0, 0.0125, 1.7, 1900.0, vec3(1.0, 0.90, 0.55), 31.0, swell, show);\n"
            + " c = tongue(c, au, up, t, s, 56.0, 50.0, 0.017, 1.8, 2100.0, vec3(1.0, 0.99, 0.90), 47.0, swell, show);\n"
            + " float gl = exp(-max(au - 200.0, 0.0) / 170.0) * 0.42 * show * (1.0 - c.a); float side = smoothstep(0.0, 0.08, UV.x) * smoothstep(0.0, 0.08, 1.0 - UV.x);\n"
            + " COLOR = vec4(c.rgb + gl * vec3(1.0, 0.45, 0.05), clamp(c.a + gl * 0.35, 0.0, 1.0)) * side * fade;\n"
            + "}\n";

        // HAKAI!: Beerus's ball of destruction: finely wrinkled violet with hot pink and white cracks, its rim licking outwards
        private const string DestructionCode = "shader_type canvas_item; render_mode unshaded, blend_premul_alpha;\nuniform float t; uniform float fade; uniform float room; uniform float fine; uniform float px; // fine: how small the wrinkles are\n"
            + Noise
            + "void fragment() {\n"
            + " vec2 p = (UV - 0.5) * 2.0 * room; float d = length(p); vec2 c = p / max(d, 0.001); float z = sqrt(clamp(1.0 - d * d, 0.0, 1.0)); vec2 g = p / (0.55 + 0.45 * z);\n"
            + " float wx = noise(vec2(g.x * 2.2 * fine + t * 1.3 + 20.0, g.y * 2.2 * fine + 40.0)); float wy = noise(vec2(g.x * 2.2 * fine + 60.0, g.y * 2.2 * fine - t * 1.5 + 80.0)); float gx = g.x * 2.9 * fine + wx * 1.5; float gy = g.y * 2.9 * fine + wy * 1.5;\n"
            + " float n1 = 1.0 - abs(2.0 * noise(vec2(gx + 30.0, gy + 30.0 - t * 0.9)) - 1.0); float n2 = 1.0 - abs(2.0 * noise(vec2(gx * 2.1 + 90.0 + t * 1.4, gy * 2.1 + 50.0)) - 1.0); float w = n1 * 0.52 + n2 * 0.48;\n"
            + " float ed = 0.97 + 0.07 * (noise(vec2(c.x * 9.0 + 30.0 + t * 3.0, c.y * 9.0 + 30.0)) - 0.5); float aa = 1.3 * px; float ins = 1.0 - smoothstep(ed - aa, ed + aa, d);\n"
            + " vec3 pale = vec3(1.0, 0.80, 0.96); vec3 glow = vec3(0.70, 0.14, 1.0); vec3 col = mix(vec3(0.11, 0.0, 0.32), vec3(0.33, 0.05, 0.78), smoothstep(0.34, 0.56, w));\n"
            + " col = mix(col, vec3(1.0, 0.13, 0.74), smoothstep(0.56, 0.68, w)); col = mix(col, pale, smoothstep(0.72, 0.82, w)); col = mix(col, vec3(1.0), smoothstep(0.85, 0.93, w)); col = mix(col, pale, smoothstep(0.80, 0.99, d) * 0.75);\n"
            + " float o = max(d - ed, 0.0); float j = floor(t * 12.0); float l = clamp((noise(vec2(c.x * 11.0 + mod(j, 50.0) * 5.3 + 30.0, c.y * 11.0 + 40.0)) - 0.3) / 0.55, 0.0, 1.0);\n"
            + " float lick = pow(clamp(1.0 - o / (0.05 + 0.30 * l * l), 0.0, 1.0), 1.4) * (1.0 - ins); float gl = (exp(-o * 3.2) * 0.85 + pow(clamp(1.0 - d / 3.0, 0.0, 1.0), 1.8) * 0.4) * (1.0 - ins);\n"
            + " COLOR = vec4(col * ins + pale * (lick * 0.9) + glow * gl, clamp(ins * 0.97 + lick * 0.7 + exp(-o * 4.0) * 0.4 * (1.0 - ins), 0.0, 1.0)) * fade;\n"
            + "}\n";

        private static Shader s_ball, s_tail, s_arc, s_ring, s_flames, s_destruction;

        internal static float Win(float t, float a, float b) { return Mathf.Clamp((t - a) / (b - a), 0f, 1f); }
        internal static float Out(float x) { x = Mathf.Clamp(x, 0f, 1f); return 1f - (1f - x) * (1f - x); }

        private static Sprite2D New(Node parent, string name, ref Shader shader, string code, Vector3[] c)
        {
            if (shader == null || !GodotObject.IsInstanceValid(shader)) { shader = new Shader(); shader.Code = code; }
            ShaderMaterial m = new ShaderMaterial(); m.Shader = shader;
            m.SetShaderParameter("fade", 0f);
            if (c != null) { m.SetShaderParameter("glow", c[0]); m.SetShaderParameter("pale", c[1]); }
            Sprite2D s = VegetaChargeOrb.Make(name, m);
            s.ZIndex = 0;
            if (parent != null) { parent.AddChild(s); }
            return s;
        }

        // every piece starts unseen; <parent> null: the caller puts it in the scene
        internal static Sprite2D Ball(Node parent, Vector3[] c)
        {
            Sprite2D s = New(parent, "VegetaKiMoveBall", ref s_ball, BallCode, c);
            ((ShaderMaterial)s.Material).SetShaderParameter("room", VegetaKiBall.Room);
            return s;
        }
        internal static Sprite2D Tail(Node parent, Vector3[] c) { return New(parent, "VegetaKiMoveTail", ref s_tail, TailCode, c); }
        internal static Sprite2D Arc(Node parent, Vector3[] c) { return New(parent, "VegetaKiMoveArc", ref s_arc, ArcCode, c); }
        internal static Sprite2D Ring(Node parent, Vector3[] c) { return New(parent, "VegetaKiMoveRing", ref s_ring, RingCode, c); }
        internal static Sprite2D Flames(Node parent) { return New(parent, "VegetaKiMoveFlames", ref s_flames, FlameCode, null); }

        internal static Sprite2D Destruction(Node parent) { return New(parent, "VegetaKiMoveDestruction", ref s_destruction, DestructionCode, null); }

        internal static void Hide(Sprite2D s) { if (s != null && GodotObject.IsInstanceValid(s)) { s.Visible = false; } }

        private static ShaderMaterial Ready(Sprite2D s, bool on)
        {
            if (s == null || !GodotObject.IsInstanceValid(s) || !s.IsInsideTree()) { return null; }
            s.Visible = on;
            return on ? s.Material as ShaderMaterial : null;
        }

        // a ball of radius <unit>; <hole>: 0 whole .. 1.5 burnt away
        internal static void SetBall(Sprite2D s, Vector2 at, float unit, float t, float hole = 0f, float fade = 1f)
        {
            ShaderMaterial m = Ready(s, unit > 0.5f && fade > 0.01f);
            if (m == null) { return; }
            s.GlobalTransform = new Transform2D(0f, Vector2.One * (unit * VegetaKiBall.Room * 2f / 4f), 0f, at);
            m.SetShaderParameter("t", t); m.SetShaderParameter("hole", hole); m.SetShaderParameter("fade", fade);
        }

        internal static void SetDestruction(Sprite2D s, Vector2 at, float unit, float t)
        {
            ShaderMaterial m = Ready(s, unit > 0.5f);
            if (m == null) { return; }
            const float room = 3.4f;
            s.GlobalTransform = new Transform2D(0f, Vector2.One * (unit * room * 2f / 4f), 0f, at);
            m.SetShaderParameter("t", t); m.SetShaderParameter("fade", 1f); m.SetShaderParameter("room", room);
            m.SetShaderParameter("fine", Mathf.Clamp(unit / 62.5f, 1.1f, 3.4f)); m.SetShaderParameter("px", 1f / Mathf.Max(unit, 1f));
        }

        // the ball lands: it swells and burns away from the inside. <u> seconds after the hit, <life> long
        internal static void SetBurst(Sprite2D s, Vector2 at, float unit, float u, float life, float t)
        {
            float p = u / life;
            if (p < 0f || p >= 1f) { Hide(s); return; }
            SetBall(s, at, unit * (0.45f + 0.55f * Out(p / 0.45f)), t, Mathf.Max(0f, (p - 0.30f) / 0.70f) * 1.5f, 1f - Win(p, 0.8f, 1f));
        }

        // the tail of a ball at <at> that came from <from>, at most <reach> ball radii long
        internal static void SetTail(Sprite2D s, Vector2 from, Vector2 at, float unit, float t, float reach, float fade = 1f, bool tip = false)
        {
            Vector2 way = at - from;
            float len = Mathf.Min(reach, way.Length() / Mathf.Max(unit, 1f));
            ShaderMaterial m = Ready(s, len > 0.05f && fade > 0.01f);
            if (m == null) { return; }
            Vector2 dir = way.Normalized(), down = new Vector2(-dir.Y, dir.X);
            s.GlobalTransform = new Transform2D(dir * (len * unit / 4f), down * (Tall * 2f * unit / 4f), at - dir * (len * unit * 0.5f));
            m.SetShaderParameter("t", t); m.SetShaderParameter("len", len); m.SetShaderParameter("tall", Tall); m.SetShaderParameter("px", 1f / Mathf.Max(unit, 1f));
            m.SetShaderParameter("tip", tip ? 1f : 0f); m.SetShaderParameter("fade", fade);
        }

        // where a ball on the curved way is, <e> 0..1; <bow>: how far the way swings out to the side
        internal static Vector2 OnArc(Vector2 from, Vector2 to, float bow, float e)
        {
            Vector2 dir = (to - from).Normalized();
            return from.Lerp(to, e) + new Vector2(-dir.Y, dir.X) * (bow * 4f * e * (1f - e));
        }

        internal static void SetArc(Sprite2D s, Vector2 from, Vector2 to, float bow, float e, float unit, float t, float tail, float fade)
        {
            float way = from.DistanceTo(to) / Mathf.Max(unit, 1f);
            ShaderMaterial m = Ready(s, way > 0.5f && tail > 0.05f && e > 0.001f && fade > 0.01f);
            if (m == null) { return; }
            Vector2 dir = (to - from).Normalized(), down = new Vector2(-dir.Y, dir.X);
            float side = bow / Mathf.Max(unit, 1f), wide = Mathf.Abs(side) + 5f;
            s.GlobalTransform = new Transform2D(dir * ((way + 4f) * unit / 4f), down * (wide * 2f * unit / 4f), (from + to) * 0.5f);
            m.SetShaderParameter("t", t); m.SetShaderParameter("way", way); m.SetShaderParameter("bow", side); m.SetShaderParameter("at", e); m.SetShaderParameter("tail", tail);
            m.SetShaderParameter("wide", wide); m.SetShaderParameter("px", 1f / Mathf.Max(unit, 1f)); m.SetShaderParameter("fade", fade);
        }

        // a ring, <radius> wide and high
        internal static void SetRing(Sprite2D s, Vector2 at, Vector2 radius, float t, float fade, float width = 1f)
        {
            ShaderMaterial m = Ready(s, fade > 0.01f && radius.X > 1f && radius.Y > 1f);
            if (m == null) { return; }
            s.GlobalTransform = new Transform2D(0f, radius * (3f / 4f), 0f, at);
            m.SetShaderParameter("t", t); m.SetShaderParameter("width", width); m.SetShaderParameter("fade", fade);
        }

        // the flames on <foot>, 1400 high when risen
        internal static void SetFlames(Sprite2D s, Vector2 foot, float t, float rise, float fade)
        {
            ShaderMaterial m = Ready(s, fade > 0.01f && rise > 0.01f);
            if (m == null) { return; }
            const float left = -760f, low = -40f, wide = 1520f, high = 1440f;
            s.GlobalTransform = new Transform2D(0f, new Vector2(wide / 4f, high / 4f), 0f, foot + new Vector2(left + wide * 0.5f, -(low + high * 0.5f)));
            m.SetShaderParameter("box", new Vector4(left, low, wide, high)); m.SetShaderParameter("t", t); m.SetShaderParameter("rise", rise); m.SetShaderParameter("fade", fade);
        }

        // thin pointed bits of ki thrown out of a hit
        internal sealed class Sparks
        {
            private readonly Node2D _root = new Node2D();
            private readonly Polygon2D[] _pale, _halo;
            private readonly float _slow, _fast, _fall, _life, _wide, _long;
            private readonly int _seed;
            private static readonly Vector2[] Shape = { new Vector2(1f, 0f), new Vector2(0.75f, 1f), new Vector2(0f, 0f), new Vector2(0.75f, -1f) };
            private static CanvasItemMaterial s_add;

            internal Sparks(Node parent, Vector3[] c, int count, float slow, float fast, float fall, float life, int seed, float wide = 6.5f, float len = 0.06f)
            {
                _slow = slow; _fast = fast; _fall = fall; _life = life; _seed = seed; _wide = wide; _long = len;
                _pale = new Polygon2D[count]; _halo = new Polygon2D[count];
                if (s_add == null || !GodotObject.IsInstanceValid(s_add)) { s_add = new CanvasItemMaterial(); s_add.BlendMode = CanvasItemMaterial.BlendModeEnum.Add; }
                _root.Name = "VegetaKiSparks";
                for (int i = 0; i < count; i++)
                {
                    _halo[i] = Piece(new Color(c[0].X, c[0].Y, c[0].Z, 0.45f)); _halo[i].Material = s_add;
                    _pale[i] = Piece(new Color(0.6f + 0.4f * c[1].X, 0.6f + 0.4f * c[1].Y, 0.6f + 0.4f * c[1].Z));
                }
                if (parent != null) { parent.AddChild(_root); }
            }

            internal Node2D Root { get { return _root; } }

            private Polygon2D Piece(Color c)
            {
                Polygon2D p = new Polygon2D(); p.Polygon = Shape; p.Color = c; p.Visible = false; _root.AddChild(p);
                return p;
            }

            private float Rnd(int i, int k) { float r = Mathf.Sin(i * 12.9898f + (_seed + k) * 78.233f) * 43758.5453f; return r - Mathf.Floor(r); }

            private Vector2 Way(float an, float v, float s) { float go = v * s * (1f - 0.35f * s / _life); return new Vector2(Mathf.Cos(an) * go, Mathf.Sin(an) * go + _fall * s * s); }

            // <u> seconds after the hit
            internal void Set(Vector2 at, float u)
            {
                if (!GodotObject.IsInstanceValid(_root) || !_root.IsInsideTree()) { return; }
                for (int i = 0; i < _pale.Length; i++)
                {
                    float life = _life * (0.6f + 0.4f * Rnd(i, 2));
                    bool on = u >= 0f && u < life;
                    _pale[i].Visible = on; _halo[i].Visible = on;
                    if (!on) { continue; }
                    float an = Mathf.Tau * (i + 0.7f * Rnd(i, 0)) / _pale.Length, v = _slow + (_fast - _slow) * Rnd(i, 1);
                    Vector2 head = Way(an, v, u), tail = Way(an, v, Mathf.Max(0f, u - _long - _long * Rnd(i, 9))), along = head - tail;
                    if (along.LengthSquared() < 0.01f) { along = new Vector2(Mathf.Cos(an), Mathf.Sin(an)) * 0.1f; }
                    Vector2 across = new Vector2(-along.Y, along.X).Normalized() * (_wide * Mathf.Sqrt(1f - u / life));
                    _pale[i].GlobalTransform = new Transform2D(along, across, at + tail);
                    _halo[i].GlobalTransform = new Transform2D(along * 1.15f, across * 2.2f, at + tail - along * 0.07f);
                }
            }
        }

        // ragged glowing bits that lift off and shrink away (what is left after HAKAI!)
        internal sealed class Dust
        {
            private readonly Node2D _root = new Node2D();
            private readonly Polygon2D[] _bit;
            private readonly Sprite2D[] _halo;
            private readonly float _wide, _life;
            private readonly int _seed;

            internal Dust(Node parent, Vector3 c, int count, float wide, float life, int seed)
            {
                _wide = wide; _life = life; _seed = seed; _bit = new Polygon2D[count]; _halo = new Sprite2D[count];
                _root.Name = "VegetaKiDust";
                Texture2D glow = VegetaCombatPresentation.CreateRadialGlowTexture(32, new Color(c.X, c.Y, c.Z, 0.5f), new Color(c.X, c.Y, c.Z, 0.12f)) as Texture2D;
                Material add = VegetaCombatPresentation.CreateAdditiveMaterial() as Material;
                for (int i = 0; i < count; i++)
                {
                    Sprite2D h = new Sprite2D(); h.Texture = glow; h.Material = add; h.Visible = false; _root.AddChild(h); _halo[i] = h;
                    Vector2[] shape = new Vector2[5];
                    for (int j = 0; j < 5; j++) { float an = j * 1.2566f; shape[j] = new Vector2(Mathf.Cos(an), Mathf.Sin(an)) * (0.55f + 0.7f * Rnd(i, j + 20)); }
                    Polygon2D p = new Polygon2D(); p.Polygon = shape; p.Color = new Color(c.X * 0.35f + 0.65f, c.Y * 0.35f + 0.52f, c.Z * 0.35f + 0.65f); p.Visible = false; _root.AddChild(p); _bit[i] = p;
                }
                parent.AddChild(_root);
            }

            private float Rnd(int i, int k) { float r = Mathf.Sin(i * 12.9898f + (_seed + k) * 78.233f) * 43758.5453f; return r - Mathf.Floor(r); }

            // <u> seconds after the first bits lift off
            internal void Set(Vector2 at, float u)
            {
                if (!GodotObject.IsInstanceValid(_root) || !_root.IsInsideTree()) { return; }
                for (int i = 0; i < _bit.Length; i++)
                {
                    float s = u - _life * 0.45f * Rnd(i, 0), life = _life * (0.35f + 0.3f * Rnd(i, 1));
                    bool on = s > 0f && s < life;
                    _bit[i].Visible = on; _halo[i].Visible = on;
                    if (!on) { continue; }
                    float size = (3f + 8f * Rnd(i, 5) * Rnd(i, 5)) * Mathf.Pow(1f - s / life, 0.7f);
                    Vector2 spot = at + new Vector2((Rnd(i, 2) - 0.5f) * _wide * 2f + 60f * s + 40f * Mathf.Sin(s * 7f + i), (Rnd(i, 3) - 0.5f) * _wide * 1.1f - (150f + 330f * Rnd(i, 4)) * s);
                    _bit[i].GlobalTransform = new Transform2D(i + s * 5f, Vector2.One * size, 0f, spot);
                    _halo[i].GlobalTransform = new Transform2D(0f, Vector2.One * (size * 5f / 32f), 0f, spot);
                }
            }
        }
    }
}
