using System;
using System.Collections.Generic;
using Godot;

namespace VegetaMod.VegetaCode.Characters
{
    // The Destroyer's purple flames, drawn live.
    // They hang on his sprite like VegetaEgoFx, driven by his aura (VegetaAura.Frame).
    public static class VegetaDestroyerWisps
    {
        public sealed class State
        {
            public MeshInstance2D Behind, Front;
            public ArrayMesh BehindMesh, FrontMesh;
            public Sprite2D Glow;
            public ShaderMaterial Look, GlowLook;
            public Texture2D Shown;
            public short[] Goal;
            public float[] Now;
            public float Clock, Wait;
        }

        // one layer of flames: triangles with their place in the shape map; colour = how far burnt, which flame, unused, strength
        public sealed class Sheet
        {
            public readonly List<Vector2> Points = new List<Vector2>();
            public readonly List<Vector2> Map = new List<Vector2>();
            public readonly List<Color> Colours = new List<Color>();
            public readonly List<int> Corners = new List<int>();
        }

        private const string Stem = "res://Vegeta/Images/Charui/vegeta_combat_model_", MapFile = "res://Vegeta/Images/Vfx/vegeta_destroyer_flames.png";
        private const float Beat = 1f / 40f;
        private const float Texel = 1.9f / 1.5f;     // picture px per texel of the shape map at the old art's size
        private const int Levels = 10, Circling = 9, Loose = 11;
        private static readonly int Backs = VegetaDestroyerWispsData.Back.GetLength(0), Fronts = VegetaDestroyerWispsData.Front.GetLength(0), Longs = VegetaDestroyerWispsData.Long.GetLength(0);
        private static readonly int Body = 2 * (Backs + Fronts), Numbers = Body + 2 + 2 * Levels;
        private static Texture2D s_map;
        private static bool s_noMap;
        private static Shader s_shader, s_glow;

        public static void Frame(VegetaAura.Aura a, float step)
        {
            Texture2D now = a.Model.Texture;
            State s = a.Wisps;
            if (s == null)
            {
                if (GoalOf(now) == null || !HaveMap()) { return; }
                s = a.Wisps = Make(a.Model);
            }
            if (!GodotObject.IsInstanceValid(s.Behind) || !GodotObject.IsInstanceValid(s.Front) || !GodotObject.IsInstanceValid(s.Glow)) { a.Wisps = null; return; }
            Rect2 rect = a.Model.GetRect();
            if (!ReferenceEquals(now, s.Shown))
            {
                s.Shown = now;
                s.Goal = GoalOf(now);
                s.Behind.Visible = s.Front.Visible = s.Glow.Visible = s.Goal != null;
                if (s.Goal == null) { s.Now = null; }
                else
                {
                    s.Glow.Texture = now;
                    s.GlowLook.SetShaderParameter("size", rect.Size);
                }
            }
            s.Clock = (s.Clock + step) % 3600f;
            if (s.Goal == null) { return; }
            float side = a.Model.FlipH ? -1f : 1f;
            s.Behind.Scale = s.Front.Scale = new Vector2(side, 1f);
            s.Behind.Position = s.Front.Position = new Vector2(rect.Position.X + rect.Size.X * 0.5f, rect.Position.Y);
            s.Glow.Position = rect.Position + rect.Size * 0.5f;
            s.Glow.FlipH = a.Model.FlipH;
            s.Look.SetShaderParameter("now", s.Clock);
            s.GlowLook.SetShaderParameter("now", s.Clock);
            s.Wait += step;
            if (s.Now != null && s.Wait < Beat) { return; }
            Follow(ref s.Now, s.Goal, s.Wait);
            s.Wait = 0f;
            Sheet behind = new Sheet(), front = new Sheet();
            Draw(s.Now, s.Clock, behind, front);
            Fill(s.BehindMesh, behind);
            Fill(s.FrontMesh, front);
        }

        public static void Drop(VegetaAura.Aura a)
        {
            State s = a.Wisps;
            a.Wisps = null;
            if (s == null) { return; }
            if (GodotObject.IsInstanceValid(s.Behind)) { s.Behind.QueueFree(); }
            if (GodotObject.IsInstanceValid(s.Front)) { s.Front.QueueFree(); }
            if (GodotObject.IsInstanceValid(s.Glow)) { s.Glow.QueueFree(); }
        }

        private static short[] GoalOf(Texture2D picture)
        {
            string path = picture == null ? null : picture.ResourcePath;
            if (string.IsNullOrEmpty(path) || !path.StartsWith(Stem, StringComparison.Ordinal) || !path.EndsWith(".png", StringComparison.Ordinal)) { return null; }
            short[] goal;
            return VegetaDestroyerWispsData.Places.TryGetValue(path.Substring(Stem.Length, path.Length - Stem.Length - 4), out goal) && goal.Length == Numbers ? goal : null;
        }

        private static bool HaveMap()
        {
            if (s_map != null && GodotObject.IsInstanceValid(s_map)) { return true; }
            if (s_noMap) { return false; }
            byte[] bytes = FileAccess.FileExists(MapFile) ? FileAccess.GetFileAsBytes(MapFile) : null;
            Image picture = new Image();
            if (bytes != null && bytes.Length > 0 && picture.LoadPngFromBuffer(bytes) == Error.Ok) { s_map = ImageTexture.CreateFromImage(picture); return true; }
            s_noMap = true;
            GD.PrintErr("[Vegeta][Vfx] missing flame shapes " + MapFile);
            return false;
        }

        // the flames glide to the next pose instead of jumping with the picture
        public static void Follow(ref float[] now, short[] goal, float step)
        {
            float part = now == null ? 1f : 1f - Mathf.Exp(-14f * step);
            if (now == null) { now = new float[goal.Length]; }
            for (int i = 0; i < goal.Length; i++) { now[i] += (goal[i] - now[i]) * part; }
        }

        private static State Make(Sprite2D model)
        {
            State s = new State();
            if (s_shader == null) { s_shader = new Shader(); s_shader.Code = FlameCode; }
            if (s_glow == null) { s_glow = new Shader(); s_glow.Code = GlowCode; }
            s.Look = new ShaderMaterial();
            s.Look.Shader = s_shader;
            s.GlowLook = new ShaderMaterial();
            s.GlowLook.Shader = s_glow;
            s.Glow = new Sprite2D();
            s.Glow.Name = "VegetaDestroyerGlow";
            s.Glow.Material = s.GlowLook;
            s.Glow.ShowBehindParent = true;
            s.BehindMesh = new ArrayMesh();
            s.FrontMesh = new ArrayMesh();
            s.Behind = Layer("VegetaDestroyerFlamesBehind", s.BehindMesh, s.Look);
            s.Behind.ShowBehindParent = true;
            s.Front = Layer("VegetaDestroyerFlamesFront", s.FrontMesh, s.Look);
            s.Front.ZIndex = 2;                  // over the front layer of his aura, like Ultra Ego's bolts
            s.Behind.Visible = s.Front.Visible = s.Glow.Visible = false;
            model.AddChild(s.Glow);
            model.AddChild(s.Behind);
            model.AddChild(s.Front);
            return s;
        }

        private static MeshInstance2D Layer(string name, ArrayMesh mesh, ShaderMaterial look)
        {
            MeshInstance2D m = new MeshInstance2D();
            m.Name = name;
            m.Mesh = mesh;
            m.Texture = s_map;
            m.TextureFilter = CanvasItem.TextureFilterEnum.Linear;
            m.Material = look;
            return m;
        }

        private static void Fill(ArrayMesh mesh, Sheet sheet)
        {
            mesh.ClearSurfaces();
            if (sheet.Corners.Count == 0) { return; }
            Vector2 size = s_map.GetSize();
            Vector2[] places = sheet.Map.ToArray();
            for (int i = 0; i < places.Length; i++) { places[i] /= size; }
            Godot.Collections.Array arrays = new Godot.Collections.Array();
            arrays.Resize((int)Mesh.ArrayType.Max);
            arrays[(int)Mesh.ArrayType.Vertex] = sheet.Points.ToArray();
            arrays[(int)Mesh.ArrayType.TexUV] = places;
            arrays[(int)Mesh.ArrayType.Color] = sheet.Colours.ToArray();
            arrays[(int)Mesh.ArrayType.Index] = sheet.Corners.ToArray();
            mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
        }

        // ------------------------------------------------------------ the flames at one moment, in picture px from the middle of the top edge
        public static void Draw(float[] him, float time, Sheet behind, Sheet front)
        {
            for (int i = 0; i < Backs; i++) { Burn(behind, him[Body + 1], VegetaDestroyerWispsData.Back, i, new Vector2(him[2 * i], him[2 * i + 1]), 0f, 1.12f + 0.5f * (1f - Smooth(0.2f, 0.65f, (him[2 * i + 1] - him[Body]) / (him[Body + 1] - him[Body]))), i, time); }
            for (int i = 0; i < Fronts; i++) { Burn(front, him[Body + 1], VegetaDestroyerWispsData.Front, i, new Vector2(him[2 * (Backs + i)], him[2 * (Backs + i) + 1]), Mathf.DegToRad(VegetaDestroyerWispsData.Turned[i, 0]), VegetaDestroyerWispsData.Turned[i, 1], 20 + i, time); }
            for (int i = 0; i < Loose; i++) { Wisp(i < 3 ? front : behind, him, i, time); }
            for (int i = 0; i < Circling; i++) { Circle(him, time, i, behind, front); }
        }

        private static float Chance(int i, int k)
        {
            double v = Math.Sin(i * 12.9898 + k * 78.233) * 43758.5453;
            return (float)(v - Math.Floor(v));
        }

        private static float Smooth(float a, float b, float x)
        {
            x = Mathf.Clamp((x - a) / (b - a), 0f, 1f);
            return x * x * (3f - 2f * x);
        }

        // one flame of the old art at its place: burns in, sways and rises, burns away, comes back a little turned
        private static void Burn(Sheet sheet, float floor, short[,] cells, int cell, Vector2 at, float turned, float big, int id, float time)
        {
            const int across = 4, down = 7;
            float life = time / (1.7f + 0.9f * Chance(id, 1)) + Chance(id, 2);
            int turn = Mathf.FloorToInt(life), s = id * 7 + turn % 512 * 3;
            float k = life - turn, burnt = Mathf.Max(1f - Smooth(0f, 0.2f, k), Smooth(0.62f, 1f, k)), seed = Chance(s, 4);
            turned += 0.36f * (Chance(s, 3) - 0.5f);
            big *= Texel * (0.92f + 0.22f * Chance(s, 5) + 0.12f * k);
            at += new Vector2(0f, 26f - 95f * k);
            Vector2 half = new Vector2(cells[cell, 2], cells[cell, 3]) * 0.5f, middle = new Vector2(cells[cell, 0], cells[cell, 1]) + half;
            at.Y = Mathf.Min(at.Y, floor + 8f - (half.Y - 39f) * big);                               // nothing burns under his feet (his health bar)
            Color c = new Color(burnt, seed, 0f, 1f);
            int first = sheet.Points.Count;
            for (int y = 0; y <= down; y++)
            {
                for (int x = 0; x <= across; x++)
                {
                    Vector2 q = new Vector2(half.X * (2f * x / across - 1f), half.Y * (2f * y / down - 1f)), p = (q * big).Rotated(turned);
                    float rise = 1f - 0.55f * y / down;                                              // the upper end sways most
                    p += new Vector2(20f * Mathf.Sin(p.Y / 78f + time * 4.4f + seed * 40f), 9f * Mathf.Sin(p.X / 70f + time * 5.1f + seed * 23f)) * rise;
                    sheet.Points.Add(at + p); sheet.Map.Add(middle + q); sheet.Colours.Add(c);
                }
            }
            Weave(sheet, first, across, down);
        }

        // a tongue of fire that tears loose at his side, shoulders or hair and drifts up as it burns away
        private static void Wisp(Sheet sheet, float[] him, int i, float time)
        {
            const int across = 3, down = 6;
            float life = time / (1.9f + 0.7f * Chance(i, 21)) + i * 0.618f;
            int turn = Mathf.FloorToInt(life), s = 500 + i * 13 + turn % 512 * 7, cell = 7 + (i + turn % 512) % (Backs - 7);
            float k = life - turn, seed = Chance(s, 4), burnt = Mathf.Max(1f - Smooth(0f, 0.12f, k), 0.92f * Smooth(0.35f, 1f, k));
            float level = i < 3 ? 0.02f + 0.06f * Chance(s, 1) : 0.05f + 0.55f * Chance(s, 1), place = Mathf.Clamp(level * Levels - 0.5f, 0f, Levels - 1.001f);
            int low = (int)place, m = Body + 2 + 2 * low;
            float middle = Mathf.Lerp(him[m], him[m + 2], place - low), wide = Mathf.Lerp(him[m + 1], him[m + 3], place - low), side = Chance(s, 2) < 0.5f ? -1f : 1f;
            Vector2 at = new Vector2(middle + side * (i < 3 ? 0.4f : 1f) * wide * (0.8f + 0.5f * Chance(s, 3)) + side * 110f * k + 34f * Mathf.Sin(k * 7f + seed * 20f), him[Body] + (him[Body + 1] - him[Body]) * level - 60f - 640f * Mathf.Pow(k, 0.85f));
            Vector2 half = new Vector2(VegetaDestroyerWispsData.Back[cell, 2], VegetaDestroyerWispsData.Back[cell, 3]) * 0.5f, centre = new Vector2(VegetaDestroyerWispsData.Back[cell, 0], VegetaDestroyerWispsData.Back[cell, 1]) + half;
            float big = Texel * (0.85f + 0.35f * Chance(s, 5)) * (1f - 0.30f * k), turned = side * 0.35f * k + 0.4f * (Chance(s, 6) - 0.5f);
            Color c = new Color(burnt, seed, 0f, 1f - Smooth(0.85f, 1f, k));
            int first = sheet.Points.Count;
            for (int y = 0; y <= down; y++)
            {
                for (int x = 0; x <= across; x++)
                {
                    Vector2 q = new Vector2(half.X * (2f * x / across - 1f), half.Y * (2f * y / down - 1f)), p = new Vector2(q.X * (1f - 0.25f * k), q.Y * (1f + 0.45f * k)) * big;
                    p.X += 26f * Mathf.Sin(p.Y / 80f + time * 4.6f + seed * 40f);
                    sheet.Points.Add(at + p.Rotated(turned)); sheet.Map.Add(centre + q); sheet.Colours.Add(c);
                }
            }
            Weave(sheet, first, across, down);
        }

        private static void Weave(Sheet sheet, int first, int across, int down)
        {
            for (int y = 0; y < down; y++)
            {
                for (int x = 0; x < across; x++)
                {
                    int a = first + y * (across + 1) + x, b = a + across + 1;
                    sheet.Corners.Add(a); sheet.Corners.Add(a + 1); sheet.Corners.Add(b);
                    sheet.Corners.Add(b); sheet.Corners.Add(a + 1); sheet.Corners.Add(b + 1);
                }
            }
        }

        // a long flame that climbs round him like a band: each piece of it lies behind him or in front of him
        private static void Circle(float[] him, float time, int i, Sheet behind, Sheet front)
        {
            const int along = 40, down = 5;
            float life = time / 4.4f + i / (float)Circling;
            int turn = Mathf.FloorToInt(life), s = 200 + i * 11 + turn % 512 * 5, cell = (turn + i) % Longs;
            float k = life - turn, first = Mathf.Tau * (i * 0.618f + turn % 512 * 0.31f + 0.12f * Chance(s, 1)), seed = Chance(s, 2);
            float burnt = Mathf.Max(1f - Smooth(0f, 0.12f, k), Smooth(0.88f, 1f, k)), top = him[Body], tall = him[Body + 1] - top;
            float length = cells(cell, 2), height = cells(cell, 3);
            // three of the nine break away near the end and stream off over his head
            bool free = i % 3 == 2;
            float off = free ? Smooth(0.35f, 0.85f, k) : 0f, climb = free ? 1.55f : 0.93f;
            Vector2[,] p = new Vector2[along + 1, down + 1];
            float[] depth = new float[along + 1], seen = new float[along + 1];
            for (int x = 0; x <= along; x++)
            {
                float u = x / (float)along, round = first + Mathf.Tau * 1.6f * k - (2.4f - 1.5f * off) * u, level = 0.95f - climb * k + (0.09f + 0.26f * off) * u;
                float place = Mathf.Clamp(level * Levels - 0.5f, 0f, Levels - 1.001f);
                int low = (int)place, m = Body + 2 + 2 * low;
                float middle = Mathf.Lerp(him[m], him[m + 2], place - low), wide = Mathf.Lerp(him[m + 1], him[m + 3], place - low);
                depth[x] = Mathf.Sin(round);
                seen[x] = depth[x] > 0f ? Mathf.Max(Smooth(0.35f, 0.43f, level), Smooth(0.06f, -0.04f, level)) : 1f;                          // his face stays free
                float slim = 0.16f + 0.84f * Mathf.Lerp(Mathf.Pow(Mathf.Abs(depth[x]), 0.75f), 1f, off);                    // narrow where it turns the corner at his side
                for (int y = 0; y <= down; y++)
                {
                    float v = (y / (float)down - 0.5f) * height * Texel * 1.5f * (1f + 0.12f * depth[x]) * slim;
                    p[x, y] = new Vector2(middle + (wide * 1.1f + 70f) * (1f - 0.35f * off) * Mathf.Cos(round), top + tall * level + 78f * depth[x] - 40f + v + 16f * Mathf.Sin(u * 11f - time * 5f + seed * 30f));
                }
            }
            if (off > 0f)                                                                            // it stands up as it leaves: its width turns with it
            {
                Vector2[] line = new Vector2[along + 1];
                for (int x = 0; x <= along; x++) { line[x] = (p[x, 0] + p[x, down]) * 0.5f; }
                float[] tilt = new float[along + 1];
                float mean = 0f;
                for (int x = 0; x <= along; x++)
                {
                    tilt[x] = (line[Math.Min(along, x + 4)] - line[Math.Max(0, x - 4)]).Angle();
                    if (x > 0) { tilt[x] = tilt[x - 1] + Mathf.Wrap(tilt[x] - tilt[x - 1], -Mathf.Pi, Mathf.Pi); }      // no jump along the band
                    mean += tilt[x] / (along + 1);
                }
                float half = Mathf.Pi * Mathf.Round(mean / Mathf.Pi);
                for (int x = 0; x <= along; x++)
                {
                    for (int y = 0; y <= down; y++) { p[x, y] = line[x] + (p[x, y] - line[x]).Rotated((tilt[x] - half) * off); }
                }
            }
            for (int x = 0; x < along; x++)
            {
                Sheet sheet = depth[x] + depth[x + 1] > 0f ? front : behind;
                int b = sheet.Points.Count;
                for (int e = 0; e < 2; e++)
                {
                    for (int y = 0; y <= down; y++)
                    {
                        sheet.Points.Add(p[x + e, y]);
                        sheet.Map.Add(new Vector2(cells(cell, 0) + 1f + (length - 2f) * (x + e) / along, cells(cell, 1) + 1f + (height - 2f) * y / down));
                        sheet.Colours.Add(new Color(burnt, seed, 0f, seen[x + e] * Mathf.Max(off, Smooth(0f, 0.3f, Mathf.Abs(depth[x + e])))));
                    }
                }
                for (int y = 0; y < down; y++)
                {
                    int a = b + y, c = a + down + 1;
                    sheet.Corners.Add(a); sheet.Corners.Add(c); sheet.Corners.Add(a + 1);
                    sheet.Corners.Add(a + 1); sheet.Corners.Add(c); sheet.Corners.Add(c + 1);
                }
            }
        }

        private static float cells(int cell, int k) { return VegetaDestroyerWispsData.Long[cell, k]; }

        // the shape map holds (distance to the edge) / 48 + 0.5 in texels; the edge licks along moving noise and burns back
        private const string FlameCode = @"shader_type canvas_item;
render_mode unshaded;
uniform float now = 0.0;
varying vec4 flame;
" + VegetaMod.VegetaCode.Presentation.VegetaKiMoves.Corner + @"float hash(vec2 p) { return fract(sin(dot(p, vec2(12.9898, 78.233))) * 43758.5453); }
float noise(vec2 p) {
    vec2 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f);
    return mix(mix(hc(i), hc(i + vec2(1.0, 0.0)), f.x), mix(hc(i + vec2(0.0, 1.0)), hc(i + vec2(1.0, 1.0)), f.x), f.y);
}
void vertex() { flame = COLOR; }
void fragment() {
    vec2 size = vec2(textureSize(TEXTURE, 0)), q = UV * size;
    float own = flame.g * 37.0, t = mod(now, 300.0);
    vec2 slow = vec2(noise(q / 26.0 + vec2(own, t * 1.9)), noise(q / 26.0 + vec2(own + 19.0, t * 1.9 + 7.0))) - 0.5;
    float fast = noise(q / 11.0 + vec2(own * 0.7, t * 3.4)) - 0.5;
    float s = (texture(TEXTURE, (q + slow * 16.0 + fast * 4.0) / size).r - 0.5) * 48.0 - flame.r * 16.0 + fast * 1.5;
    float e = max(0.6, fwidth(q.x) + fwidth(q.y)) * 0.6;
    float cloud = smoothstep(0.42, 0.85, noise(q / 34.0 + vec2(own * 0.4, t * 0.8)));
    vec3 body = mix(vec3(0.63, 0.15, 0.67), vec3(0.95, 0.25, 0.95), cloud);
    vec2 cell = floor(q / 9.0);
    float pick = hash(cell + 0.37), far = length(q - (cell + 0.2 + 0.6 * vec2(hash(cell + 3.1), hash(cell + 7.7))) * 9.0);
    body = mix(body, vec3(1.0, 0.86, 1.0), step(0.74, pick) * smoothstep(1.7, 0.6, far) * (0.45 + 0.4 * sin(t * 5.0 + pick * 90.0)));
    float glow = smoothstep(-21.0, 0.0, s), inside = smoothstep(-e, e, s);
    vec3 c = mix(vec3(0.96, 0.12, 1.0), vec3(0.42, 0.10, 0.74), inside);
    c = mix(c, body, smoothstep(-e, e, s - 2.2));
    c *= vec3(0.60, 0.75, 0.80);   // darker, with the dark wisps of his aura (VegetaGodKiAura)
    COLOR = vec4(c, mix(0.85 * glow * glow * (1.0 - 0.7 * flame.r), 0.96, inside) * flame.a);
}
";

        // the magenta light along his whole outline: his own picture, wider and soft, behind him
        private const string GlowCode = @"shader_type canvas_item;
render_mode unshaded;
uniform float now = 0.0;
uniform vec2 size = vec2(2048.0);
varying vec2 at;
" + VegetaMod.VegetaCode.Presentation.VegetaKiMoves.Corner + @"float noise(vec2 p) {
    vec2 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f);
    return mix(mix(hc(i), hc(i + vec2(1.0, 0.0)), f.x), mix(hc(i + vec2(0.0, 1.0)), hc(i + vec2(1.0, 1.0)), f.x), f.y);
}
void vertex() { vec2 way = sign(UV - 0.5); VERTEX += way * 60.0; at = UV + way * 60.0 / size; }
void fragment() {
    float near = 0.0, mid = 0.0, far = 0.0, t = mod(now, 300.0);
    for (int i = 0; i < 10; i++) {
        vec2 d = vec2(cos(float(i) * 0.6283), sin(float(i) * 0.6283)) / size, a = at + d * 12.0, b = at + d * 25.0, c = at + d * 42.0;
        near += texture(TEXTURE, a).a * step(abs(a.x - 0.5), 0.5) * step(abs(a.y - 0.5), 0.5);
        mid += texture(TEXTURE, b).a * step(abs(b.x - 0.5), 0.5) * step(abs(b.y - 0.5), 0.5);
        far += texture(TEXTURE, c).a * step(abs(c.x - 0.5), 0.5) * step(abs(c.y - 0.5), 0.5);
    }
    float g = near * 0.12 + mid * 0.055 + far * 0.03, beat = 0.72 + 0.5 * noise(vec2(at.x * size.x / 120.0, at.y * size.y / 150.0 + t * 2.4));
    COLOR = vec4(0.576, 0.09, 0.80, min(g * beat, 0.95));
}
";
    }
}
