using System;
using Godot;

namespace VegetaMod.VegetaCode.Presentation
{
    public static class VegetaMeteorKi
    {
        private const string Noise =
            "float h2(vec2 p) { return fract(sin(p.x * 12.9898 + p.y * 78.233) * 43758.5453); }\n"
            + VegetaKiMoves.Corner
            + "float noise(vec2 p) { vec2 i = floor(p); vec2 f = p - i; f = f * f * (3.0 - 2.0 * f);\n"
            + " return mix(mix(hc(i), hc(i + vec2(1.0, 0.0)), f.x), mix(hc(i + vec2(0.0, 1.0)), hc(i + vec2(1.0, 1.0)), f.x), f.y); }\n";
        private const string Head = "shader_type canvas_item; render_mode unshaded, blend_premul_alpha;\nuniform float t; uniform float fade;\nuniform vec4 box; // x from, y from, width, height in screen units; 0,0 = the middle of the move, y up\n";
        private const string Place = " float x = box.x + UV.x * box.z; float up = box.y + (1.0 - UV.y) * box.w;\n";

        private const string PillarCode = Head + "uniform float rise; uniform float reach;\n" + Noise
            + "void fragment() {\n" + Place
            + " float hw = 560.0 * (1.0 + 0.02 * sin(t * 40.0)) * (0.35 + 0.65 * rise); float half_w = hw * (1.0 + 0.18 * clamp(up / 1000.0, 0.0, 1.2));\n"
            + " float u = x / half_w; float au = abs(u); float q = up - t * 3000.0;\n"
            // long brush strokes that race up, the big white tongues and their torn edges
            + " float v = 0.50 * noise(vec2(u * 4.2 + 20.0, q * 0.0021 + 40.0)) + 0.32 * noise(vec2(u * 11.0 + 50.0, q * 0.0036 + 9.0)) + 0.18 * noise(vec2(u * 31.0 + 80.0, q * 0.0030 + 70.0));\n"
            + " v += 0.30 * (noise(vec2(u * 3.1 + 7.0, q * 0.0046 + 15.0)) - 0.5) + 0.05 * (noise(vec2(u * 46.0 + 5.0, q * 0.010 + 33.0)) - 0.5);\n"
            + " v += 0.13 * pow(clamp(1.0 - au, 0.0, 1.0), 1.2) - 0.10 * smoothstep(0.55, 1.0, au) + 0.22 * exp(-max(up, 0.0) / 130.0);\n"
            + " vec3 c = mix(vec3(0.03, 0.20, 0.98), vec3(0.08, 0.68, 1.0), smoothstep(0.40, 0.52, v)); c = mix(c, vec3(0.62, 0.95, 1.0), smoothstep(0.615, 0.650, v)); c = mix(c, vec3(1.0), smoothstep(0.690, 0.706, v));\n"
            + " c *= 1.0 - 0.45 * smoothstep(0.70, 0.78, noise(vec2(u * 38.0 + 90.0, q * 0.0016 + 3.0))) * (1.0 - smoothstep(0.55, 0.62, v));\n"                     // thin dark strokes in the blue
            + " c = mix(c, vec3(1.0), 0.9 * smoothstep(0.955, 0.985, noise(vec2(u * 90.0 + 11.0, q * 0.0012 + 60.0)) * 1.12) * step(au, 0.97));\n"                    // hair-thin light lines
            + " float px = 1.2 / half_w; float ends = 1.0;\n"
            + " if (rise < 0.999) { ends = 1.0 - smoothstep(-48.0, 0.0, up - reach * rise + 36.0 * (noise(vec2(u * 9.0 + 3.0, t * 20.0)) - 0.5)); }\n"
            + " ends *= smoothstep(-3.0, 2.0, up + 14.0 * sqrt(clamp(1.0 - u * u, 0.0, 1.0)));\n"
            + " float body = (1.0 - smoothstep(1.0 - px, 1.0 + px, au)) * ends * 0.97;\n"
            + " float e = abs(au - 1.0) * half_w; float line = (1.0 - smoothstep(4.5, 6.5, e)) * ends; float gold = exp(-e * 0.055) * ends;\n"
            + " float away = max(au - 1.0, 0.0) * half_w; float beside = step(1.0, au) * ends; float haze = (exp(-away * 0.0075) * 0.62 + exp(-away * 0.03) * 0.25) * beside;\n"
            + " float row = floor(x / 26.0); float ray = step(0.72, h2(vec2(row, 3.0))) * (1.0 - smoothstep(0.03, 0.07, abs(fract(x / 26.0) - 0.5))) * smoothstep(0.45, 0.8, noise(vec2(row * 3.3, q * 0.0016))) * exp(-away * 0.0032) * beside;\n"
            + " float al = clamp(body + line, 0.0, 1.0);\n"
            + " vec3 lit = c * body * (1.0 - line) + line * (vec3(1.0, 0.80, 0.28) + (1.0 - smoothstep(0.8, 2.2, e)) * vec3(0.0, 0.18, 0.62));\n"
            + " lit += (1.0 - al) * (haze * vec3(0.03, 0.22, 1.0) + ray * vec3(0.28, 0.52, 0.80)) + gold * (1.0 - line) * vec3(0.40, 0.248, 0.02);\n"
            + " float dim = 0.55 * clamp(haze * 1.3, 0.0, 1.0);\n"                                                                                                       // the glow colours what is behind it
            + " float side = smoothstep(0.0, 0.06, UV.x) * smoothstep(0.0, 0.06, 1.0 - UV.x);\n"
            + " COLOR = vec4(lit * fade, 1.0 - (1.0 - al * fade) * (1.0 - dim * fade)) * side;\n"
            + "}\n";

        private const string BlastCode = "shader_type canvas_item; render_mode unshaded, blend_premul_alpha;\nuniform float t; uniform float fade; uniform float room; uniform float hole; // in ball radii; hole: how far it has burnt away\n"
            + Noise + VegetaKiBall.Look
            + "void fragment() { vec2 p = (UV - 0.5) * 2.0 * room; vec4 k4 = ki(p, t, vec3(0.10, 0.58, 1.0), vec3(0.70, 0.93, 1.0), 0.9, room);\n"
            + " if (hole > 0.0) { float d = length(p); float hn = 0.40 * noise(vec2(p.x * 2.6 + 30.0, p.y * 2.6 - t * 3.0 + 50.0)) + 0.32 * noise(vec2(p.x * 6.0 + 29.0, p.y * 6.0 + t * 4.0 + 70.0))\n"
            + "  + 0.18 * noise(vec2(p.x * 13.0 + 69.0, p.y * 13.0 - t * 5.0 + 90.0)) + 0.10 * noise(vec2(p.x * 29.0 + 133.0, p.y * 29.0 + 190.0)); float hv = d * 0.72 + hn * 0.55 - hole;\n"
            + "  float kk = (1.0 - smoothstep(0.0, 0.16, hv)) * (1.0 - smoothstep(0.95, 1.06, d)); k4.rgb = mix(k4.rgb, vec3(0.35, 0.88, 1.0) * k4.a, kk); k4 *= smoothstep(-0.10, 0.0, hv); }\n"
            + " COLOR = k4 * fade; }\n";

        private const string WaveCode = Head + "uniform float gone_out; uniform vec2 far;\n" + Noise
            + "void fragment() {\n" + Place
            + " vec2 w = vec2(x / far.x, up / far.y); float d = length(w); float an = atan(-w.y, -w.x) / 6.2831853 + 0.5; float gone = 1.0 - gone_out;\n"
            + " float n = noise(vec2(an * 60.0, d * 3.0 - t * 9.0 + 60.0)); float wd = 0.10 + 0.16 * n; float e = abs(d - 0.93);\n"
            + " float core = (1.0 - smoothstep(wd * 0.35, wd * 0.5, e)) * pow(gone, 0.6);\n"
            + " float tail = smoothstep(0.35, 0.9, d) * step(d, 0.93) * smoothstep(0.55, 0.75, noise(vec2(an * 90.0 + 7.0, d * 2.0 - t * 6.0 + 60.0))) * gone * 0.7;\n"
            + " float al = clamp(core + tail * 0.6, 0.0, 1.0); float rim = 1.0 - smoothstep(0.8, 1.0, max(abs(UV.x - 0.5), abs(UV.y - 0.5)) * 2.0);\n"
            + " COLOR = vec4(al * vec3(0.9, 0.98, 1.0) + exp(-e * 9.0) * gone * 0.8 * (1.0 - al) * vec3(0.10, 0.50, 1.0), al) * rim * fade;\n"
            + "}\n";

        // the picture's own outline, softened: he stands in the light
        private const string RimCode = "shader_type canvas_item; render_mode unshaded, blend_premul_alpha;\nuniform float fade; uniform vec2 px = vec2(0.00048828125);\n"
            + "void fragment() { float s = texture(TEXTURE, UV).a; float g = 0.0;\n"
            + " for (int i = 0; i < 12; i++) { float a = float(i) * 0.5235988; vec2 d = vec2(cos(a), sin(a)) * px; g += texture(TEXTURE, UV + d * 18.0).a * 1.3 + texture(TEXTURE, UV + d * 42.0).a * 0.8 + texture(TEXTURE, UV + d * 72.0).a * 0.35; }\n"
            + " g = clamp(max(g / 29.4, s) * 1.7, 0.0, 1.0) * fade; COLOR = vec4(vec3(0.85, 0.98, 1.0) * g, g); }\n";

        private static Shader s_pillar, s_blast, s_wave, s_rim;

        private static ShaderMaterial Of(ref Shader shader, string code)
        {
            if (shader == null || !GodotObject.IsInstanceValid(shader)) { shader = new Shader(); shader.Code = code; }
            ShaderMaterial m = new ShaderMaterial(); m.Shader = shader;
            m.SetShaderParameter("fade", 0f);
            return m;
        }

        internal static Sprite2D Pillar() { return VegetaChargeOrb.Make("VegetaMeteorPillar", Of(ref s_pillar, PillarCode)); }
        internal static Sprite2D Wave() { return VegetaChargeOrb.Make("VegetaMeteorWave", Of(ref s_wave, WaveCode)); }
        internal static ShaderMaterial Rim() { return Of(ref s_rim, RimCode); }

        internal static Sprite2D Blast()
        {
            ShaderMaterial m = Of(ref s_blast, BlastCode);
            m.SetShaderParameter("room", VegetaKiBall.Room);
            return VegetaChargeOrb.Make("VegetaMeteorBlast", m);
        }

        private static ShaderMaterial Ready(Sprite2D s, bool on)
        {
            if (s == null || !GodotObject.IsInstanceValid(s)) { return null; }
            s.Visible = on;
            return on ? s.Material as ShaderMaterial : null;
        }

        // lays the sprite's 4 x 4 dot over the square from <left>, <low> to <left + wide>, <low + high> round <at> (y up)
        private static void Lay(Sprite2D s, ShaderMaterial m, Vector2 at, float left, float low, float wide, float high)
        {
            s.GlobalTransform = new Transform2D(0f, new Vector2(wide / 4f, high / 4f), 0f, at + new Vector2(left + wide * 0.5f, -(low + high * 0.5f)));
            m.SetShaderParameter("box", new Vector4(left, low, wide, high));
        }

        // the pillar on <foot>, <reach> units high when it has risen (0..1)
        internal static void SetPillar(Sprite2D s, Vector2 foot, float reach, float t, float rise, float fade)
        {
            ShaderMaterial m = Ready(s, fade > 0.01f);
            if (m == null) { return; }
            Lay(s, m, foot, -1700f, -30f, 3400f, reach + 30f);
            m.SetShaderParameter("t", t); m.SetShaderParameter("rise", rise); m.SetShaderParameter("reach", reach); m.SetShaderParameter("fade", fade);
        }

        internal static void SetBlast(Sprite2D s, Vector2 at, float unit, float t, float hole, float fade)
        {
            ShaderMaterial m = Ready(s, fade > 0.01f);
            if (m == null) { return; }
            s.GlobalTransform = new Transform2D(0f, Vector2.One * (unit * VegetaKiBall.Room * 2f / 4f), 0f, at);
            m.SetShaderParameter("t", t); m.SetShaderParameter("hole", hole); m.SetShaderParameter("fade", fade);
        }

        // the wave, <p> 0..1 of its way out
        internal static void SetWave(Sprite2D s, Vector2 foot, float t, float p)
        {
            ShaderMaterial m = Ready(s, p > 0f && p < 1f);
            if (m == null) { return; }
            float go = 1f - (1f - p) * (1f - p);
            Vector2 far = new Vector2(80f + 1250f * go, 10f + 135f * go);
            Lay(s, m, foot, -far.X * 1.5f, -far.Y * 1.5f, far.X * 3f, far.Y * 3f);
            m.SetShaderParameter("t", t); m.SetShaderParameter("gone_out", p); m.SetShaderParameter("far", far); m.SetShaderParameter("fade", 1f);
        }

        // a piece of rock about <size> units across, with a lighter face
        internal static Polygon2D Rock(int seed, float size)
        {
            Vector2[] edge = new Vector2[6], face = new Vector2[6];
            for (int i = 0; i < 6; i++)
            {
                float r = Mathf.Sin(seed * 12.9898f + i * 78.233f) * 43758.5453f; r -= Mathf.Floor(r);
                edge[i] = new Vector2(Mathf.Cos(i * 1.05f), Mathf.Sin(i * 1.05f)) * (size * (0.6f + 0.6f * r));
                face[i] = edge[i] * 0.5f + new Vector2(-0.14f, -0.18f) * size;
            }
            Polygon2D rock = new Polygon2D(); rock.Color = new Color(0.10f, 0.13f, 0.24f); rock.Polygon = edge; rock.Visible = false;
            Polygon2D top = new Polygon2D(); top.Color = new Color(0.29f, 0.41f, 0.62f); top.Polygon = face; rock.AddChild(top);
            return rock;
        }
    }
}
