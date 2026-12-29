// VegetaFormBarEffects: the scouter's effects.
// Everything is triangles added as light on one empty node; one unit = 1/660 of the scouter's width, as in VegetaFormBar.

using System;
using System.Collections.Generic;
using Godot;

namespace VegetaMod.VegetaCode.Presentation
{
    // one meter on the glass: where it is, how far it is lit, and what plays on it
    internal sealed class VegetaBarMeter
    {
        public float Left, Wide, Top, Bottom, Slant, Size;      // Size: 1 = the single glass's own meter
        public Polygon2D Blocks;
        public float Across = 660f;                             // how many units its picture is wide
        public Vector2 Shift;                                   // from a place on the glass to the same place in the picture of the lit blocks
        public Color Light;
        public int Full = 1, Count = -1;
        public float Lit = -1f, From, Rise = -1f, Bolt;
        public bool Ready;
        private int _seed;

        public float Edge { get { return Left + Wide * Mathf.Max(0f, Lit); } }

        // as it is, without an effect (another meter has just come onto the glass)
        public void Set(int count)
        {
            Count = count;
            Lit = Part(count, Full);
            Rise = -1f;
            Cut();
        }

        public void Step(int count, bool ready, float dt)
        {
            if (Lit < 0f) { Set(count); }
            if (count > Count && Part(count, Full) > Lit + 0.001f)
            {
                if (Rise < 0f || Rise > 0.6f) { From = Lit; Rise = 0f; _seed++; }
                else { Rise = Math.Min(Rise, 0.3f); }           // two gains right after each other are one burst
            }
            Count = count;
            float to = Part(count, Full);
            float lit = Math.Abs(to - Lit) < 0.002f ? to : Mathf.Lerp(Lit, to, 1f - Mathf.Exp(-9f * dt));
            if (lit != Lit) { Lit = lit; Cut(); }
            if (Rise >= 0f) { Rise += dt; if (Rise > 1.45f) { Rise = -1f; } }
            if (ready && !Ready) { Bolt = -0.4f; }
            Ready = ready;
            if (Ready) { Bolt += dt; if (Bolt > 2.5f) { Bolt = 0f; } }
        }

        private static float Part(int count, int full) { return Mathf.Clamp(count / (float)full, 0f, 1f); }

        private void Cut()
        {
            float x = Edge, over = Size < 1f ? 1f : 0f;
            Vector2[] cut = { new Vector2(Left + Slant * 0.6f, Top - over), new Vector2(x + Slant, Top - over), new Vector2(x, Bottom + over), new Vector2(Left - 4f * Size, Bottom + over) };
            float pixels = Blocks.Texture == null ? 1f : Blocks.Texture.GetWidth() / Across;
            Vector2[] from = new Vector2[4], to = new Vector2[4];
            for (int i = 0; i < 4; i++) { from[i] = (cut[i] + Shift) * pixels; to[i] = cut[i] * VegetaFormBar.K; }
            Blocks.Polygon = to;
            Blocks.UV = from;
            Blocks.Visible = Lit > 0f;
        }

        public bool Playing { get { return Rise >= 0f || (Ready && Bolt >= 0f && Bolt < 1.1f); } }

        public void Paint(VegetaBarLight light, double now)
        {
            if (Rise >= 0f) { PaintRise(light); }
            if (Ready && Bolt >= 0f && Bolt < 1.1f && Lit > 0.02f) { PaintBolt(light, now); }
        }

        // the burst: the new part flashes white, its edge glows while it runs, and sharp strokes of ki shoot up from it
        private void PaintRise(VegetaBarLight light)
        {
            float a = Left + Wide * From, b = Edge, flash = VegetaBarLight.Bell(Rise, 0f, 0.5f, 1.3f), over = 1.5f * Size;
            if (b > a) { light.Quad(new Vector2(a + Slant, Top - over), new Vector2(b + Slant, Top - over), new Vector2(b, Bottom + over), new Vector2(a, Bottom + over), new Color(1f, 1f, 1f, 0.82f * flash)); }
            float hot = 1f - VegetaBarLight.Smooth(0.5f, 0.75f, Rise);
            if (hot > 0f)
            {
                float wide = 17f * Size, up = Top - 4f * Size, down = Bottom + 4f * Size, x = b + Slant * 0.5f;
                Color on = new Color(1f, 1f, 1f, hot), off = new Color(1f, 1f, 1f, 0f);
                light.Quad(new Vector2(x - wide, up), new Vector2(x, up), new Vector2(x, down), new Vector2(x - wide, down), off, on, on, off);
                light.Quad(new Vector2(x, up), new Vector2(x + wide, up), new Vector2(x + wide, down), new Vector2(x, down), on, off, off, on);
            }
            Random dice = new Random(_seed * 7919 + 4);
            int strokes = Mathf.Clamp(Mathf.RoundToInt(17f * (b - a) / (Wide * 0.2f)), 5, 17);
            float middle = (Top + Bottom) * 0.5f + 4f * Size;
            for (int i = 0; i < strokes; i++)
            {
                float start = 0.05f + (float)dice.NextDouble() * 0.75f, lasts = 0.42f + (float)dice.NextDouble() * 0.22f;
                float x = a + Math.Max(b - a, 12f * Size) * (float)dice.NextDouble(), high = (34f + (float)dice.NextDouble() * 46f) * Size, q = (Rise - start) / lasts;
                if (q <= 0f || q >= 1f) { continue; }
                float y = middle - 104f * Size * Mathf.Pow(q, 0.8f), left = 1f - q, tall = high * (1f - q * 0.4f);
                Vector2[] way = new Vector2[5];
                for (int j = 0; j < 5; j++) { way[j] = new Vector2(x + Mathf.Sin(q * 3f + i) * 3f * Size, y + tall * 0.5f - tall * j * 0.25f); }
                light.Stroke(way, 3.4f * Size * (0.5f + left * 0.6f), Math.Min(1f, left * 1.5f), Light, Size);
            }
        }

        // sharp zigzags run from the start of the meter to its end and crackle there; new ones every 85 thousandths of a second
        private void PaintBolt(VegetaBarLight light, double now)
        {
            float head = Left + 4f * Size + (Edge - Left - 4f * Size) * VegetaBarLight.Smooth(0f, 0.45f, Bolt), strong = VegetaBarLight.Bell(Bolt, 0f, 0.1f, 1.1f);
            float run = head - Left, middle = (Top + Bottom) * 0.5f, high = 24f * Size * Math.Min(1f, run / (130f * Size));
            Random dice = new Random(unchecked((int)(long)(now / 0.085) * 31 + (int)Left + (int)Top));
            float[] thick = { 3.4f, 2.4f, 1.8f }, clear = { 1f, 0.8f, 0.6f };
            int lines = run > 80f * Size ? 3 : 1, steps = Mathf.Clamp(Mathf.RoundToInt(run / (23f * Size)), 3, 13);
            for (int s = 0; s < lines; s++)
            {
                Vector2[] way = new Vector2[steps + 1];
                for (int j = 0; j <= steps; j++)
                {
                    float free = j == 0 || j == steps ? 0f : 1f;
                    way[j] = new Vector2(Left + 4f * Size + (run - 4f * Size) * j / steps + Spread(dice, 5f * Size) * free, middle + Spread(dice, high) * free);
                }
                light.Stroke(way, thick[s] * Size, strong * clear[s], Light, Size);
            }
            if (Bolt < 0.4f) { return; }
            for (int s = 0; s < 3; s++)                          // the forks at its end
            {
                float x = Edge - Math.Min(70f * Size, run) * (float)dice.NextDouble(), way = s % 2 == 0 ? 1f : -1f;
                Vector2[] fork =
                {
                    new Vector2(x, middle), new Vector2(x + (9f + Spread(dice, 5f)) * Size, middle + way * 16f * Size),
                    new Vector2(x + (4f + Spread(dice, 6f)) * Size, middle + way * 26f * Size), new Vector2(x + (17f + Spread(dice, 9f)) * Size, middle + way * 44f * Size)
                };
                light.Stroke(fork, 2.6f * Size, strong, Light, Size);
            }
        }

        private static float Spread(Random dice, float most) { return ((float)dice.NextDouble() * 2f - 1f) * most; }
    }

    // collects a frame's light and gives it to the graphics card in one piece
    internal sealed class VegetaBarLight
    {
        private readonly List<Vector2> _points = new List<Vector2>();
        private readonly List<Color> _colors = new List<Color>();
        private readonly List<int> _corners = new List<int>();
        private static Vector2[] s_one, s_four;

        // the outlines of the two glasses, just inside their dark edge and right of the ear piece
        private static readonly float[] One =
        {
            161,30, 256,28.9f, 343,27.2f, 431,26.8f, 521,27.8f, 612,30, 620,31.3f, 627,33.8f, 632,37.5f, 636,42.4f, 639,48.5f, 640,52, 640.1f,66, 639,80, 637,93,
            633,106, 629,118, 626,124, 622.6f,128.6f, 617,133, 610,136, 603,137.5f, 596,138, 511,140.2f, 428,140.9f, 346,140.2f, 266,138, 208,135.4f, 161,132.7f
        };
        private static readonly float[] Four =
        {
            161,16.4f, 256,12.8f, 343,10.8f, 431,10, 521,10.4f, 612,12, 620.7f,13.3f, 628,15.8f, 634,19.5f, 638,24.4f, 641,30.5f, 642,34, 642.2f,56, 641.7f,83, 640,105,
            637,123, 633.5f,138, 630,146, 626.6f,150.6f, 621,155, 614,158, 607,159.5f, 600,160, 514,161.7f, 429,162.2f, 347,161.8f, 267,160.3f, 208,158.4f, 161,156.5f
        };

        public static float Smooth(float from, float to, float at)
        {
            float q = Mathf.Clamp((at - from) / (to - from), 0f, 1f);
            return q * q * (3f - 2f * q);
        }

        public static float Bell(float at, float from, float top, float end) { return Smooth(from, top, at) * (1f - Smooth(top, end, at)); }

        public void Clear() { _points.Clear(); _colors.Clear(); _corners.Clear(); }

        public void Draw(CanvasItem on)
        {
            if (_corners.Count == 0) { return; }
            RenderingServer.CanvasItemAddTriangleArray(on.GetCanvasItem(), _corners.ToArray(), _points.ToArray(), _colors.ToArray());
        }

        private int Point(Vector2 at, Color color)
        {
            _points.Add(at * VegetaFormBar.K);
            _colors.Add(color);
            return _points.Count - 1;
        }

        public void Quad(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color color) { Quad(a, b, c, d, color, color, color, color); }

        public void Quad(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color ca, Color cb, Color cc, Color cd)
        {
            int i = Point(a, ca), j = Point(b, cb), k = Point(c, cc), l = Point(d, cd);
            _corners.Add(i); _corners.Add(j); _corners.Add(k);
            _corners.Add(i); _corners.Add(k); _corners.Add(l);
        }

        // a stroke that is thickest in its middle and runs out to nothing: a white line in a soft light of its own colour
        public void Stroke(Vector2[] way, float thick, float strong, Color light, float size)
        {
            if (strong <= 0.01f) { return; }
            int n = way.Length;
            Vector2[] side = new Vector2[n];
            float[] wide = new float[n];
            for (int i = 0; i < n; i++)
            {
                Vector2 along = (i + 1 < n ? (way[i + 1] - way[i]).Normalized() : Vector2.Zero) + (i > 0 ? (way[i] - way[i - 1]).Normalized() : Vector2.Zero);
                if (along.LengthSquared() < 0.01f) { along = i + 1 < n ? way[i + 1] - way[i] : way[i] - way[i - 1]; }
                side[i] = new Vector2(-along.Y, along.X).Normalized();
                wide[i] = thick * (1f - Mathf.Pow(Math.Abs(i / (float)(n - 1) * 2f - 1f), 1.5f)) + 0.35f * size;
            }
            Color none = new Color(light.R, light.G, light.B, 0f), white = new Color(1f, 1f, 1f, strong), clear = new Color(1f, 1f, 1f, 0f);
            for (int i = 0; i + 1 < n; i++)
            {
                float ga = Math.Min(0.85f, 0.26f * wide[i] / size) * strong, gb = Math.Min(0.85f, 0.26f * wide[i + 1] / size) * strong;
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector2 a = side[i] * s, b = side[i + 1] * s;
                    float near = 3.6f * size, far = 9f * size;
                    Color a0 = new Color(light.R, light.G, light.B, ga), b0 = new Color(light.R, light.G, light.B, gb), a1 = new Color(light.R, light.G, light.B, ga * 0.42f), b1 = new Color(light.R, light.G, light.B, gb * 0.42f);
                    Quad(way[i], way[i + 1], way[i + 1] + b * near, way[i] + a * near, a0, b0, b1, a1);
                    Quad(way[i] + a * near, way[i + 1] + b * near, way[i + 1] + b * far, way[i] + a * far, a1, b1, none, none);
                    float ha = wide[i] * 0.5f, hb = wide[i + 1] * 0.5f, soft = 0.7f;
                    Quad(way[i], way[i + 1], way[i + 1] + b * hb, way[i] + a * ha, white);
                    Quad(way[i] + a * ha, way[i + 1] + b * hb, way[i + 1] + b * (hb + soft), way[i] + a * (ha + soft), white, white, clear, clear);
                }
            }
        }

        // t = seconds since the sweep began; false when it is over
        public bool Shine(float t, bool four)
        {
            Vector2[] glass = Glass(four);
            Band(glass, t / 0.8f, 19f, 0.78f);
            Band(glass, (t - 0.22f) / 0.8f, 8f, 0.59f);
            return t < 1.05f;
        }

        private void Band(Vector2[] glass, float q, float wide, float strong)
        {
            if (q <= 0f || q >= 1f || glass == null) { return; }
            const int slices = 18;
            float middle = 120f + 590f * q, step = wide * 4.8f / slices;
            for (int i = 0; i < slices; i++)
            {
                float a = middle - wide * 2.4f + step * i, b = a + step, off = (a + b) * 0.5f - middle;
                if (b < 120f || a > 700f) { continue; }
                Color color = new Color(1f, 0.97f, 0.86f, strong * Mathf.Exp(-(off / wide) * (off / wide)));
                Vector2[] slice = { new Vector2(a + 36f, 5f), new Vector2(b + 36f, 5f), new Vector2(b - 36f, 165f), new Vector2(a - 36f, 165f) };
                foreach (Vector2[] piece in Geometry2D.IntersectPolygons(slice, glass))
                {
                    if (piece.Length < 3) { continue; }
                    int first = Point(piece[0], color), last = Point(piece[1], color);
                    for (int j = 2; j < piece.Length; j++) { int next = Point(piece[j], color); _corners.Add(first); _corners.Add(last); _corners.Add(next); last = next; }
                }
            }
        }

        private static Vector2[] Glass(bool four)
        {
            Vector2[] made = four ? s_four : s_one;
            if (made != null) { return made; }
            float[] line = four ? Four : One;
            Vector2[] all = new Vector2[line.Length / 2];
            for (int i = 0; i < all.Length; i++) { all[i] = new Vector2(line[i * 2], line[i * 2 + 1]); }
            foreach (Vector2[] smaller in Geometry2D.OffsetPolygon(all, -1.7f)) { if (made == null || smaller.Length > made.Length) { made = smaller; } }
            if (four) { s_four = made; } else { s_one = made; }
            return made;
        }
    }
}
