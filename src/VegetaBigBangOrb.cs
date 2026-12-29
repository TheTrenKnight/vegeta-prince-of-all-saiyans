using System;
using Godot;

namespace VegetaMod.VegetaCode.Presentation
{
    public static class VegetaBigBangOrb
    {
        private const float Radius = 118f;            // the ball's radius when full, in screen units, before BigBangScale (1.6x = 189, the picture's ball)
        private const float Flight = 0.5f, TailLength = 5.6f, TailHalf = 1.35f;   // the tail's length and half height; in ball radii
        internal const float Blast = 0.42f;           // how long the blast lasts after the flight

        // the blue ball of Vegito Blue's God Final Kamehameha
        internal static ShaderMaterial Blue() { return VegetaChargeOrb.Paint(VegetaKiBall.Blue, 1f); }

        private const string Noise =
            "float h2(vec2 p) { return fract(sin(p.x * 12.9898 + p.y * 78.233) * 43758.5453); }\n"
            + VegetaKiMoves.Corner
            + "float noise(vec2 p) { vec2 i = floor(p); vec2 f = p - i; f = f * f * (3.0 - 2.0 * f);\n"
            + " return mix(mix(hc(i), hc(i + vec2(1.0, 0.0)), f.x), mix(hc(i + vec2(0.0, 1.0)), hc(i + vec2(1.0, 1.0)), f.x), f.y); }\n"
            + "float jag(float x, float s) { float i = floor(x); return mix(hc(vec2(i, s)), hc(vec2(i + 1.0, s)), x - i); }\n"
            + "const vec3 BLUE = vec3(0.04, 0.30, 1.0); const vec3 CYAN = vec3(0.10, 0.74, 1.0); const vec3 PALE = vec3(0.66, 0.96, 1.0); const vec3 DEEP = vec3(0.02, 0.16, 0.78);\n";

        private const string BallCode =
            "shader_type canvas_item; render_mode unshaded, blend_premul_alpha;\n"
            + "uniform float t; uniform float room; uniform float px; uniform float hole; uniform float fade; // in ball radii; hole: how far the blast has burnt away\n"
            + Noise + VegetaKiBall.Look
            + "void fragment() {\n"
            + " vec2 P = (UV - 0.5) * 2.0 * room; float d = length(P); float an = atan(P.y, P.x) / 6.2831853;\n"
            + " vec4 k4 = ki(P, t, vec3(0.10, 0.58, 1.0), vec3(0.70, 0.93, 1.0), 0.8, room); float gone = 0.0;\n"
            + " if (hole > 0.0) { float hn = 0.55 * noise(vec2(P.x * 2.6 + 30.0, P.y * 2.6 - t * 3.0 + 50.0)) + 0.45 * noise(vec2(P.x * 6.0 + 9.0, P.y * 6.0 + t * 4.0 + 70.0)); float hv = d * 0.72 + hn * 0.55 - hole;\n"
            + "  gone = 1.0 - smoothstep(-0.10, 0.0, hv); k4.rgb = mix(k4.rgb, vec3(0.35, 0.88, 1.0) * k4.a, (1.0 - smoothstep(0.0, 0.16, hv)) * (1.0 - smoothstep(0.95, 1.06, d))); k4 *= 1.0 - gone; }\n"
            + " float L = 0.0; float G = 0.0; float T = floor(t * 15.0);\n"
            + " for (int i = 0; i < 5; i++) {\n"
            + "  float sd = T * 7.0 + float(i) * 3.0; if (h2(vec2(sd, 8.1)) <= 0.25) { continue; }\n"
            + "  float hw = 0.06 + 0.09 * h2(vec2(sd, 5.3)); float da = fract(an - h2(vec2(sd, 1.7)) + 1.5) - 0.5; float k = abs(da) / hw; if (k >= 1.0) { continue; }\n"
            + "  float win = 1.0 - smoothstep(0.75, 1.0, k); float ro = 1.05 + 0.16 * h2(vec2(sd, 2.9)) + 0.20 * (jag(an * 34.0 + 50.0, sd) - 0.5) + 0.09 * (jag(an * 90.0 + 90.0, sd + 1.0) - 0.5) + 0.16 * k * k;\n"
            + "  float e = abs(d - ro); float wd = 0.020 * (1.0 - k * 0.7); L = max(L, (1.0 - smoothstep(wd - px * 0.6, wd + px * 0.9, e)) * win); G = max(G, exp(-e * 16.0) * win * 0.65);\n"
            + " }\n"
            + " float al = clamp(k4.a + L * (1.0 - k4.a), 0.0, 1.0);\n"
            + " COLOR = vec4(k4.rgb * (1.0 - L) + vec3(0.93, 1.0, 1.0) * L + G * CYAN * (1.0 - al), al) * fade;\n"
            + "}\n";

        private const string TailCode =
            "shader_type canvas_item; render_mode unshaded, blend_premul_alpha;\n"
            + "uniform float t; uniform float len; uniform float tall; uniform float px; uniform float fade; // len, tall: the square's length and half height in ball radii\n"
            + Noise
            + "void fragment() {\n"
            + " float k = 1.0 - UV.x; float x = k * len; float y = (UV.y - 0.5) * 2.0 * tall; float ay = abs(y);\n"
            + " float e = max(pow(max(1.0 - k, 0.0), 0.42) * (0.90 + 0.24 * (noise(vec2(x * 1.6 - t * 12.0 + 60.0, y > 0.0 ? 3.5 : 9.5)) - 0.5) * min(k * 5.0, 1.0)), 0.001); float u = ay / e; float aa = 1.3 * px / e;\n"
            + " float re = 0.42 + 0.80 * (0.6 * noise(vec2(y * 4.5 + 30.0, t * 6.0 + 5.0)) + 0.4 * noise(vec2(y * 12.0 + 70.0, t * 10.0 + 9.0))); float body = (1.0 - smoothstep(1.0 - aa, 1.0 + aa, u)) * (1.0 - smoothstep(re - 0.10, re, k * (1.0 + 0.25 * u)));\n"
            + " float st = noise(vec2(x * 0.55 - t * 8.0 + 60.0, y * 8.0 + 40.0)); float fine = noise(vec2(x * 0.4 - t * 10.0 + 60.0, y * 21.0 + 40.0)); float m = u * 0.75 + k * 1.05 + (st - 0.5) * 0.75;\n"
            + " vec3 col = mix(BLUE, CYAN, 1.0 - smoothstep(0.78, 0.90, m)); col = mix(col, PALE, 1.0 - smoothstep(0.50, 0.60, m)); col = mix(col, vec3(1.0), 1.0 - smoothstep(0.34, 0.42, m));\n"
            + " col = mix(col, DEEP, smoothstep(0.70, 0.76, fine) * smoothstep(0.08, 0.2, k) * smoothstep(0.25, 0.5, m) * 0.8);\n"
            + " float row = floor(y * 17.0 + 40.0); float a = fract(t * 2.6 + h2(vec2(row, 3.0))) * 1.25 * len - 0.2 * len; float ln = 0.25 + 0.45 * h2(vec2(row, 5.0));\n"
            + " float sp = (1.0 - smoothstep(0.05, 0.11, abs(fract(y * 17.0 + 40.0) - 0.5))) * smoothstep(a, a + ln * 0.3, x) * (1.0 - smoothstep(a + ln * 0.5, a + ln, x)) * step(0.4, h2(vec2(row, 9.0))) * (1.0 - smoothstep(0.92, 1.0, ay / tall));\n"
            + " float gl = exp(-max(u - 1.0, 0.0) * 4.0) * 0.30 * (1.0 - smoothstep(0.35, 0.9, k)) * (1.0 - smoothstep(0.7, 1.0, ay / tall)); float al = body * (1.0 - smoothstep(0.62, 1.0, k) * 0.8); float al2 = clamp(al + sp * (1.0 - al), 0.0, 1.0);\n"
            + " COLOR = vec4(col * al * (1.0 - sp) + vec3(0.9, 0.98, 1.0) * sp + (BLUE + CYAN) * 0.5 * gl * (1.0 - al2), al2) * fade;\n"
            + "}\n";
        private static Shader s_ball, s_tail;
        private static ImageTexture s_dot;

        private static float Ease(float a, float b, float v) { return Mathf.SmoothStep(0f, 1f, Mathf.Clamp((v - a) / (b - a), 0f, 1f)); }

        // put the ball and its tail on <holder>, which flies for Flight seconds and stands still for the blast
        public static void Ride(Node2D holder, Color? tint)
        {
            float full = VegetaBigBangScale.BigBangScale(Radius, tint);
            if (s_ball == null || !GodotObject.IsInstanceValid(s_ball)) { s_ball = new Shader(); s_ball.Code = BallCode; }
            if (s_tail == null || !GodotObject.IsInstanceValid(s_tail)) { s_tail = new Shader(); s_tail.Code = TailCode; }
            if (s_dot == null || !GodotObject.IsInstanceValid(s_dot)) { Image im = Image.CreateEmpty(4, 4, false, Image.Format.Rgba8); im.Fill(Colors.White); s_dot = ImageTexture.CreateFromImage(im); }
            ShaderMaterial m = new ShaderMaterial(), mt = new ShaderMaterial(); m.Shader = s_ball; mt.Shader = s_tail;
            m.SetShaderParameter("room", VegetaKiBall.Room); mt.SetShaderParameter("tall", TailHalf);
            Sprite2D tail = Square("VegetaBigBangTail", mt, 0), ball = Square("VegetaBigBangOrb", m, 1);
            holder.AddChild(tail);
            holder.AddChild(ball);
            Vector2 hand = holder.GlobalPosition;
            float length = Flight + Blast;
            Tween tw = ball.CreateTween();
            tw.TweenMethod(Callable.From<float>(delegate (float t)
            {
                if (!GodotObject.IsInstanceValid(ball) || !GodotObject.IsInstanceValid(tail) || !GodotObject.IsInstanceValid(holder)) { return; }
                Vector2 at = holder.GlobalPosition, way = at - hand;
                float k = Mathf.Clamp(t / Flight, 0f, 1f), unit = full * (0.35f + 0.65f * (1f - Mathf.Pow(1f - k, 3f))), b = Mathf.Clamp((t - Flight) / Blast, 0f, 1f);
                bool blast = t > Flight;
                // the tail grows out as he lets go, never back over him; its right end is the ball's middle; gone in the first half of the blast
                float len = Mathf.Min(TailLength * Mathf.Clamp((t - 0.03f) / 0.3f, 0f, 1f), way.Length() / Mathf.Max(unit, 1f)), ends = 1f - Mathf.Clamp(b * 2f, 0f, 1f);
                tail.Visible = len > 0.05f && ends > 0f;
                if (tail.Visible)
                {
                    Vector2 dir = way.Normalized(), down = new Vector2(-dir.Y, dir.X);
                    tail.GlobalTransform = new Transform2D(dir * (len * unit / 4f), down * (TailHalf * 2f * unit / 4f), at - dir * (len * unit * 0.5f));
                    mt.SetShaderParameter("t", t); mt.SetShaderParameter("len", len); mt.SetShaderParameter("px", 1f / Mathf.Max(unit, 1f)); mt.SetShaderParameter("fade", ends);
                }
                float size = blast ? full * (1f + 0.85f * (1f - Mathf.Pow(1f - Mathf.Min(1f, b / 0.6f), 3f))) : unit * (1f + 0.02f * Mathf.Sin(t * 46f));
                ball.Visible = true;
                ball.GlobalTransform = new Transform2D(way.LengthSquared() < 1f ? 0f : way.Angle(), Vector2.One * (size * VegetaKiBall.Room * 2f / 4f), 0f, at);
                m.SetShaderParameter("t", t); m.SetShaderParameter("px", 1f / Mathf.Max(size, 1f));
                m.SetShaderParameter("hole", blast ? Mathf.Max(0f, (b - 0.32f) / 0.68f) * 1.35f : 0f); m.SetShaderParameter("fade", 1f - Ease(0.75f, 1f, b));
            }), 0f, length, length);
        }

        private static Sprite2D Square(string name, ShaderMaterial m, int z)
        {
            Sprite2D s = new Sprite2D(); s.Name = name; s.Texture = s_dot; s.Material = m; s.ZIndex = z; s.Visible = false;
            return s;
        }
    }
}
