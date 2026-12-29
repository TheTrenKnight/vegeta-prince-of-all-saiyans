using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using VegetaMod.VegetaCode.Powers;

namespace VegetaMod.VegetaCode.Presentation
{
    // It is part of his aura's own shaders, so it keeps his Ki's strength, his poses and the co-op thinning.
    internal static partial class VegetaEvilAura
    {
        private const float All = 7f;

        // his form's own colour, for the auras with their own look (VegetaGodKiAura's kinds)
        internal const string Mine = "vec3 ev_mine(int k) { return k == 0 ? vec3(1.0, 0.52, 0.12) : k == 1 ? vec3(0.12, 0.80, 1.0) : k == 2 ? vec3(0.16, 0.42, 1.0) : k == 3 ? vec3(0.86, 0.26, 1.0) : vec3(0.56, 0.14, 0.92); }\n";

        // how far every spot is from his body, for the regular aura (VegetaGodKiAura has its own)
        internal const string Far = "uniform sampler2D far : filter_linear, repeat_disable;\n"
            + "float body_far(vec2 p) { vec2 u = (p - pic.xy) / pic.zw; vec2 c = clamp(u, vec2(-0.74), vec2(0.74)); return texture(far, c / 1.5 + 0.5).r * 240.0 - 16.0 + length((u - c) * pic.zw); }\n";

        // 0 .. 1: how many of the seven he has in him
        internal static float Of(Creature c)
        {
            if (c == null || c.IsDead) { return 0f; }
            VegetaBlackStarDragonBallsPower balls = c.GetPower<VegetaBlackStarDragonBallsPower>();
            return balls == null ? 0f : Mathf.Clamp((float)balls.Amount / All, 0f, 1f);
        }

        // the fire stands higher and wider than the aura's own square
        internal static Rect2 Room(Rect2 r, float evil)
        {
            if (evil < 0.01f) { return r; }
            float up = 320f * evil, side = 70f * evil;
            return new Rect2(r.Position.X - side, r.Position.Y - up, r.Size.X + 2f * side, r.Size.Y + up);
        }

        // ------------------------------------------------------------ what is the same for every pixel, once a frame
        private static readonly Vector3[] s_ta = new Vector3[50], s_tb = new Vector3[50], s_bb = new Vector3[8];
        private static readonly Vector4[] s_ba = new Vector4[8];
        private static Texture2D s_noise;

        private static float H1(float i, float k) { float v = Mathf.Sin(i * 127.1f + k * 311.7f) * 43758.5453f; return v - Mathf.Floor(v); }
        private static float S(float a, float b, float x) { x = Mathf.Clamp((x - a) / (b - a), 0f, 1f); return x * x * (3f - 2f * x); }

        // <sty>: 0 the regular aura, 1 as in the show, 3 wisps; <wide>, <high>: his outline's half width at the hips and its height; <grow>: how far his Ki pushes it out; <own>: his own aura's square
        internal static void Feed(ShaderMaterial m, float t, float evil, int sty, float wide, float high, float grow, Rect2 own)
        {
            m.SetShaderParameter("evil", evil);
            if (evil < 0.01f) { return; }
            float k = Mathf.Pow(evil, 1.15f), size = sty == 3 ? Mathf.Lerp(0.30f, 0.78f, S(0.15f, 0.85f, evil)) : 1f;
            float len = 345f * Mathf.Lerp(0.42f, 1f, k) * size, thick = 33f * Mathf.Lerp(0.55f, 1f, k), side = (wide * 0.84f + grow * 0.6f + Mathf.Lerp(0f, 32f, k)) * size;
            Tongues(0, 20, 3f, t, len, thick, side, high, 0.85f, 0.06f);
            Tongues(20, 17, 23f, t, len * 0.70f, thick * 0.72f, side * 0.76f, high * 0.9f, 1.10f, 0.048f);
            Tongues(37, 13, 43f, t, len * 0.44f, thick * 0.46f, side * 0.50f, high * 0.85f, 1.45f, 0.036f);
            Bolts(t, wide + 14f, high, Mathf.Floor(evil * All + 0.5f) >= 3f ? 1f + Mathf.Floor((evil * All - 2.5f) / 1.5f) : 0f);
            if (s_noise == null || !GodotObject.IsInstanceValid(s_noise)) { s_noise = Noise(); }
            m.SetShaderParameter("ev_own", new Vector4(own.Position.X, own.Position.Y, own.End.X, own.End.Y)); m.SetShaderParameter("ev_nz", s_noise); m.SetShaderParameter("ev_ln", new Vector4(len, thick * 0.42f, 0f, 0f));
            m.SetShaderParameter("ev_ta", s_ta); m.SetShaderParameter("ev_tb", s_tb); m.SetShaderParameter("ev_ba", s_ba); m.SetShaderParameter("ev_bb", s_bb);
        }

        // the tongues of flame: each is born, grows, tears off and starts again somewhere else
        private static void Tongues(int from, int n, float seed, float t, float len, float thick, float side, float high, float speed, float lean)
        {
            for (int i = 0; i < n; i++)
            {
                float y = t * speed * (0.75f + 0.5f * H1(i, seed)) + H1(i, seed + 1f), c = Mathf.Floor(y);
                y -= c;
                float u = (i + 0.1f + 0.8f * H1(i + c * 31f, seed + 2f)) / n * 2f - 1f;
                u *= 0.55f + 0.45f * Mathf.Abs(u);
                float mid = 1f - u * u, up = H1(i + c * 13f, seed + 4f), grow = S(0f, 0.28f, y) * (1f - S(0.66f, 1f, y));
                float l = len * (0.60f + 0.40f * H1(i + c * 17f, seed + 3f)) * (0.42f + 0.62f * mid) * (0.45f + 0.60f * S(0f, 0.55f, y));
                s_ta[from + i] = new Vector3(u * side * (1f - 0.25f * up * mid), -high * mid * 0.62f * up - y * l * 0.30f + 8f, l);
                s_tb[from + i] = new Vector3(thick * (0.70f + 0.6f * H1(i + c * 7f, seed + 5f)) * grow * S(8f, thick * 3.4f, l), lean * u * l, Mathf.PosMod(i * 2.1f - t * 5f, Mathf.Tau));
            }
        }

        private static void Bolts(float t, float wide, float high, float num)
        {
            for (int j = 0; j < 4; j++)
            {
                float y = t * 1.9f + j * 0.25f, c = Mathf.Floor(y);
                y -= c;
                if (j >= num || y > 0.34f) { s_bb[2 * j] = s_bb[2 * j + 1] = Vector3.Zero; continue; }
                float k = c * 7f + j * 3f, s = Mathf.PosMod(num < 2f ? c : j, 2f) * 2f - 1f, left = 1f - y / 0.34f;
                Vector2 a = new Vector2(s * wide * (0.62f + 0.25f * H1(k, 1f)), -high * (0.02f + 0.22f * H1(k, 2f)));
                Vector2 b = new Vector2(s * wide * (0.40f + 0.55f * H1(k, 3f)), a.Y - high * (0.55f + 0.40f * H1(k, 4f)));
                Vector2 q = a.Lerp(b, 0.40f), e = q + new Vector2(s * wide * (0.30f + 0.25f * H1(k, 6f)), -high * (0.16f + 0.16f * H1(k, 5f)));
                s_ba[2 * j] = new Vector4(a.X, a.Y, b.X, b.Y); s_bb[2 * j] = new Vector3(2.9f * left, k, 0f);
                s_ba[2 * j + 1] = new Vector4(q.X, q.Y, e.X, e.Y); s_bb[2 * j + 1] = new Vector3(1.7f * left, k + 5f, 0f);
            }
        }

        // 256 x 256 random greys, the corners of the fire's noise
        private static Texture2D Noise()
        {
            byte[] b = new byte[256 * 256];
            new Random(9000).NextBytes(b);
            return ImageTexture.CreateFromImage(Image.CreateFromData(256, 256, false, Image.Format.L8, b));
        }

        // ------------------------------------------------------------ the distance maps: made beside the game out of the picture's own file, once each, the first time it is seen with a ball in him
        private const int Side = 96, Fine = 192, Pic = 128;   // the map, the grid it is worked out on, his picture on that grid (1 / 1.5 of it)
        private static readonly Dictionary<string, Texture2D> s_maps = new Dictionary<string, Texture2D>();
        private static readonly ConcurrentDictionary<string, byte[]> s_ready = new ConcurrentDictionary<string, byte[]>();
        private static readonly HashSet<string> s_asked = new HashSet<string>();

        // null: not there yet (a moment later it is)
        internal static Texture2D Map(Texture2D shown, float unit)
        {
            CompressedTexture2D pic = shown as CompressedTexture2D;
            string file = pic == null ? null : pic.LoadPath;
            if (string.IsNullOrEmpty(file)) { return null; }
            Texture2D map;
            if (s_maps.TryGetValue(file, out map)) { return map; }
            byte[] made;
            if (s_ready.TryRemove(file, out made))
            {
                map = made.Length == 0 ? null : ImageTexture.CreateFromImage(Image.CreateFromData(Side, Side, false, Image.Format.L8, made));
                s_maps[file] = map;
                return map;
            }
            if (s_asked.Add(file))
            {
                float wide = pic.GetWidth() * unit, high = pic.GetHeight() * unit;
                Task.Run(delegate
                {
                    byte[] d;
                    try { d = Make(file, wide, high); }
                    catch (Exception ex) { d = null; GD.PrintErr("[Vegeta][Vfx] evil aura: no distance map for " + file + ": " + ex.Message); }
                    s_ready[file] = d ?? new byte[0];
                });
            }
            return null;
        }

        private static byte[] Make(string file, float wide, float high)
        {
            byte[] raw = FileAccess.GetFileAsBytes(file);
            int at = Webp(raw);
            if (at < 0) { return null; }
            byte[] own = new byte[raw.Length - at];
            Array.Copy(raw, at, own, 0, own.Length);
            using (Image img = new Image())
            {
                if (img.LoadWebpFromBuffer(own) != Error.Ok) { return null; }
                img.Convert(Image.Format.Rgba8);
                return Distances(img.GetData(), img.GetWidth(), img.GetHeight(), wide, high);
            }
        }

        // where the picture starts in the game's file; -1: it is kept another way
        private static int Webp(byte[] b)
        {
            for (int i = 0; i + 12 < (b == null ? 0 : Math.Min(b.Length, 256)); i++) { if (b[i] == 'R' && b[i + 1] == 'I' && b[i + 2] == 'F' && b[i + 3] == 'F' && b[i + 8] == 'W' && b[i + 9] == 'E') { return i; } }
            return -1;
        }

        // the same map as VegetaGodKiAura's file has: 0 = 16 units inside him, 255 = 224 outside. <wide>, <high>: his picture's size
        // in units
        internal static byte[] Distances(byte[] rgba, int w, int h, float wide, float high)
        {
            float[] cover = new float[Fine * Fine]; int[] n = new int[Fine * Fine];
            int gap = (Fine - Pic) / 2;
            for (int y = 0; y < h; y++)
            {
                int row = (gap + y * Pic / h) * Fine + gap;
                for (int x = 0; x < w; x++) { int k = row + x * Pic / w; cover[k] += rgba[(y * w + x) * 4 + 3]; n[k]++; }
            }
            bool[] him = new bool[Fine * Fine];
            bool any = false;
            for (int i = 0; i < him.Length; i++) { him[i] = n[i] > 0 && cover[i] > 127.5f * n[i]; any |= him[i]; }
            if (!any) { return null; }
            float ux = 1.5f * wide / Fine, uy = 1.5f * high / Fine;
            float[] away = To(him, true, ux, uy), inside = To(him, false, ux, uy);
            byte[] map = new byte[Side * Side];
            for (int y = 0; y < Side; y++)
            {
                for (int x = 0; x < Side; x++)
                {
                    float v = 0f;
                    for (int j = 0; j < 4; j++) { int k = (2 * y + j / 2) * Fine + 2 * x + j % 2; v += away[k] - inside[k]; }
                    map[y * Side + x] = (byte)Mathf.Clamp(Mathf.RoundToInt((v * 0.25f + 16f) / 240f * 255f), 0, 255);
                }
            }
            return map;
        }

        // how far each spot is from the nearest one that is (not) him
        private static float[] To(bool[] him, bool what, float ux, float uy)
        {
            const float Far2 = 1e12f;
            float[] d = new float[Fine * Fine];
            for (int x = 0; x < Fine; x++)
            {
                float run = 1e6f;
                for (int y = 0; y < Fine; y++) { int k = y * Fine + x; run = him[k] == what ? 0f : run + uy; d[k] = run; }
                run = 1e6f;
                for (int y = Fine - 1; y >= 0; y--) { int k = y * Fine + x; run = him[k] == what ? 0f : run + uy; if (run < d[k]) { d[k] = run; } }
            }
            float[] f = new float[Fine], z = new float[Fine + 1]; int[] v = new int[Fine];
            for (int y = 0; y < Fine; y++)
            {
                int row = y * Fine, c = 0;
                for (int x = 0; x < Fine; x++) { float a = d[row + x]; f[x] = Mathf.Min(a * a, Far2); }
                v[0] = 0; z[0] = -Far2; z[1] = Far2;
                for (int q = 1; q < Fine; q++)
                {
                    float s;
                    while (true)
                    {
                        int p = v[c];
                        s = (f[q] / (ux * ux) + (float)q * q - f[p] / (ux * ux) - (float)p * p) / (2f * (q - p));
                        if (s > z[c] || c == 0) { break; }
                        c--;
                    }
                    if (s <= z[c]) { v[c] = q; z[c + 1] = Far2; continue; }
                    c++; v[c] = q; z[c] = s; z[c + 1] = Far2;
                }
                c = 0;
                for (int q = 0; q < Fine; q++)
                {
                    while (z[c + 1] < q) { c++; }
                    float a = (q - v[c]) * ux;
                    d[row + q] = Mathf.Sqrt(a * a + f[v[c]]);
                }
            }
            return d;
        }
    }
}
