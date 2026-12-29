namespace VegetaMod.VegetaCode.Presentation
{
    internal static class VegetaKiAuraShader
    {
        private const string Shared = "shader_type canvas_item; render_mode unshaded, blend_premul_alpha;\n"
            + "uniform float t; uniform float fade; uniform vec4 view; uniform vec3 pt[30]; uniform float per; uniform float half_w; uniform float out_e; uniform float big; uniform vec4 pa; uniform vec4 pb; uniform vec4 pc;\n"
            + "uniform float join = 0.0; uniform vec3 c0; uniform vec3 c1; uniform vec3 c2; uniform vec4 pic; uniform sampler2D body : filter_linear, repeat_disable;\n"
            + VegetaKiMoves.Noise
            + VegetaAuraMates.Code
            + "float h1(float i, float k) { return fract(sin(i * 127.1 + k * 311.7) * 43758.5453); }\n"
            + "float him(vec2 q) { vec2 u = (q - pic.xy) / pic.zw + 0.5; return texture(body, clamp(u, vec2(0.0), vec2(1.0))).a * step(abs(u.x - 0.5), 0.5) * step(abs(u.y - 0.5), 0.5); }\n"
            + "float horn(float gap, float amp, float sp, float j, float s, float dd, float sd) {\n"
            + " float g = gap * (0.80 + 0.22 * big); float u = (s * per - dd * (0.95 - 0.75 * smoothstep(0.72, 0.97, s))) / g - t * sp * 1.5 + sd * (7.37 + j); float c = floor(u); float x = u - c;\n"
            + " float r = h1(c + j * 31.0, 3.0 + sd * 2.0); float m = 0.50 + 0.16 * h1(c, 5.0 + j); float w = clamp(min(x / m, (1.0 - x) / (1.0 - m)), 0.0, 1.0);\n"
            + " return pow(w, 1.25 + 0.45 * big) * (0.45 + 0.55 * r) * amp;\n"
            + "}\n"
            + "float crown(float px, float j, float x0, float w0, float hh, float ln) {\n"
            + " float fl = 0.80 + 0.34 * (noise(vec2(t * 5.0 + j * 3.3 + 10.0, j * 7.7 + 10.0)) - 0.5); float z = clamp(1.0 - abs(px - x0 * (0.8 + ln / 90.0) - sin(t * 4.0 + j) * 1.5) / (w0 * (0.75 + ln / 70.0)), 0.0, 1.0);\n"
            + " return pow(z, 1.5) * hh * fl * ln * 1.12;\n"
            + "}\n";

        private const string Start = "void fragment() {\n vec2 p = view.xy + UV * view.zw;\n";
        private const string Main = " vec2 q = vec2(abs(p.x), -p.y); float d2 = 1000000000.0; float s = 0.0; float all = 0.0; float ins = 0.0;\n"
            + " for (int i = 0; i < 29; i++) { vec2 e = pt[i + 1].xy - pt[i].xy; vec2 w = q - pt[i].xy; float h = clamp(dot(w, e) / max(dot(e, e), 0.0001), 0.0, 1.0); vec2 b = w - e * h; float l = dot(b, b); float n = exp(-sqrt(l) / 9.0); s += mix(pt[i].z, pt[i + 1].z, h) * n; all += n; d2 = min(d2, l);\n"
            + "  ins += step(pt[i].y, q.y) * (1.0 - step(pt[i + 1].y, q.y)) * step(q.x, pt[i].x + e.x * (q.y - pt[i].y) / max(e.y, 0.001)); }\n"
            + " s /= max(all, 0.0000000000000000000000001); float d0 = sqrt(d2) * (1.0 - 2.0 * min(ins, 1.0)) - out_e; float d = d0 - pa.x; float ln = pa.y; float dd = max(d, 0.0); float sd = step(p.x, 0.0);\n"
            + " float o = max(max(horn(84.0, 1.0, 1.05, 0.0, s, dd, sd), horn(47.0, 0.66, 1.5, 1.0, s, dd, sd)), horn(29.0, 0.42, 2.1, 2.0, s, dd, sd)) * ln * (0.26 + 0.74 * smoothstep(0.03, 0.20, s)) * mix(1.0, max(smoothstep(0.0, 24.0, abs(p.x)), smoothstep(0.20, 0.35, s)), join) * (1.0 - smoothstep(0.84, 0.95, s));\n"
            + " float tip = max(max(crown(p.x, 0.0, 0.0, 17.0, 1.0, ln), max(crown(p.x, 1.0, -21.0, 15.0, 0.62, ln), crown(p.x, 2.0, 20.0, 15.0, 0.70, ln))), max(crown(p.x, 3.0, -37.0, 13.0, 0.42, ln), crown(p.x, 4.0, 37.0, 13.0, 0.46, ln)));\n"
            + " float g = max(o, tip * smoothstep(0.78, 0.90, s)) - d; float inn = smoothstep(-1.1, 1.1, g); float fan = p.x / (1.0 + max(0.0, -p.y) / 900.0);\n"
            + " float wv = noise(vec2(fan / 30.0 + 40.0, p.y / 92.0 + t * 2.7 + 20.0)) * 0.6 + noise(vec2(fan / 14.0 + 90.0, p.y / 58.0 + t * 4.2 + 20.0)) * 0.4; float dep = max(-d, 0.0); float m = inn * exp(-pow(dep / (pa.z * (0.55 + 0.95 * wv)), 1.25) * 1.35); vec3 pure = (c0 + c1) * 0.5;\n";

        // behind him: the whole aura, the strokes of ki that shoot up in it and the light round him
        internal const string Back = Shared + VegetaEvilAura.Far + VegetaEvilAura.Code + Start
            + " if (ev_out(p)) { vec4 e = ev_mixed(vec4(0.0), p, 1.0, 999.0, 0, c1); COLOR = e.a + e.r > 0.002 ? e * (fade * beside(p)) : vec4(0.0); } else {\n" + Main
            + " float near = max(-g, 0.0); float gl = exp(-near / (6.0 + ln * 0.18)) * exp(-dd / (14.0 + ln)) * (1.0 - inn) * pb.z; vec3 x = pure * clamp(gl + inn * pb.w, 0.0, 1.0); vec4 c = vec4(x, (x.r + x.g + x.b) / 3.0);\n"
            + " float a = m * pa.w; x = pure * m * 0.36; float k = (x.r + x.g + x.b) / 3.0; c = vec4(pure * a, a) + c * (1.0 - a); c = vec4(x * (1.0 - c.rgb) + c.rgb, k + c.a * (1.0 - k));\n"
            + " a = smoothstep(0.50, 0.74, wv) * pow(m, 0.55) * 0.55 * (0.35 + 0.65 * pb.y); c = vec4(c1 * a, a) + c * (1.0 - a);\n"
            + " a = smoothstep(0.60, 0.86, wv + 0.10 * (pb.y - 0.4)) * pow(m, 0.6) * min(pb.y * 0.80, 1.0); c = vec4(c2 * a, a) + c * (1.0 - a);\n"
            + " a = exp(-max(g, 0.0) / (2.2 + 0.07 * ln)) * inn * pb.x * min(0.50 + 0.35 * pb.y, 1.0); c = vec4(mix(c1, c2, min(0.75 * pb.y, 1.0)) * a, a) + c * (1.0 - a);\n"
            + " float r1 = 0.0; float r2 = 0.0;\n"
            + " for (int i = 0; i < 20; i++) { float f = float(i); float y = t * 1.5 + h1(f, 1.0); float e = floor(y) * 7.0 + f; y = fract(y); float l = 60.0 + 90.0 * h1(e, 4.0); float top = -20.0 - y * 300.0 - h1(e, 3.0) * 60.0; float v = (p.y - top) / l; float w = clamp(min(v / 0.4, (1.0 - v) / 0.6), 0.0, 1.0) * (1.5 + 1.4 * h1(e, 5.0));\n"
            + "  float ax = abs(p.x - (h1(e, 2.0) - 0.5) * 1.5 * half_w); float on = sin(y * 3.14159) * clamp(pc.y - f, 0.0, 1.0) * step(0.001, w); r1 = max(r1, (1.0 - smoothstep(w * 0.5, w + 0.6, ax)) * on); r2 = max(r2, exp(-ax / 4.0) * on * smoothstep(0.0, 0.8, w)); }\n"
            + " float ma = (1.0 - smoothstep(-10.0, 4.0, d0)) * 0.80; a = r1 * ma; c = vec4((c2 * 0.35 + 0.65) * a, a) + c * (1.0 - a); c.rgb += c1 * r2 * (1.0 - r1) * ma * 0.75 * (1.0 - c.a);\n"
            + " float w1 = 0.0; float w2 = 0.0;\n"
            + " for (int i = 0; i < 12; i++) { float f = float(i) * 0.5236; vec2 e = vec2(cos(f), sin(f)); vec2 b = vec2(cos(f + 0.26), sin(f + 0.26)); w1 += him(p + e * 5.0) * 0.40 + him(p + b * 10.0) * 0.36 + him(p + e * 17.0) * 0.24; w2 += him(p + b * 1.8) * 0.5 + him(p + e * 3.8) * 0.5; }\n"
            + " x = c1 * clamp(w1 / 12.0 * pc.x * 0.75, 0.0, 1.0); k = (x.r + x.g + x.b) / 3.0; c = vec4(x * (1.0 - c.rgb) + c.rgb, k + c.a * (1.0 - k)); a = clamp(w2 / 12.0 * pc.x * 0.75, 0.0, 1.0); c = vec4(c2 * a, a) + c * (1.0 - a);\n"
            + " c = ev_mixed(c, p, s, d0, 0, c1); COLOR = c * (fade * beside(p)); }\n"
            + "}\n";

        // before him: only the low rim at his feet
        internal const string Front = Shared + "uniform float evil = 0.0;\n" + Start + Main
            + " float a = m * pa.w * smoothstep(pc.z - 26.0, pc.z + 4.0, p.y) * 0.5; COLOR = vec4(mix(pure * 0.5 + c2 * 0.5, vec3(0.80, 0.05, 0.05), smoothstep(0.0, 0.5, evil) * 0.85), 1.0) * (a * fade * (1.0 - 0.75 * smoothstep(0.3, 0.9, evil)));\n"
            + "}\n";
    }
}
