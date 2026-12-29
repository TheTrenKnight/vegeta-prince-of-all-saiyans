using System;
using Godot;

namespace VegetaMod.VegetaCode.Presentation
{
    internal sealed class VegetaKiStrokes
    {
        private const int MaxPoints = 232, MaxStrokes = 34, MaxFlares = 6;

        private const string Code = "shader_type canvas_item; render_mode unshaded, blend_premul_alpha;\n"
            + "uniform float t; uniform float fade; uniform vec4 area; uniform vec3 glow; uniform vec3 pale; uniform vec3 deep; uniform vec3 heart; uniform float blue; uniform vec2 melt; uniform float soft; uniform int strokes; uniform int flares; uniform vec4 fist;\n"
            + "uniform vec4 pts[232]; // x, y, half width, length so far\n"
            + "uniform vec4 sa[34]; // first point, last point, seed, how torn\n"
            + "uniform vec4 sb[34]; // drawn up to here, whole length, light, widest half width\n"
            + "uniform vec4 sbox[34]; uniform vec4 tint[34]; uniform vec4 fl[6]; uniform float fk[6];\n"
            + VegetaKiMoves.Noise
            + "vec3 ramp(float m, vec3 g, vec3 p, vec3 d) { vec3 c = mix(d, g, 1.0 - smoothstep(0.80, 1.02, m)); c = mix(c, p, 1.0 - smoothstep(0.50, 0.78, m)); return mix(c, heart, 1.0 - smoothstep(0.28, 0.54, m)); }\n"
            + "vec4 lay(vec4 under, vec3 c, float k) {\n"
            + " vec4 o = under * (1.0 - k) + vec4(c * k, k); float hi = mix(under.r, under.b, blue); float lo = mix(under.b, under.r, blue);\n"
            + " float y = smoothstep(0.80, 0.95, hi) * smoothstep(melt.x, melt.y, under.g) * smoothstep(0.0, 0.10, hi - lo + 0.05);\n"
            + " return mix(o, max(o, under), y);\n"
            + "}\n"
            + "vec4 stroke(vec4 acc, float bd, float l, float sg, float w0, vec4 a, vec4 b, vec4 k) {\n"
            + " float torn = a.w; float tc = min(torn, 1.0); float one = step(1.5, torn); float right = step(0.001, sg); float reach = b.w * 2.6 + 46.0; float s = sg * 7.0 + a.z * 13.0;\n"
            + " vec3 g = mix(glow, k.rgb, k.a); vec3 p = mix(pale, k.rgb + (1.0 - k.rgb) * 0.62, k.a); vec3 d = mix(deep, k.rgb * vec3(0.86, 0.55, 0.70), k.a);\n"
            + " float w = w0 * pow(clamp((b.x - l) / max(40.0, 0.30 * b.y), 0.0, 1.0), 0.55); float q = l + bd * 1.5 - t * 1150.0;\n"
            + " float n1 = pow(clamp((noise(vec2(q / 46.0 + s + 40.0, bd / 30.0 + s)) - 0.30) / 0.55, 0.0, 1.0), 1.6); float n2 = pow(clamp((noise(vec2(q / 19.0 + s + 9.0, bd / 14.0 + s + 30.0)) - 0.35) / 0.5, 0.0, 1.0), 1.5);\n"
            + " float e = max(w * (0.74 + tc * (0.70 * n1 + 0.26 * n2) * mix(1.0, 0.35, one * right)), 0.01); float v = bd / e; float aa = min(1.2 / e + 0.13 * tc, 0.6);\n"
            + " float body = (1.0 - smoothstep(1.0 - aa, 1.0 + aa * 0.6, v)) * step(0.35, w);\n"
            + " float st = noise(vec2(l / 85.0 - t * 13.0 + a.z * 5.0 + 30.0, sg * bd / 5.5 + 50.0)) * 0.6 + noise(vec2(l / 40.0 - t * 17.0 + 60.0, sg * bd / 3.0 + 90.0)) * 0.4; float m = v + (st - 0.5) * 0.55 * clamp(v * 2.2, 0.0, 1.0);\n"
            + " float q2 = l + bd * 2.4 - t * 900.0; float feather = smoothstep(0.50, 0.66, noise(vec2(q2 / 58.0 + s + 20.0, sg * bd / 5.0 + 30.0)) * 0.62 + noise(vec2(q2 / 23.0 + s + 70.0, sg * bd / 3.2 + 80.0)) * 0.38);\n"
            + " feather *= (1.0 - smoothstep(1.05, 1.95, v)) * step(0.6, v) * clamp(w / 9.0, 0.0, 1.0) * clamp((l - 14.0) / 40.0, 0.0, 1.0) * clamp((b.y - l - 4.0) / 30.0, 0.0, 1.0) * mix(1.0, 1.0 - step(0.0, sg), one) * step(0.9, torn);\n"
            + " float o = max(bd - e, 0.0); float light = (exp(-o / 9.0) * 0.60 + exp(-o / 30.0) * 0.30) * (1.0 - body) * clamp(w / max(b.w * 0.5, 1.0), 0.0, 1.0) * b.z * (1.0 - smoothstep(reach * 0.72, reach, bd));\n"
            + " acc = lay(acc, ramp(0.60 + 0.30 * clamp(v - 1.0, 0.0, 1.0), g, p, d), feather * (1.0 - body) * 0.92); acc = lay(acc, ramp(m, g, p, d), body);\n"
            + " return acc + vec4(g * light * (vec3(1.0) - clamp(acc.rgb, 0.0, 1.0)), 0.62 * light * (1.0 - acc.a));\n"
            + "}\n"
            + "vec4 burst(vec4 acc, vec2 o2, vec4 f, float show) {\n"
            + " float r = f.z; float far = r * 3.6; float d = length(o2); vec2 c = o2 / max(d, 0.01); float j = floor(t * 15.0) * 3.7 + f.w;\n"
            + " float n = pow(clamp((noise(vec2(c.x * 3.4 + 30.0 + j, c.y * 3.4 + 30.0)) - 0.25) / 0.6, 0.0, 1.0), 1.5); float n2 = pow(clamp((noise(vec2(c.x * 8.0 + 60.0, c.y * 8.0 + 60.0 + j)) - 0.30) / 0.55, 0.0, 1.0), 1.6);\n"
            + " float e = r * (0.66 + 0.58 * n + 0.42 * n2); float v = d / e; float aa = 1.2 / r + 0.10; float body = 1.0 - smoothstep(1.0 - aa, 1.0 + aa, v); float o = max(d - e, 0.0); float near = clamp(1.0 - d / far, 0.0, 1.0);\n"
            + " vec3 g = mix(glow, fist.rgb, fist.a); vec3 p = mix(pale, g + (1.0 - g) * 0.62, fist.a); vec3 dd = mix(mix(deep, g * vec3(0.86, 0.55, 0.70), fist.a), p, soft); body *= 1.0 - soft * smoothstep(0.62, 1.08, v);\n"
            + " acc = lay(acc, ramp(v * 0.95, g, p, dd), body * show); float light = (exp(-o / (r * 0.35)) * 0.6 * smoothstep(0.0, 0.25, near) + near * near * 0.35) * (1.0 - body) * show;\n"
            + " return acc + vec4(g * light * (vec3(1.0) - clamp(acc.rgb, 0.0, 1.0)), 0.62 * light * (1.0 - acc.a));\n"
            + "}\n"
            + "void fragment() {\n"
            + " vec2 p = area.xy + UV * area.zw; vec4 acc = vec4(0.0);\n"
            + " for (int i = 0; i < strokes; i++) {\n"
            + "  float reach = sb[i].w * 2.6 + 46.0; if (p.x < sbox[i].x - reach || p.y < sbox[i].y - reach || p.x > sbox[i].z + reach || p.y > sbox[i].w + reach) { continue; }\n"
            + "  float bd = 100000.0; float l = 0.0; float sg = 1.0; float w = 0.0; int last = int(sa[i].y + 0.5);\n"
            + "  for (int j = int(sa[i].x + 0.5); j < last; j++) {\n"
            + "   vec2 dir = pts[j + 1].xy - pts[j].xy; float n = max(length(dir), 0.0001); dir /= n; vec2 o = p - pts[j].xy; float q = clamp(dot(o, dir), 0.0, n); float r = length(o - dir * q);\n"
            + "   if (r < bd) { bd = r; l = pts[j].w + q; sg = sign(o.y * dir.x - o.x * dir.y); w = mix(pts[j].z, pts[j + 1].z, q / n); }\n"
            + "  }\n"
            + "  if (bd < reach) { acc = stroke(acc, bd, l, sg, w, sa[i], sb[i], tint[i]); }\n"
            + " }\n"
            + " for (int i = 0; i < flares; i++) { vec2 o = p - fl[i].xy; if (length(o) < fl[i].z * 3.6) { acc = burst(acc, o, fl[i], fk[i]); } }\n"
            + " COLOR = clamp(acc, 0.0, 1.0) * fade;\n"
            + "}\n";

        private static Shader s_shader;
        private readonly Sprite2D _s;
        private readonly ShaderMaterial _m;
        private readonly Vector4[] _pts = new Vector4[MaxPoints], _a = new Vector4[MaxStrokes], _b = new Vector4[MaxStrokes], _box = new Vector4[MaxStrokes], _tint = new Vector4[MaxStrokes], _fl = new Vector4[MaxFlares];
        private readonly float[] _fk = new float[MaxFlares];
        private int _np, _ns, _nf;
        private float _x0, _y0, _x1, _y1;

        internal VegetaKiStrokes(Node parent, bool blue) : this(parent, blue ? 1 : 0) { }

        internal VegetaKiStrokes(Node parent, int look)
        {
            if (s_shader == null || !GodotObject.IsInstanceValid(s_shader)) { s_shader = new Shader(); s_shader.Code = Code; }
            _m = new ShaderMaterial(); _m.Shader = s_shader;
            _m.SetShaderParameter("glow", look == 2 ? new Vector3(0.30f, 0.50f, 1f) : (look == 1 ? new Vector3(0.10f, 0.66f, 1f) : new Vector3(1f, 0.80f, 0.13f)));
            _m.SetShaderParameter("pale", look == 2 ? new Vector3(0.80f, 0.89f, 1f) : (look == 1 ? new Vector3(0.66f, 0.95f, 1f) : new Vector3(1f, 0.98f, 0.68f)));
            _m.SetShaderParameter("deep", look == 2 ? new Vector3(0.17f, 0.32f, 1f) : (look == 1 ? new Vector3(0.05f, 0.44f, 1f) : new Vector3(1f, 0.62f, 0.05f)));
            _m.SetShaderParameter("heart", look == 2 ? new Vector3(0.97f, 0.98f, 1f) : (look == 1 ? new Vector3(0.97f, 1f, 1f) : new Vector3(1f, 1f, 0.95f)));
            _m.SetShaderParameter("blue", look == 0 ? 0f : 1f);
            _m.SetShaderParameter("melt", look == 2 ? new Vector2(0.42f, 0.60f) : (look == 1 ? new Vector2(0.50f, 0.68f) : new Vector2(0.62f, 0.80f)));
            _m.SetShaderParameter("fist", new Vector4(0f, 0f, 0f, 0f));
            _s = VegetaChargeOrb.Make("VegetaKiStrokes", _m);
            _s.ZIndex = 0;
            parent.AddChild(_s);
        }

        internal void Paint(Vector3 glow, Vector3 pale, Vector3 deep)
        {
            _m.SetShaderParameter("glow", glow); _m.SetShaderParameter("pale", pale); _m.SetShaderParameter("deep", deep); _m.SetShaderParameter("heart", new Vector3(1f, 1f, 0.95f)); _m.SetShaderParameter("blue", glow.Z > glow.X ? 1f : 0f);
        }

        internal Sprite2D Picture { get { return _s; } }

        internal static float Rnd(float a, float b) { double r = Math.Sin(a * 12.9898 + b * 78.233) * 43758.5453; return (float)(r - Math.Floor(r)); }

        internal void Begin() { _np = 0; _ns = 0; _nf = 0; _x0 = _y0 = float.MaxValue; _x1 = _y1 = float.MinValue; }

        // a smooth curve through <p> (x, y, half width), <per> pieces between two points; <head>: how much of it is drawn, 0..1; <torn>: 0.55 a slash .. 1 flames, 2 flames on one side only
        internal void Add(Vector3[] p, int per, float torn, float head, float light, float seed) { Add(p, per, torn, head, light, seed, new Vector4(0f, 0f, 0f, 0f)); }

        internal void Add(Vector3[] p, int per, float torn, float head, float light, float seed, Vector4 tint)
        {
            int n = (p.Length - 1) * per + 1;
            if (head <= 0f || p.Length < 2 || _ns >= MaxStrokes || _np + n > MaxPoints) { return; }
            int first = _np;
            float len = 0f, wide = 0f, x0 = float.MaxValue, y0 = float.MaxValue, x1 = float.MinValue, y1 = float.MinValue;
            Vector3 was = p[0];
            for (int i = 0; i < n; i++)
            {
                int k = Math.Min(i / per, p.Length - 2);
                float u = (i - k * per) / (float)per;
                Vector3 b = p[k], c = p[k + 1], a = k > 0 ? p[k - 1] : 2f * b - c, d = k + 2 < p.Length ? p[k + 2] : 2f * c - b;
                Vector3 v = per == 1 ? (u > 0.5f ? c : b) : 0.5f * (2f * b + (c - a) * u + (2f * a - 5f * b + 4f * c - d) * (u * u) + (3f * b - a - 3f * c + d) * (u * u * u));
                if (i > 0) { len += new Vector2(v.X - was.X, v.Y - was.Y).Length(); }
                was = v;
                float w = Mathf.Max(v.Z, 0f);
                wide = Mathf.Max(wide, v.Z);
                x0 = Mathf.Min(x0, v.X); x1 = Mathf.Max(x1, v.X); y0 = Mathf.Min(y0, v.Y); y1 = Mathf.Max(y1, v.Y);
                _pts[_np++] = new Vector4(v.X, v.Y, w, len);
            }
            _a[_ns] = new Vector4(first, _np - 1, seed, torn);
            _b[_ns] = new Vector4(head * len, len, light, wide);
            _box[_ns] = new Vector4(x0, y0, x1, y1);
            _tint[_ns] = tint;
            _ns++;
            Grow(x0, y0, x1, y1, wide * 2.6f + 46f);
        }

        // the flare burns in front of a larger burst: no rim, only its white heart fading out (it cannot melt into what another picture drew)
        internal void Soft(bool on) { _m.SetShaderParameter("soft", on ? 1f : 0f); }

        internal void FlareTint(Vector3 c) { _m.SetShaderParameter("fist", new Vector4(c.X, c.Y, c.Z, 1f)); }

        // ki bursting out of a fist
        internal void Flare(float x, float y, float r, float seed, float show)
        {
            if (_nf >= MaxFlares || r <= 1f || show <= 0f) { return; }
            _fl[_nf] = new Vector4(x, y, r, seed); _fk[_nf] = show; _nf++;
            Grow(x, y, x, y, r * 3.6f);
        }

        private void Grow(float x0, float y0, float x1, float y1, float by) { _x0 = Mathf.Min(_x0, x0 - by); _y0 = Mathf.Min(_y0, y0 - by); _x1 = Mathf.Max(_x1, x1 + by); _y1 = Mathf.Max(_y1, y1 + by); }

        internal void Hide() { if (GodotObject.IsInstanceValid(_s)) { _s.Visible = false; } }

        // draws what was added since Begin; <side>: 1 as drawn, -1 mirrored
        internal void Show(Vector2 at, float side, float t, float fade)
        {
            if (!GodotObject.IsInstanceValid(_s) || !_s.IsInsideTree()) { return; }
            if (_ns + _nf == 0 || fade <= 0.01f) { _s.Visible = false; return; }
            float w = _x1 - _x0, h = _y1 - _y0;
            _s.Visible = true;
            _s.GlobalTransform = new Transform2D(new Vector2(side * w / 4f, 0f), new Vector2(0f, h / 4f), at + new Vector2(side * (_x0 + w * 0.5f), _y0 + h * 0.5f));
            _m.SetShaderParameter("area", new Vector4(_x0, _y0, w, h)); _m.SetShaderParameter("t", t); _m.SetShaderParameter("fade", fade);
            _m.SetShaderParameter("strokes", _ns); _m.SetShaderParameter("flares", _nf); _m.SetShaderParameter("pts", _pts);
            _m.SetShaderParameter("sa", _a); _m.SetShaderParameter("sb", _b); _m.SetShaderParameter("sbox", _box); _m.SetShaderParameter("tint", _tint); _m.SetShaderParameter("fl", _fl); _m.SetShaderParameter("fk", _fk);
        }
    }
}
