using System;
using System.Collections.Generic;
using System.Globalization;
using Godot;

namespace VegetaMod.VegetaCode.Characters
{
    // Ultra Ego's own effects, drawn live on top of his smooth pictures.
    // Everything hangs on his sprite as children, so it follows his place, size, mirroring and fading. Driven by his aura
    // (VegetaAura.Frame).
    public static class VegetaEgoFx
    {
        public sealed class Stroke
        {
            public char Kind;
            public int Mark;
            public float Half;
            public Vector2[] Points;
        }

        public sealed class State
        {
            public MeshInstance2D Bolts;
            public ArrayMesh Mesh;
            public Sprite2D Glow;
            public ShaderMaterial GlowLook;
            public Texture2D Shown;
            public List<Stroke> Strokes;
            public bool HasGlow;
            public float Clock;
            public int Tick;
        }

        // one drawn picture of the bolts: a triangle list with a colour per corner, in picture px
        public sealed class Shape
        {
            public readonly List<Vector2> Points = new List<Vector2>();
            public readonly List<Color> Colours = new List<Color>();
            public readonly List<int> Corners = new List<int>();
        }

        private const string Dir = "res://Vegeta/Images/Charui/";
        private const string Stem = "vegeta_combat_model_";
        private const string GlowDir = "res://Vegeta/Images/Vfx/vegeta_ego_glow_";
        private const float Beat = 0.08f;        // a width change every beat, a new shape every second one
        private const float GlowTexel = 8f;      // picture px per texel of the glow maps
        private static readonly Color Halo = new Color("9628ff"), Edge = new Color("5800a0"), Body = new Color("e228ff"), Core = new Color("ffecff");
        private static readonly Dictionary<string, List<Stroke>> s_strokes = new Dictionary<string, List<Stroke>>(StringComparer.Ordinal);
        private static readonly Dictionary<string, Texture2D> s_maps = new Dictionary<string, Texture2D>(StringComparer.Ordinal);
        private static Shader s_shader;

        // ------------------------------------------------------------ every frame
        public static void Frame(VegetaAura.Aura a, float step)
        {
            Texture2D now = a.Model.Texture;
            State s = a.Ego;
            if (s == null)
            {
                string first = KeyOf(now);
                if (first == null) { return; }
                s = a.Ego = Make(a.Model);
            }
            if (!GodotObject.IsInstanceValid(s.Bolts) || !GodotObject.IsInstanceValid(s.Glow)) { a.Ego = null; return; }
            bool fresh = !ReferenceEquals(now, s.Shown);
            if (fresh)
            {
                s.Shown = now;
                Show(s, KeyOf(now));
            }
            if (s.Strokes == null && !s.HasGlow) { return; }
            float side = a.Model.FlipH ? -1f : 1f;
            Rect2 rect = a.Model.GetRect();
            Vector2 middle = rect.Position + rect.Size * 0.5f;
            if (s.HasGlow)
            {
                s.Glow.Position = middle;
                s.Glow.Scale = new Vector2(GlowTexel * side, GlowTexel);
            }
            if (s.Strokes == null) { return; }
            s.Clock = (s.Clock + step) % 3600f;
            int tick = (int)(s.Clock / Beat);
            s.Bolts.Scale = new Vector2(side, 1f);
            s.Bolts.Position = new Vector2(middle.X - rect.Size.X * 0.5f * side, middle.Y - rect.Size.Y * 0.5f);
            if (!fresh && tick == s.Tick) { return; }
            s.Tick = tick;
            Shape shape = Draw(s.Strokes, tick);
            Godot.Collections.Array arrays = new Godot.Collections.Array();
            arrays.Resize((int)Mesh.ArrayType.Max);
            arrays[(int)Mesh.ArrayType.Vertex] = shape.Points.ToArray();
            arrays[(int)Mesh.ArrayType.Color] = shape.Colours.ToArray();
            arrays[(int)Mesh.ArrayType.Index] = shape.Corners.ToArray();
            s.Mesh.ClearSurfaces();
            s.Mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
        }

        // his aura goes away (another character's turn at the sprite, death, the fight's end): the effects go with it
        public static void Drop(VegetaAura.Aura a)
        {
            State s = a.Ego;
            a.Ego = null;
            if (s == null) { return; }
            if (GodotObject.IsInstanceValid(s.Bolts)) { s.Bolts.QueueFree(); }
            if (GodotObject.IsInstanceValid(s.Glow)) { s.Glow.QueueFree(); }
        }

        // the picture's name without folder and stem ("ultra_ego_block_pose") when it has bolts or a glow, else null
        private static string KeyOf(Texture2D picture)
        {
            string path = picture == null ? null : picture.ResourcePath;
            if (string.IsNullOrEmpty(path) || !path.StartsWith(Dir + Stem, StringComparison.Ordinal) || !path.EndsWith(".png", StringComparison.Ordinal)) { return null; }
            string key = path.Substring(Dir.Length + Stem.Length, path.Length - Dir.Length - Stem.Length - 4);
            return VegetaEgoFxData.Bolts.ContainsKey(key) || VegetaEgoFxData.Moved.ContainsKey(key) || VegetaEgoFxData.Glows.ContainsKey(key) ? key : null;
        }

        private static State Make(Sprite2D model)
        {
            State s = new State();
            s.Tick = -1;
            s.Mesh = new ArrayMesh();
            s.Bolts = new MeshInstance2D();
            s.Bolts.Name = "VegetaEgoBolts";
            s.Bolts.Mesh = s.Mesh;
            s.Bolts.ZIndex = 2;                  // over the front layer of his aura, like Super Saiyan 2's lightning
            s.Glow = new Sprite2D();
            s.Glow.Name = "VegetaEgoGlow";
            s.Glow.ShowBehindParent = true;
            s.Glow.TextureFilter = CanvasItem.TextureFilterEnum.Linear;
            if (s_shader == null) { s_shader = new Shader(); s_shader.Code = GlowCode; }
            s.GlowLook = new ShaderMaterial();
            s.GlowLook.Shader = s_shader;
            s.Glow.Material = s.GlowLook;
            s.Bolts.Visible = false;
            s.Glow.Visible = false;
            model.AddChild(s.Glow);
            model.AddChild(s.Bolts);
            return s;
        }

        private static void Show(State s, string key)
        {
            s.Strokes = key == null ? null : StrokesFor(key);
            s.Bolts.Visible = s.Strokes != null;
            float[] reach;
            Texture2D map = null;
            if (key != null && VegetaEgoFxData.Glows.TryGetValue(key, out reach))
            {
                map = MapFor(key);
                s.GlowLook.SetShaderParameter("reach", reach[0]);
                s.GlowLook.SetShaderParameter("extra", reach[1]);
            }
            s.HasGlow = map != null;
            s.Glow.Visible = s.HasGlow;
            if (s.HasGlow) { s.Glow.Texture = map; }
        }

        private static Texture2D MapFor(string key)
        {
            Texture2D map;
            if (s_maps.TryGetValue(key, out map)) { return map; }
            string file = GlowDir + key + ".png";
            byte[] bytes = FileAccess.FileExists(file) ? FileAccess.GetFileAsBytes(file) : null;
            Image picture = new Image();
            if (bytes != null && bytes.Length > 0 && picture.LoadPngFromBuffer(bytes) == Error.Ok) { map = ImageTexture.CreateFromImage(picture); }
            else { GD.PrintErr("[Vegeta][Vfx] missing glow map " + file); }
            s_maps[key] = map;
            return map;
        }

        // ------------------------------------------------------------ the bolts
        public static List<Stroke> StrokesFor(string key)
        {
            List<Stroke> list;
            if (s_strokes.TryGetValue(key, out list)) { return list; }
            string text;
            KeyValuePair<string, float[]> moved;
            if (VegetaEgoFxData.Bolts.TryGetValue(key, out text)) { list = Read(text); }
            else if (VegetaEgoFxData.Moved.TryGetValue(key, out moved))
            {
                float[] m = moved.Value;
                list = new List<Stroke>();
                foreach (Stroke from in StrokesFor(moved.Key))
                {
                    Stroke to = new Stroke();
                    to.Kind = from.Kind; to.Mark = from.Mark; to.Half = from.Half;
                    to.Points = new Vector2[from.Points.Length];
                    for (int i = 0; i < to.Points.Length; i++)
                    {
                        Vector2 p = from.Points[i];
                        to.Points[i] = new Vector2(m[0] * p.X + m[1] * p.Y + m[2], m[3] * p.X + m[4] * p.Y + m[5]);
                    }
                    list.Add(to);
                }
            }
            s_strokes[key] = list;
            return list;
        }

        private static List<Stroke> Read(string text)
        {
            List<Stroke> list = new List<Stroke>();
            foreach (string part in text.Split(';'))
            {
                string[] w = part.Split(' ');
                Stroke s = new Stroke();
                s.Kind = w[0][0];
                s.Mark = int.Parse(w[0].Substring(1), CultureInfo.InvariantCulture);
                s.Half = Number(w[1]);
                s.Points = new Vector2[(w.Length - 2) / 2];
                for (int i = 0; i < s.Points.Length; i++) { s.Points[i] = new Vector2(Number(w[2 + 2 * i]), Number(w[3 + 2 * i])); }
                list.Add(s);
            }
            return list;
        }

        private static float Number(string s) { return float.Parse(s, CultureInfo.InvariantCulture); }

        // the bolts at one beat; the same beat always gives the same shape (all strokes of one mark bend together, so forks stay on their bolt)
        public static Shape Draw(List<Stroke> strokes, int tick)
        {
            Shape shape = new Shape();
            List<Vector2[]> lines = new List<Vector2[]>();
            float[] halves = new float[strokes.Count];
            for (int k = 0; k < strokes.Count; k++)
            {
                Stroke s = strokes[k];
                int beat = tick + s.Mark, form = beat / 2;
                Random bend = new Random(1000 * s.Mark + form), kink = new Random(7919 * (k + 1) + form);
                float[] f = new float[4];
                for (int i = 0; i < 4; i++) { f[i] = Between(bend, 0.022f, 0.034f) * (bend.Next(2) == 0 ? -1f : 1f); }
                float p0 = Between(bend, 0f, Mathf.Tau), p1 = Between(bend, 0f, Mathf.Tau), jump = s.Kind == 's' ? 13f : 27f;
                Vector2[] q = Jagged(s, kink);
                for (int i = 0; i < q.Length; i++)
                {
                    Vector2 v = q[i];
                    q[i] = v + jump * new Vector2(Mathf.Sin(v.X * f[0] + v.Y * f[1] + p0), Mathf.Sin(v.X * f[2] + v.Y * f[3] + p1));
                }
                halves[k] = s.Half * (beat % 2 == 0 ? 1.15f : 0.93f) * Between(bend, 0.94f, 1.08f);
                lines.Add(q);
            }
            for (int layer = 0; layer < 4; layer++)
            {
                for (int k = 0; k < lines.Count; k++) { Strip(shape, lines[k], halves[k], strokes[k].Kind, layer); }
            }
            return shape;
        }

        private static float Between(Random r, float a, float b) { return a + (float)r.NextDouble() * (b - a); }

        // a long straight piece gets one kink, the ends are drawn out to points
        private static Vector2[] Jagged(Stroke s, Random r)
        {
            if (s.Kind == 's') { return (Vector2[])s.Points.Clone(); }
            List<Vector2> o = new List<Vector2>();
            o.Add(s.Points[0]);
            for (int i = 1; i < s.Points.Length; i++)
            {
                Vector2 a = s.Points[i - 1], b = s.Points[i], d = b - a;
                if (d.Length() > 95f) { o.Add(a + d * Between(r, 0.4f, 0.6f) + new Vector2(-d.Y, d.X) * (r.Next(2) == 0 ? -1f : 1f) * Between(r, 0.07f, 0.12f)); }
                o.Add(b);
            }
            int n = o.Count;
            if (n < 2) { return o.ToArray(); }
            Vector2 tail = (o[n - 1] - o[n - 2]).Normalized() * 16f, head = (o[0] - o[1]).Normalized() * 16f;
            o[n - 1] += tail;
            if (s.Kind == 'm') { o[0] += head; }
            return o.ToArray();
        }

        // one layer of one stroke: 0 soft halo, 1 dark edge, 2 body, 3 bright core; soft outer rim = smooth edges at any size
        private static void Strip(Shape shape, Vector2[] line, float half, char kind, int layer)
        {
            float[] at = new float[line.Length];
            for (int i = 1; i < line.Length; i++) { at[i] = at[i - 1] + line[i].DistanceTo(line[i - 1]); }
            float all = at[line.Length - 1];
            if (all < 1f) { return; }
            List<float> stops = new List<float>(at);
            for (int i = 1; i < 8; i++) { stops.Add(all * i / 8f); }
            stops.Sort();
            for (int i = stops.Count - 1; i > 0; i--) { if (stops[i] - stops[i - 1] < 0.5f) { stops.RemoveAt(i); } }
            int n = stops.Count;
            if (n < 2) { return; }
            Vector2[] p = new Vector2[n];
            for (int i = 0, seg = 0; i < n; i++)
            {
                while (seg < line.Length - 2 && stops[i] > at[seg + 1]) { seg++; }
                p[i] = line[seg].Lerp(line[seg + 1], Mathf.Clamp((stops[i] - at[seg]) / Mathf.Max(at[seg + 1] - at[seg], 0.001f), 0f, 1f));
            }
            Color colour = layer == 0 ? Halo : (layer == 1 ? Edge : (layer == 2 ? Body : Core));
            Color clear = new Color(colour, 0f);
            int first = shape.Points.Count;
            for (int i = 0; i < n; i++)
            {
                Vector2 before = i > 0 ? (p[i] - p[i - 1]).Normalized() : (p[1] - p[0]).Normalized();
                Vector2 after = i < n - 1 ? (p[i + 1] - p[i]).Normalized() : before;
                Vector2 nb = new Vector2(-before.Y, before.X), na = new Vector2(-after.Y, after.X), mid = (nb + na).Normalized();
                if (mid.LengthSquared() < 0.5f) { mid = na; }
                mid /= Mathf.Max(mid.Dot(na), 0.62f);
                float f = stops[i] / all, k = half * (kind == 'f' ? Mathf.Pow(Mathf.Max(1f - f, 0f), 0.8f) : Mathf.Min(1f, Mathf.Min(f, 1f - f) / 0.42f));
                float rim = 7f * Mathf.Min(1f, k / half * 3f), solid, outer, strength = 1f;
                if (layer == 0) { solid = k + rim * 0.3f; outer = k + rim * 3.3f; strength = 0.45f; }
                else
                {
                    float w = layer == 1 ? k + rim : (layer == 2 ? k : k * 0.38f);
                    solid = Mathf.Max(w - 2.5f, 0f); outer = w <= 0.01f ? 0f : w + 2.5f; strength = Mathf.Min(1f, w / 2.5f);
                }
                Color full = new Color(colour, strength);
                shape.Points.Add(p[i] + mid * outer); shape.Colours.Add(clear);
                shape.Points.Add(p[i] + mid * solid); shape.Colours.Add(full);
                shape.Points.Add(p[i] - mid * solid); shape.Colours.Add(full);
                shape.Points.Add(p[i] - mid * outer); shape.Colours.Add(clear);
                if (i == 0) { continue; }
                int b = first + 4 * i, a = b - 4;
                for (int j = 0; j < 3; j++)
                {
                    shape.Corners.Add(a + j); shape.Corners.Add(a + j + 1); shape.Corners.Add(b + j);
                    shape.Corners.Add(b + j); shape.Corners.Add(a + j + 1); shape.Corners.Add(b + j + 1);
                }
            }
        }

        // ------------------------------------------------------------ the glow
        private const string GlowCode = @"shader_type canvas_item;
render_mode unshaded;
uniform float reach = 30.0;
uniform float extra = 56.0;
float hash(vec2 p) { uvec2 hc_at = uvec2(ivec2(vec2(p.x, mod(p.y, 64.0)) + 0.5)); uint hc_n = hc_at.x * 374761393u + hc_at.y * 668265263u; hc_n = (hc_n ^ (hc_n >> 13u)) * 1274126177u; hc_n = hc_n ^ (hc_n >> 16u); return float(hc_n & 16777215u) / 16777216.0; }
float noise(vec2 p) {
    vec2 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f);
    return mix(mix(hash(i), hash(i + vec2(1.0, 0.0)), f.x), mix(hash(i + vec2(0.0, 1.0)), hash(i + vec2(1.0, 1.0)), f.x), f.y);
}
void fragment() {
    vec2 size = vec2(textureSize(TEXTURE, 0)) * 8.0;
    vec2 at = UV * size - 160.0;
    vec4 m = texture(TEXTURE, UV);
    float away = m.r * 200.0, t = mod(TIME, 1536.0) * 0.8333;
    float v = noise(vec2(at.x / 62.0 + 3.0, at.y / 170.0 + t * 2.1)) * 0.75 + noise(vec2(at.x / 30.0 + 9.0, at.y / 95.0 + t * 3.2)) * 0.36;
    v = clamp(0.5 + (v - 0.555) * 1.5, 0.0, 1.0);
    float r = (reach + extra * 1.25 * pow(v, 1.7)) * m.g;
    float s = mix(-40.0, r - away, smoothstep(0.0, 0.05, m.g));
    float w = TIME * 3.27;
    vec2 sway = vec2(sin(w + m.a * 3.0), 0.5 * cos(w + m.a * 2.4)) * 16.0 * m.a;
    s = max(s, texture(TEXTURE, UV - sway / size).b * 100.0 - 60.0);
    float e = max(0.8, fwidth(s) * 0.7);
    float rim = smoothstep(-e, e, s + 7.0), body = smoothstep(-e, e, s);
    float pale = clamp((s - r * 0.52 - 6.0) / 14.0 + 0.5, 0.0, 1.0) * step(away, r * 0.5) * m.g;
    float far = smoothstep(-34.0, -5.0, s) * 0.45;
    vec3 c = mix(vec3(0.588, 0.157, 1.0), vec3(0.345, 0.0, 0.627), rim);
    c = mix(c, vec3(0.886, 0.157, 1.0), body);
    c = mix(c, vec3(1.0, 0.69, 1.0), pale * 0.8);
    COLOR = vec4(c, (1.0 - (1.0 - far) * (1.0 - rim)) * COLOR.a);
}
";
    }
}
