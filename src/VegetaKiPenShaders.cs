namespace VegetaMod.VegetaCode.Presentation
{
    internal static class VegetaKiPenShaders
    {
        private const string Head = "shader_type canvas_item; render_mode unshaded, blend_premul_alpha;\nuniform float t; uniform float fade; uniform vec3 glow; uniform vec3 pale;\n";
        private const string Bare = "shader_type canvas_item; render_mode unshaded, blend_premul_alpha;\n";

        // strokes, sparks, stones, lightning: a mesh that brings its own colours
        internal const string Mesh = Bare + "void fragment() { }\n";

        // ki bursting out of a fist or a hand: jagged spikes that jump, a white heart. The square reaches 3.6 radii
        internal const string Flare = Head + "uniform float seed; uniform float px;\n" + VegetaKiMoves.Noise
            + "void fragment() {\n"
            + " vec2 q = (UV - 0.5) * 7.2; float d = length(q); vec2 c = q / max(d, 0.001); float j = floor(t * 15.0) * 3.7 + seed;\n"
            + " float n = pow(clamp((noise(vec2(c.x * 3.4 + 30.0 + j, c.y * 3.4 + 30.0)) - 0.25) / 0.6, 0.0, 1.0), 1.5); float n2 = pow(clamp((noise(vec2(c.x * 8.0 + 60.0, c.y * 8.0 + 60.0 + j)) - 0.30) / 0.55, 0.0, 1.0), 1.6);\n"
            + " float e = 0.66 + 0.58 * n + 0.42 * n2; float v = d / e; float aa = 1.2 * px + 0.10; float b = 1.0 - smoothstep(1.0 - aa, 1.0 + aa, v); float o = max(d - e, 0.0); float near = clamp(1.0 - d / 3.6, 0.0, 1.0); float m = v * 0.95;\n"
            + " vec3 col = mix(glow * vec3(0.95, 0.80, 0.95), glow, 1.0 - smoothstep(0.80, 1.02, m)); col = mix(col, pale, 1.0 - smoothstep(0.50, 0.78, m)); col = mix(col, vec3(1.0, 1.0, 0.95), 1.0 - smoothstep(0.28, 0.54, m));\n"
            + " float light = (exp(-o / 0.35) * 0.6 * smoothstep(0.0, 0.25, near) + near * near * 0.35) * (1.0 - b);\n"
            + " COLOR = vec4(col * b + glow * light, b + 0.62 * light) * fade;\n"
            + "}\n";

        // the blow of a fist: a hard jagged white star with a warm rim and a dark edge, torn open from the middle
        internal const string Slam = Bare + "uniform vec2 half_size; uniform vec3 edge; uniform vec2 sa[25]; uniform vec2 sb[25]; uniform float hole; uniform float fade; uniform float dark;\n"
            + "float stara(vec2 p) {\n"
            + " float d = 1000000.0; float s = 1.0;\n"
            + " for (int i = 0; i < 24; i++) { vec2 e = sa[i + 1] - sa[i]; vec2 w = p - sa[i]; vec2 b = w - e * clamp(dot(w, e) / max(dot(e, e), 0.0001), 0.0, 1.0); d = min(d, dot(b, b));\n"
            + "  float c = step(sa[i].y, p.y) + 1.0 - step(sa[i + 1].y, p.y) + step(0.0, e.x * w.y - e.y * w.x); s *= 1.0 - 2.0 * (step(2.5, c) + step(c, 0.5)); }\n"
            + " return s * sqrt(d);\n"
            + "}\n"
            + "float starb(vec2 p) {\n"
            + " float d = 1000000.0; float s = 1.0;\n"
            + " for (int i = 0; i < 24; i++) { vec2 e = sb[i + 1] - sb[i]; vec2 w = p - sb[i]; vec2 b = w - e * clamp(dot(w, e) / max(dot(e, e), 0.0001), 0.0, 1.0); d = min(d, dot(b, b));\n"
            + "  float c = step(sb[i].y, p.y) + 1.0 - step(sb[i + 1].y, p.y) + step(0.0, e.x * w.y - e.y * w.x); s *= 1.0 - 2.0 * (step(2.5, c) + step(c, 0.5)); }\n"
            + " return s * sqrt(d);\n"
            + "}\n"
            + "void fragment() {\n"
            + " vec2 p = (UV - 0.5) * 2.0 * half_size; float dh = mix(-100000.0, -starb(p), hole); float d1 = max(stara(p), dh); float d0 = max(stara(p / 1.13) * 1.13, dh);\n"
            + " float rim = 1.0 - smoothstep(-0.7, 0.7, d0); float m = 1.0 - smoothstep(-0.7, 0.7, d1); float o = max(d0, 0.0); float k = 0.65 * exp(-o * o / 50.0 - o * 0.08) * (1.0 - rim) * dark;\n"
            + " vec4 c = vec4(0.0, 0.0, 0.0, k); c = c * (1.0 - rim * fade) + vec4(edge, 1.0) * (rim * fade); c = c * (1.0 - m * fade) + vec4(1.0, 0.98, 0.92, 1.0) * (m * fade); COLOR = c;\n"
            + "}\n";

        // the air a blow pushes out: a thin torn ring seen from the side
        internal const string Air = Bare + "uniform float gone; uniform float u; uniform float r;\n" + VegetaKiMoves.Noise
            + "void fragment() {\n"
            + " vec2 q = (UV - 0.5) * 2.5; float d = length(q); vec2 c = vec2(q.x * 0.30, q.y); c = c / max(length(c), 0.0001); float n = noise(vec2(c.x * 3.0 + 20.0, c.y * 3.0 + 20.0 + u * 6.0));\n"
            + " float b = (1.0 - smoothstep(0.03, 0.10 + 0.10 * n, abs(d - 1.0))) * (0.45 + 0.55 * smoothstep(0.25, 0.6, n)) * pow(1.0 - gone, 1.1) * 0.8; COLOR = vec4(vec3(0.93, 0.95, 0.95) * b, b);\n"
            + "}\n";

        // dust thrown up off the ground, both ways. box: left, top, width, height round the spot
        internal const string Smoke = Bare + "uniform vec4 box; uniform float gone; uniform float u; uniform float wide; uniform float high; uniform float seed;\n" + VegetaKiMoves.Noise
            + "void fragment() {\n"
            + " vec2 q = box.xy + UV * box.zw; float e = 1.0 - (1.0 - gone) * (1.0 - gone); vec4 c = vec4(0.0);\n"
            + " for (int i = 0; i < 2; i++) {\n"
            + "  float s = float(i) * 2.0 - 1.0; float dx = (q.x - s * wide * (0.18 + 0.62 * e)) / (wide * (0.22 + 0.30 * e)); float dy = (q.y + high * (0.12 + 0.34 * e)) / (high * (0.30 + 0.38 * e)); float d = length(vec2(dx, dy * (1.0 + 1.2 * step(0.0, dy))));\n"
            + "  float n = 0.6 * noise(vec2(q.x / 26.0 + seed * 7.0 + 120.0 - s * u * 4.0, q.y / 26.0 + 130.0 + u * 5.0)) + 0.4 * noise(vec2(q.x / 26.0 * 2.4 + 150.0, q.y / 26.0 * 2.4 + 160.0 + u * 8.0));\n"
            + "  float k = smoothstep(0.0, 0.42, 1.0 - d + (n - 0.5) * 1.1) * pow(1.0 - gone, 1.2) * 0.62; float l = clamp(0.72 + 0.5 * (n - 0.3) - 0.22 * dy, 0.4, 1.25); c = c * (1.0 - k) + vec4(vec3(0.56, 0.54, 0.42) * l * k, k);\n"
            + " }\n"
            + " COLOR = c;\n"
            + "}\n";

        // Ignorance: a dome of ki round him, a living rim and thin veils that wander over it. The square reaches 1.3 radii
        internal const string Shell = Head + "uniform float beat;\n" + VegetaKiMoves.Noise
            + "void fragment() {\n"
            + " vec2 p = (UV - 0.5) * 2.6; float d = length(p); float z = sqrt(clamp(1.0 - d * d, 0.0, 1.0)); vec2 c = p / max(d, 0.0001); float n = noise(vec2(c.x * 5.0 + 30.0 + t * 3.0, c.y * 5.0 + 30.0 - t * 2.0)); float w = 0.035 + 0.045 * n + 0.05 * beat;\n"
            + " float e = abs(d - 0.95); float rim = 1.0 - smoothstep(w * 0.7, w * 1.1, e); float core = 1.0 - smoothstep(w * 0.22, w * 0.5, e); vec2 g = p / (1.0 + z * 0.9) * 3.1; float outer = step(0.95, d); float x = clamp(d, 0.0, 1.0);\n"
            + " float f = 0.6 * noise(vec2(g.x * 1.6 + 20.0 + t * 1.3, g.y * 1.6 + 30.0 - t * 2.1)) + 0.4 * noise(vec2(g.x * 3.7 + 60.0 - t * 1.7, g.y * 3.7 + 70.0 - t * 3.0)); float veil = (1.0 - smoothstep(0.012, 0.085, abs(f - 0.5))) * (1.0 - outer);\n"
            + " float ins = (1.0 - outer) * (0.05 + 0.34 * pow(x, 5.0) + 0.30 * veil * (0.35 + 0.65 * d * d) + 0.35 * beat * x * x); float n2 = noise(vec2(c.x * 12.0 + 50.0, c.y * 12.0 + 50.0 - t * 5.0));\n"
            + " float lick = outer * pow(clamp(1.0 - (d - 0.95) / (0.03 + 0.13 * n2 * n2), 0.0, 1.0), 1.4) * 0.85; float b = clamp(max(rim, lick), 0.0, 1.0); vec3 col = glow * 0.7 + pale * 0.3; col = col + (1.0 - col) * core; float gl = exp(-max(d - 0.95, 0.0) * 9.0) * outer * 0.45 * smoothstep(1.3, 1.2, d);\n"
            + " COLOR = vec4(col * b + (glow * 0.55 + pale * 0.45) * (ins * (1.0 - b)) + glow * (gl * (1.0 - b)), clamp(b + ins * 0.35 * (1.0 - b), 0.0, 1.0)) * fade;\n"
            + "}\n";

        // a playing card made of ki: a white-hot edge that burns outwards, gold ki flowing inside, a star of light. The square reaches 62 card units each way
        internal const string Card = Head + "uniform float turn; uniform float thin; uniform float seed; uniform float size;\n" + VegetaKiMoves.Noise
            + "void fragment() {\n"
            + " vec2 p = (UV - 0.5) * 124.0; float u = (p.x * cos(turn) + p.y * sin(turn)) / max(thin, 0.08); float v = -p.x * sin(turn) + p.y * cos(turn); float ex = abs(u) - 16.0; float ey = abs(v) - 25.0;\n"
            + " float d = length(vec2(max(ex, 0.0), max(ey, 0.0))) + min(max(ex, ey), 0.0) - 6.0; float ins = 1.0 - smoothstep(-0.6, 0.6, d * size); float rim = 1.0 - smoothstep(1.5, 3.2, abs(d + 1.6));\n"
            + " float f = 0.6 * noise(vec2(u * 0.09 + seed * 7.0 + 20.0, v * 0.07 + 30.0 + t * 3.0)) + 0.4 * noise(vec2(u * 0.22 + 50.0, v * 0.16 + 60.0 + t * 5.0)); vec3 body = mix(glow * 0.80, pale, smoothstep(0.35, 0.72, f)); float line = (1.0 - smoothstep(0.5, 1.3, abs(d + 7.0))) * 0.65;\n"
            + " float r = length(vec2(u, v)); float st = max(clamp(1.0 - (abs(u) * 5.5 + abs(v)) / 17.0, 0.0, 1.0), clamp(1.0 - (abs(v) * 5.5 + abs(u)) / 13.0, 0.0, 1.0)) * 3.0 + clamp(1.0 - r / 6.0, 0.0, 1.0) * 2.0;\n"
            + " vec3 col = body + (1.0 - body) * clamp(max(max(rim, line), st), 0.0, 1.0); float o = max(d, 0.0); float edge = 1.0 - smoothstep(50.0, 62.0, length(p));\n"
            + " float lick = pow(clamp(1.0 - o / (2.0 + 9.0 * pow(noise(vec2(p.x * 0.16 + seed * 5.0 + 20.0, p.y * 0.12 + 40.0 + t * 9.0)), 1.6)), 0.0, 1.0), 1.2) * step(0.0, d) * 0.95; float gl = exp(-o / 9.0) * 0.75 * (1.0 - ins) * edge;\n"
            + " COLOR = vec4(col * ins + ((glow * 0.5 + pale * 0.5) * lick + glow * (gl * (1.0 - lick))) * (1.0 - ins), clamp(ins * 0.96 + lick * 0.8 * (1.0 - ins) + gl * 0.12, 0.0, 1.0)) * fade;\n"
            + "}\n";

        // the mod's own aura mask and flame maths (vegeta_charge_aura.gdshader), solid enough for bright stages, fitted from under his feet to over his hair. size: the mask's size
        private const string AuraShared = Bare + "uniform sampler2D body : filter_linear, repeat_disable; uniform float t; uniform float fade; uniform float lv; uniform float fl; uniform vec2 size;\n"
            + "uniform vec3 c0; uniform vec3 c1; uniform vec3 c2; uniform vec3 c3; uniform vec3 c4;\n"
            + "float h1(vec2 p) { uvec2 hc_at = uvec2(ivec2(p)); uint hc_n = hc_at.x * 374761393u + hc_at.y * 668265263u; hc_n = (hc_n ^ (hc_n >> 13u)) * 1274126177u; hc_n = hc_n ^ (hc_n >> 16u); return float(hc_n & 16777215u) / 16777216.0; }\n"
            + "float vn(vec2 p) { vec2 i = floor(p); vec2 f = p - i; f = f * f * (3.0 - 2.0 * f); return mix(mix(h1(i), h1(i + vec2(1.0, 0.0)), f.x), mix(h1(i + vec2(0.0, 1.0)), h1(i + vec2(1.0, 1.0)), f.x), f.y); }\n"
            + "float fbm(vec2 p) { float v = 0.0; float w = 0.56; for (int i = 0; i < 4; i++) { v += vn(p) * w; p = p * 2.03 + vec2(13.71, 7.19); w *= 0.48; } return v; }\n"
            + "float lick(float bx, float ph, float mh, float bw, float px, float hf, float ti) {\n"
            + " float cyc = fract(ti * 0.76 + ph); float dd = 0.145 + cyc * mh - hf; float tail = smoothstep(-0.025, 0.018, dd) * (1.0 - smoothstep(0.09, 0.17, dd)); float life = smoothstep(0.0, 0.12, cyc) * (1.0 - smoothstep(0.8, 1.0, cyc));\n"
            + " float w = 0.028 + (bw - 0.028) * smoothstep(0.0, 0.82, clamp(dd / 0.17, 0.0, 1.0)); float q = clamp((abs(px - bx - sin(hf * 17.0 + ph * 9.0) * 0.024) - w) / (w * 1.35), 0.0, 1.0);\n"
            + " return (1.0 - q * q * (3.0 - 2.0 * q)) * tail * life * (0.62 + vn(vec2(px * 24.0 + ph * 5.0, hf * 31.0 + ti * 2.4)) * 0.68) * smoothstep(0.12, 0.16, hf);\n"
            + "}\n"
            + "float solid(vec2 q) { return clamp(smoothstep(0.16, 0.62, texture(body, clamp(q, vec2(0.0), vec2(1.0))).a) * 1.95 * (1.0 + 0.3 * fl) - (1.0 - lv) * 2.3, 0.0, 0.97) * smoothstep(0.0675, 0.15, 1.0 - q.y); }\n";
        private const string AuraStart = "void fragment() {\n"
            + " vec2 q = (UV - 0.5) * (size + 140.0); float ux = q.x / size.x + 0.5; float uy = q.y / size.y + 0.5; float hf = 1.0 - uy; float px = ux * 2.0 - 1.0; float k = (0.022 + 0.040 * fl) * smoothstep(0.18, 0.45, hf); float n1 = vn(vec2(px * 16.0 + 3.0, uy * 5.0 + t * 9.0));\n"
            + " float dy = k * (n1 * n1 * 1.5 + 0.5 * vn(vec2(px * 34.0 + 8.0, uy * 9.0 + t * 14.0)) - 0.25); float dx = clamp(px * 3.0, -1.0, 1.0) * k * 0.35 * (vn(vec2(px * 4.0 + 20.0, uy * 16.0 + t * 11.0)) - 0.3); float inside = step(0.0, ux) * step(ux, 1.0) * step(0.0, uy) * step(uy, 1.0);\n"
            + " float soft = texture(body, clamp(vec2(ux - dx, uy + dy), vec2(0.0), vec2(1.0))).a; float mk = smoothstep(0.16, 0.62, soft);\n";
        private const string AuraStreams = " float ln = fbm(vec2(px * 4.8 + ti * 0.12, uy * 7.0 + ti * 1.75)); float fn = fbm(vec2(px * 9.5 - ti * 0.08, uy * 14.0 + ti * 2.75)); float rb = 0.5 + 0.5 * sin(uy * 42.0 + ti * 8.4 + ln * 4.2); float en = smoothstep(0.28, 0.88, ln * 0.58 + fn * 0.25 + rb * 0.38);\n";

        internal const string AuraBack = AuraShared + AuraStart + " float ti = t * 1.25;\n" + AuraStreams
            + " float mv = lick(-0.38, 0.04, 0.73, 0.074, px, hf, ti) + lick(-0.14, 0.29, 0.64, 0.064, px, hf, ti) + lick(0.13, 0.55, 0.66, 0.064, px, hf, ti) + lick(0.38, 0.81, 0.74, 0.074, px, hf, ti);\n"
            + " float e = clamp(mk * (0.66 + en * 0.50) + mv * 0.58, 0.0, 1.0) * smoothstep(0.0675, 0.15, hf) * inside; vec3 c = mix(c0, c1, clamp(0.10 + en * 0.45 + soft * 0.55 + mv * 0.7, 0.0, 1.0));\n"
            + " c = mix(c, c2, clamp(smoothstep(0.62, 1.02, soft * 0.80 + en * 0.42 + mv * 0.4) * (0.78 + 0.30 * fl), 0.0, 1.0)); float z = clamp(e * 2.1 * (1.0 + 0.3 * fl) - (1.0 - lv) * 2.3, 0.0, 0.97) * fade;\n"
            + " vec2 at = vec2(ux, uy); float near = 0.3 * solid(at); float far = 4.0 * solid(at);\n"
            + " for (int i = 0; i < 8; i++) { float g = float(i) * 0.7854; vec2 o = vec2(cos(g), sin(g)) / size; near += 0.0875 * solid(at + o * 8.5); far += 1.65 * solid(at + o * 16.0) + 1.81 * solid(at + o * 34.0) + 0.69 * solid(at + o * 56.0); }\n"
            + " float gl = clamp(clamp(near * 0.60 + far / 37.2 * 0.75, 0.0, 1.0) * (1.0 + 0.3 * fl), 0.0, 0.92) * (1.0 - z) * fade * 0.92; vec4 light = vec4((c3 + c4 * gl) * gl * 0.98, gl); COLOR = light * (1.0 - z) + vec4(c * z, z);\n"
            + "}\n";

        internal const string AuraFront = AuraShared + AuraStart + " float ti = t * 1.25 + 5.37;\n" + AuraStreams
            + " float mv = (lick(-0.24, 0.06, 0.61, 0.076, px, hf, ti) + lick(0.0, 0.38, 0.46, 0.066, px, hf, ti) + lick(0.25, 0.71, 0.63, 0.078, px, hf, ti)) * (0.92 + fn * 0.44);\n"
            + " mv += (1.0 - smoothstep(0.10, 0.22, hf)) * (1.0 - smoothstep(0.06, 0.48, abs(px))) * smoothstep(0.38, 0.76, ln + rb * 0.18) * 0.54; float e = clamp(mv, 0.0, 1.0) * smoothstep(0.0675, 0.15, hf) * inside; vec3 c = mix(c0, c1, clamp(0.10 + en * 0.45 + soft * 0.55 + mv * 0.7, 0.0, 1.0));\n"
            + " c = mix(c, c2, clamp(smoothstep(0.62, 1.02, soft * 0.80 + en * 0.42 + mv * 0.4) * (0.78 + 0.30 * fl), 0.0, 1.0) * 0.45); float z = clamp(e * 0.80 * (1.0 + 0.3 * fl) - (1.0 - lv) * 1.1, 0.0, 0.62) * fade; COLOR = vec4(c * z, z);\n"
            + "}\n";

        // the ki that fills the aura: streams climbing inside it. The square reaches 1.15 radii
        internal const string Inner = Head + VegetaKiMoves.Noise
            + "void fragment() {\n"
            + " vec2 p = (UV - 0.5) * 2.3; float d = length(p); float n = 0.6 * noise(vec2(p.x * 3.2 + 20.0, p.y * 1.6 + t * 5.0 + 30.0)) + 0.4 * noise(vec2(p.x * 7.0 + 50.0, p.y * 3.4 + t * 8.0 + 70.0));\n"
            + " float al = (1.0 - smoothstep(0.55, 1.12, d)) * (0.42 + 0.50 * smoothstep(0.38, 0.66, n)) * fade; COLOR = vec4(mix(glow, pale, smoothstep(0.45, 0.72, n)) * al, al);\n"
            + "}\n";

        // light round his outline. body: his picture; size: its size, pad: how much further the square reaches, reach: how wide the light is
        internal const string Halo = Head + "uniform sampler2D body : filter_linear, repeat_disable; uniform vec2 size; uniform float pad; uniform float reach;\n"
            + "float him(vec2 q) { return texture(body, clamp(q, vec2(0.0), vec2(1.0))).a; }\n"
            + "void fragment() {\n"
            + " vec2 q = ((UV - 0.5) * (size + 2.0 * pad)) / size + 0.5; float m = him(q); float a = 0.0; float b = 0.0;\n"
            + " for (int i = 0; i < 10; i++) { float g = float(i) * 0.62832; vec2 o = vec2(cos(g), sin(g)) * reach / size; vec2 r = vec2(cos(g + 0.314), sin(g + 0.314)) * reach / size;\n"
            + "  a += 0.0342 * him(q + o * 0.6) + 0.0400 * him(q + r * 1.2) + 0.0212 * him(q + o * 1.9) + 0.0046 * him(q + r * 2.7); b += 0.0550 * him(q + o * 0.22) + 0.0450 * him(q + r * 0.55); }\n"
            + " float g2 = (clamp(a * 1.5, 0.0, 1.0) * 0.7 + clamp(b * 1.3, 0.0, 1.0) * 0.5) * (1.0 - m) * fade; COLOR = vec4(glow * g2, g2 * 0.15);\n"
            + "}\n";

        // ki that licks up off his outline. high: how far
        internal const string Wisps = Head + "uniform sampler2D body : filter_linear, repeat_disable; uniform vec2 size; uniform float high; uniform float seed;\n" + VegetaKiMoves.Noise
            + "float him(vec2 q) { return texture(body, clamp(q, vec2(0.0), vec2(1.0))).a; }\n"
            + "void fragment() {\n"
            + " vec2 p = UV * vec2(size.x + 34.0, size.y + high) - vec2(17.0, high); vec2 q = p / size; float m = him(q); float up = 0.0;\n"
            + " for (int i = 0; i < 9; i++) { float k = 0.12 + 0.11 * float(i); up = max(up, him((p + vec2(-4.0 * sin(t * 9.0 + k * 5.0), k * high)) / size) * pow(1.0 - k, 0.8)); }\n"
            + " float s = clamp((noise(vec2(p.x * 0.085 + seed * 9.0 + 22.0, (p.y + high) * 0.020 + t * 9.0 + 30.0)) * 0.65 + noise(vec2(p.x * 0.2 + 54.0, (p.y + high) * 0.05 + t * 15.0 + 70.0)) * 0.35 - 0.40) / 0.30, 0.0, 1.0);\n"
            + " float f = clamp(up * s * 1.35, 0.0, 1.0) * (1.0 - m); float g = clamp(up * 0.55, 0.0, 1.0) * (1.0 - m); float hot = clamp(f * 1.3 - 0.35, 0.0, 1.0);\n"
            + " COLOR = vec4(mix(glow, pale * 0.5 + 0.5, hot) * f + glow * (g * (1.0 - f)) * 0.8, f) * fade;\n"
            + "}\n";

        // his picture lit by his ki. hot: 0 as he is .. 1 a white-hot shape; spirit: a body of pale ki; shade: a violet shadow of him; mul: a tint
        internal const string Body = Head + "uniform sampler2D body : filter_linear, repeat_disable; uniform float hot; uniform float spirit; uniform float shade; uniform float plain; uniform vec3 mul;\n"
            + "void fragment() {\n"
            + " vec4 q = texture(body, UV); float a = q.a; vec3 c = min(q.rgb * mul, vec3(1.0)); vec3 g = mix(glow, pale, hot); g = g + (1.0 - g) * max(0.0, hot - 0.35) / 0.65; c = mix(c, g, hot); c = mix(c, min(q.rgb * 0.30 + glow * 0.50 + 0.12, vec3(1.0)), spirit);\n"
            + " float l = (q.r + q.g + q.b) / 3.0; c = mix(c, min(glow * (l * 0.8625 + 0.10) + pale * (max(l - 0.55, 0.0) * 0.6), vec3(1.0)), shade); c = mix(c, glow, plain); COLOR = vec4(c * a, a) * fade;\n"
            + "}\n";

        internal const string Dot = Head + "void fragment() { float d = length(UV - 0.5) * 2.0; float v = d < 0.35 ? 1.0 - d / 0.35 * 0.4 : 0.6 * clamp((1.0 - d) / 0.65, 0.0, 1.0); COLOR = vec4(glow * v, 0.0) * fade; }\n";

        // a flat colour over everything
        internal const string White = Head + "void fragment() { COLOR = vec4(glow, 1.0) * fade; }\n";

        // the same ki in Stardust Breaker's turning rainbow: the colours are taken from the direction instead of two fixed ones
        internal static string Rainbow(string code)
        {
            return code.Replace("uniform vec3 glow; uniform vec3 pale;", "uniform float turn; uniform vec2 shape; uniform vec2 centre;\nvec3 hues(float hh, float hs) { vec3 hk = clamp(abs(fract(vec3(hh, hh + 0.6666667, hh + 0.3333333)) * 6.0 - 3.0) - 1.0, vec3(0.0), vec3(1.0)); return 1.0 - hs * (1.0 - hk); }")
                .Replace("void fragment() {", "void fragment() { vec2 hq = (UV - centre) * shape; float hw = atan(hq.y, hq.x + 0.00001) / 6.2831853 + turn; vec3 glow = hues(hw, 0.88); vec3 pale = hues(hw, 0.30);");
        }
    }
}
