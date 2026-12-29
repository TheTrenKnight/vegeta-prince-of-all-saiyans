using System;
using Godot;

namespace VegetaMod.VegetaCode.Presentation
{
    // On the two splitting pictures the join of the two bodies is see-through: Tear always covers it.
    internal sealed class VegetaFusionKi
    {
        internal const float F = 1.99751f;
        private const float K = 0.814986f;
        private const float S = 0.813506f;
        private const string Dir = "res://Vegeta/Images/Charui/vegeta_vegito_fusion_light";

        private readonly Node2D _root;
        private readonly VegetaKiBrush _under, _over;
        private readonly VegetaKiStrokes _flareUnder, _flareOver;
        private readonly VegetaKiMoves.Sparks _sparks;
        private Sprite2D _light, _lightRim, _left, _leftRim, _right, _rightRim;
        private readonly Vector2 _feet;
        private readonly float _side, _unit;

        // <behind>: a node below the fighters' pictures, <before>: one above them; both without an offset of their own in <root>
        internal VegetaFusionKi(Node2D root, Node2D behind, Node2D before, Vector2 feet, float side, float unit, bool fusion)
        {
            _root = root; _feet = feet; _side = side; _unit = unit;
            _flareUnder = new VegetaKiStrokes(behind, false);
            _under = new VegetaKiBrush(behind);
            if (fusion)
            {
                _leftRim = Picture(behind, "_left_rim"); _left = Picture(behind, "_left"); _rightRim = Picture(behind, "_right_rim"); _right = Picture(behind, "_right");
                _lightRim = Picture(behind, "_rim"); _light = Picture(before, "");
            }
            _over = new VegetaKiBrush(before);
            _flareOver = new VegetaKiStrokes(before, false);
            _sparks = fusion ? new VegetaKiMoves.Sparks(before, VegetaKiMoves.Gold, 30, 420f * unit, 1100f * unit, 420f * unit, 0.52f, 4, 6f * unit, 0.07f)
                : new VegetaKiMoves.Sparks(before, VegetaKiMoves.Gold, 26, 520f * unit, 1000f * unit, 450f * unit, 0.38f, 6, 6f * unit, 0.05f);
        }

        private static Sprite2D Picture(Node parent, string name)
        {
            string path = Dir + name + ".png";
            if (!ResourceLoader.Exists(path, "")) { return null; }
            Sprite2D s = new Sprite2D();
            s.Texture = ResourceLoader.Load<Texture2D>(path, null, ResourceLoader.CacheMode.Reuse);
            s.Centered = true; s.Visible = false;
            parent.AddChild(s);
            return s;
        }

        private static float Win(float t, float a, float b) { return VegetaKiMoves.Win(t, a, b); }
        private static float Out(float x) { return VegetaKiMoves.Out(x); }
        private static float Ease(float t, float a, float b) { float x = Win(t, a, b); return x * x * (3f - 2f * x); }
        private static float Rnd(float a, float b) { return VegetaKiBrush.Rnd(a, b); }
        private static Vector3 P(float x, float y, float w) { return new Vector3(x, y, w); }

        private Vector2 At(float x, float y) { return _feet + new Vector2(x * _side, y) * _unit; }

        private void Begin() { _under.Begin(); _over.Begin(); _flareUnder.Begin(); _flareOver.Begin(); }

        private void End(float t)
        {
            Vector2 at = _root.GlobalPosition + _feet;
            _flareUnder.Show(at, _side, t, 1f); _under.Show(_feet, _side, _unit, t); _over.Show(_feet, _side, _unit, t); _flareOver.Show(at, _side, t, 1f);
        }

        private void Flare(VegetaKiStrokes on, float x, float y, float r, float seed, float show) { on.Flare(x * _unit, y * _unit, r * _unit, seed, show); }

        private void Sparks(float x, float y, float u) { _sparks.Set(_root.GlobalPosition + At(x, y), u); }

        private void Place(Sprite2D s, float x, float y, float size, float alpha, float glow, bool flip)
        {
            if (s == null || !GodotObject.IsInstanceValid(s)) { return; }
            s.Visible = alpha > 0.004f;
            if (!s.Visible) { return; }
            s.FlipH = flip; s.Position = At(x, y); s.Scale = new Vector2(size, size) * _unit; s.Modulate = new Color(glow, glow, glow, alpha);
        }

        // ------------------------------------------------------------ the shapes
        // one of the six ribbons: how high it starts, its slope, its reach, how far round it goes, half width, speed, where it starts
        private static void Ribbon(int i, out float y0, out float slope, out float reach, out float span, out float w, out float turn, out float ph)
        {
            switch (i)
            {
                case 0: y0 = 0.90f; slope = 0.16f; reach = 0.78f; span = 3.4f; w = 11f; turn = -3.6f; ph = 0f; break;
                case 1: y0 = 0.70f; slope = 0.13f; reach = 1.05f; span = 3.2f; w = 12f; turn = 3.1f; ph = 2.1f; break;
                case 2: y0 = 0.47f; slope = 0.20f; reach = 1.12f; span = 3.9f; w = 13f; turn = -3.3f; ph = 4f; break;
                case 3: y0 = 0.27f; slope = 0.13f; reach = 1.08f; span = 3.3f; w = 12f; turn = 3.5f; ph = 1.1f; break;
                case 4: y0 = 0.10f; slope = 0.10f; reach = 0.92f; span = 3.4f; w = 10f; turn = -3.8f; ph = 5.1f; break;
                default: y0 = 0.60f; slope = -0.26f; reach = 1.28f; span = 2.7f; w = 8f; turn = 3.9f; ph = 3.4f; break;
            }
        }

        // ribbons of ki racing round a fighter: broad where they swing past his sides, thin where they cross him, hardly there across his face
        internal static void Ribbons(VegetaKiBrush on, bool front, float cx, float foot, float high, float rx, float t, float wide, int count, float seed, float open, float face, float show)
        {
            if (show <= 0f) { return; }
            const int n = 41;
            Vector3[] p = new Vector3[n]; bool[] f = new bool[n];
            for (int i = 0; i < count; i++)
            {
                float y0, slope, reach, span, w, turn, ph;
                Ribbon(i, out y0, out slope, out reach, out span, out w, out turn, out ph);
                float sg = turn > 0f ? 1f : -1f;
                for (int k = 0; k < n; k++)
                {
                    float q = k / (n - 1f), th = ph + seed + turn * 2.1f * t + q * span * sg, co = Mathf.Cos(th), si = Mathf.Sin(th), x = co * rx * reach * open, y = -high * (y0 + slope * (q - 0.5f) * sg) + si * rx * reach * 0.24f * open;
                    float ww = w * wide * Mathf.Pow(Mathf.Max(Mathf.Sin(Mathf.Pi * q), 0f), 0.8f) * (0.22f + 0.78f * Mathf.Pow(Mathf.Abs(co), 1.5f));
                    f[k] = si >= 0f;
                    if (f[k] && -y / high > face) { ww *= 1f - 0.93f * Mathf.Exp(-Mathf.Pow(Mathf.Abs(x) / (rx * 0.62f), 4f)); }
                    p[k] = P(cx + x, foot + y, ww);
                }
                int s = 0;
                while (s < n)
                {
                    int e = s;
                    while (e + 1 < n && f[e + 1] == f[s]) { e++; }
                    if (f[s] == front && e - s >= 3)
                    {
                        int lo = Math.Max(0, s - 1), hi = Math.Min(n - 1, e + 1), m = Math.Min(9, hi - lo + 1);
                        Vector3[] part = new Vector3[m];
                        for (int k = 0; k < m; k++) { part[k] = p[lo + (int)Math.Round((hi - lo) * k / (m - 1.0))]; }
                        on.Add(part, i * 3 + seed, show);
                    }
                    s = e + 1;
                }
            }
        }

        // ki torn outwards in long spikes
        internal static void Star(VegetaKiBrush on, float x, float y, float r, float u, float t, int count, float seed, float rise, float wide, float show, float flat = 1f)
        {
            float g = Out(u / rise), beat = Mathf.Floor(t * 15f);
            if (g <= 0f || show <= 0f) { return; }
            for (int i = 0; i < count; i++)
            {
                float an = 6.2832f * (float)(i * 0.618 % 1.0) + 0.25f * (Rnd(i, 3f + seed) - 0.5f), big = Mathf.Pow(Rnd(i, 7f + seed), 1.7f), l = r * (0.42f + 0.66f * big) * (0.90f + 0.20f * Rnd(i + beat, 2f)) * g, w = r * (0.018f + 0.030f * big) * wide;
                float c = Mathf.Cos(an), s = Mathf.Sin(an) * flat, b = (Rnd(i, 12f) - 0.5f) * 0.20f * l;
                on.Add(new[] { P(x + c * r * 0.05f, y + s * r * 0.05f, w), P(x + c * l * 0.45f - s * b, y + s * l * 0.45f + c * b, w), P(x + c * l, y + s * l, 0f) }, i + seed, show);
            }
        }

        // flecks of ki drifting up round him
        internal static void Bits(VegetaKiBrush on, float cx, float cy, float rx, float ry, float t, int count, float seed, float show)
        {
            for (int i = 0; i < count; i++)
            {
                float p = Rnd(i, 1f + seed) + t * (0.7f + 0.6f * Rnd(i, 2f + seed)); p -= Mathf.Floor(p);
                float x = cx + (Rnd(i, 4f + seed) * 2f - 1f) * rx + Mathf.Sin(t * 5f + i) * 5f, y = cy + ry * (1f - 2f * p), z = Mathf.Sin(Mathf.Pi * p), l = (6f + 9f * Rnd(i, 6f + seed)) * z;
                on.Add(new[] { P(x - 2f, y + l * 0.8f, 0f), P(x + 2f, y, (2.2f + 2.2f * Rnd(i, 8f + seed)) * z), P(x, y - l, 0f) }, i, show);
            }
        }

        // ------------------------------------------------------------ Vegito's fusion
        // where the figure of light stands, in the older code's px towards the enemies from his feet; how much of him is still light
        internal static float FigureX(float t) { return t < 2.95f ? 40f - 30f * Win(t, 2.36f, 2.95f) : 10f - 10f * Ease(t, 2.95f, 3.25f); }
        internal static float Light(float t) { return 1f - Ease(t, 2.84f, 3.10f); }

        internal void Fusion(float t)
        {
            Begin();
            const float meet = 80f * F;
            if (t > 1.72f && t < 2.05f)   // where they touch the ki is already breaking out
            {
                float k = Win(t, 1.74f, 2f), y = -127f * F;
                Star(_over, meet, y, 95f * k + 18f, 0.1f, t, 18, 5f, 0.10f, 1.3f, k);
                Flare(_flareOver, meet, y, 6f + 13f * k, 3f, 1f);
            }
            float halves = 0f;
            if (t >= 2.02f && t < 2.50f)   // the burst: the two of them, dark in the light, sliding into one
            {
                float b = Win(t, 2.02f, 2.45f), show = 1f - Win(t, 2.36f, 2.50f), x = 70f * F, y = -100f * F, w = 398f * S * 0.86f, c = Ease(t, 2.05f, 2.42f) * 0.17f * w;
                halves = 1f - Win(t, 2.30f, 2.38f);
                Flare(_flareUnder, x, y, 70f * (1f - 0.15f * b), 1f, show);
                Star(_under, x, y, 205f * (0.92f + 0.14f * b), t - 1.98f, t, 58, 1f, 0.06f, 1.15f * (1f - 0.7f * Win(t, 2.30f, 2.50f)), show);
                float hy = y - 0.02f * 283f * S * 0.86f, size = S * 0.86f * 0.5f;
                Place(_leftRim, x - w * 0.25f + c, hy, size, halves, 1f, _side < 0f); Place(_left, x - w * 0.25f + c, hy, size, halves, 1f, _side < 0f);
                Place(_rightRim, x + w * 0.25f - c, hy, size, halves, 1f, _side < 0f); Place(_right, x + w * 0.25f - c, hy, size, halves, 1f, _side < 0f);
                Ribbons(_over, true, x, y + 150f, 300f, 150f, t, 0.95f, 4, 0f, 1f + 0.15f * b, 0.70f, show);
                Star(_over, x, y + 4f * F, 34f, 0.1f, t, 10, 9f, 0.10f, 1f, show);
                Flare(_flareOver, x, y + 4f * F, 9f, 2f, show);
            }
            if (halves <= 0f) { Off(_left); Off(_leftRim); Off(_right); Off(_rightRim); }
            if (t >= 2.30f && t < 3.56f)   // one figure of light, the ribbons racing round him, then the light lets go of him
            {
                float cx = FigureX(t) * F, come = Win(t, 2.30f, 2.38f), light = Light(t), gone = Ease(t, 3.14f, 3.52f), wide = (1f + 0.15f * Mathf.Sin(t * 20f)) * (1f - 0.55f * gone), open = 0.80f + 0.24f * Out(Win(t, 2.36f, 2.75f)) + 0.30f * gone, show = come * (1f - gone);
                Ribbons(_under, false, cx, 0f, 370f, 118f, t, wide, 6, 0f, open, 0.70f, show);
                Place(_lightRim, cx + 18f * S, -214f * S, S * 0.5f, (0.35f + 0.65f * light) * come * (1f - gone), 1f, _side > 0f);
                Place(_light, cx + 18f * S, -214f * S, S * 0.5f, come * light, 1.05f + 0.12f * Mathf.Sin(t * 20f), _side > 0f);
                Ribbons(_over, true, cx, 0f, 370f, 118f, t, wide, 6, 0f, open, 0.70f, show);
                Bits(_over, cx, -190f, 150f, 190f, t, 16, 0f, show);
            }
            else { Off(_light); Off(_lightRim); }
            Sparks(70f * F, -100f * F, t - 2.05f);
            End(t);
        }

        private static void Off(Sprite2D s) { if (s != null && GodotObject.IsInstanceValid(s)) { s.Visible = false; } }

        // ------------------------------------------------------------ the un-fusings
        // <vegito>: Vegito's (he burns white, then the two are thrown apart at once); <fallen>: he died as Vegito, down on one hand: no ribbons round him
        internal void Split(float t, bool vegito, bool fallen)
        {
            Begin();
            float u = t - 1.28f, bx = 40f * F, by = -115f * F;
            if (u >= 0f && u < 0.40f)
            {
                float show = 1f - Win(u, 0.12f, 0.36f);
                Star(_under, bx + (vegito ? 0f : 22f), by, 235f, u, t, 60, 2f, 0.08f, 1.1f * (1f - 0.75f * Win(u, 0.10f, 0.38f)), show);
                if (vegito) { Flare(_flareOver, bx, by, 46f * (1f - Win(u, 0f, 0.3f)) + 1f, 6f, show); }
            }
            if (t >= 0.55f && (t < 1.05f || (vegito && t < 1.30f)))
            {
                if (!fallen)
                {
                    float x = Mathf.Sin(t * 90f) * 2f * Win(t, 0.75f, 1.05f) * F, show = Win(t, 0.55f, 0.72f), wide = 0.75f + 0.35f * Win(t, 0.6f, 1.05f), rx = 92f + (vegito ? 34f * Win(t, 1.05f, 1.30f) : 0f);
                    Ribbons(_under, false, x, 0f, 340f, rx, t, wide, 6, 2f, 1f, 0.70f, show);
                    Ribbons(_over, true, x, 0f, 340f, rx, t, wide, 6, 2f, 1f, 0.70f, show);
                    Bits(_over, 0f, -170f, 110f, 170f, t, 12, 3f, show);
                }
            }
            else if (!vegito && t >= 1.05f && t < 1.55f)
            {
                bool apart = t >= 1.30f;
                float x = (apart ? 70f : 60f) * K, rx = apart ? 178f : 140f;
                Ribbons(_under, false, x, -10f, 320f, rx, t, 1f, 5, 1f, 1f, 0.56f, 1f);
                Tear(apart, x - (apart ? 216.5f : 176f) * K, apart ? -376f * K : 6f * F - 455f * K, t);
                Ribbons(_over, true, x, -10f, 320f, rx, t, 1f, 5, 1f, 1f, 0.56f, 1f);
            }
            else if (t >= 1.30f && t < 1.85f)
            {
                float p = Win(t, vegito ? 1.30f : 1.55f, 1.85f);
                Thrown(-40f * F * p, (-40f - 30f * p) * F, 334f * K, 315f * K, p, 0f, t);
                Thrown((150f + 50f * p) * F, (-30f - 30f * p) * F, 202f * K, 370f * K, p, 5f, t);
            }
            Sparks(bx, by, u > (vegito ? 0.02f : 0.10f) ? u : -1f);
            End(t);
        }

        // the ki burning in the gap between them; <x>, <y>: the picture's upper left corner; the points lie on the pictures, in quarter pixels
        private void Tear(bool apart, float x, float y, float t)
        {
            const float k = K / 4f;
            float beat = Mathf.Floor(t * 15f), cx = x + (apart ? 735f : 800f) * k, cy = y + (apart ? 700f : 740f) * k;
            Vector3[] a = apart ? new[] { P(690f, 330f, 6f), P(700f, 470f, 11f), P(690f, 620f, 14f), P(680f, 760f, 15f), P(760f, 880f, 12f), P(830f, 1000f, 7f) }
                : new[] { P(775f, 330f, 6f), P(800f, 470f, 11f), P(815f, 620f, 14f), P(810f, 760f, 15f), P(850f, 850f, 12f), P(930f, 960f, 7f) };
            for (int i = 0; i < 3; i++)
            {
                float o = i == 0 ? 0f : (i == 1 ? -26f : 30f), w = i == 0 ? 1f : (i == 1 ? 0.55f : 0.6f), seed = i == 0 ? 1f : (i == 1 ? 7f : 4f);
                Vector3[] p = new Vector3[8];
                p[0] = P(x + (a[0].X + o * 0.6f) * k, y + (a[0].Y - 130f) * k, 0f); p[7] = P(x + (a[5].X + 100f + o) * k, y + (a[5].Y + 150f) * k, 0f);
                for (int j = 0; j < 6; j++) { p[j + 1] = P(x + (a[j].X + o + (Rnd(j, seed + beat) - 0.5f) * 34f) * k, y + a[j].Y * k, a[j].Z * K * w); }
                _over.Add(p, seed, 1f);
            }
            Vector3[] b = apart ? new[] { P(820f, 470f, 0f), P(790f, 560f, 8f), P(790f, 700f, 11f), P(850f, 850f, 10f), P(900f, 960f, 7f), P(990f, 1090f, 0f) }
                : new[] { P(965f, 340f, 0f), P(935f, 430f, 8f), P(900f, 560f, 11f), P(890f, 700f, 10f), P(980f, 830f, 0f) };
            for (int j = 0; j < b.Length; j++) { b[j] = P(x + b[j].X * k, y + b[j].Y * k, b[j].Z * K); }
            _over.Add(b, 13f, 1f);
            for (int i = 0; i < 12; i++)   // threads of it still holding on to both of them
            {
                float an = 6.2832f * (float)(i * 0.618 % 1.0), big = Rnd(i, 31f), l = (56f + 100f * big) * K * (0.85f + 0.3f * Rnd(i + beat, 5f)), c = Mathf.Cos(an), s = Mathf.Sin(an) * 1.1f, bow = (Rnd(i, 21f) - 0.5f) * 1.1f * l;
                _over.Add(new[] { P(cx + c * 8f, cy + s * 8f, 4f * K), P(cx + c * l * 0.5f - s * bow, cy + s * l * 0.5f + c * bow, (2.4f + 3f * big) * K), P(cx + c * l, cy + s * l, 0f) }, i + 60f, 1f);
            }
            Flare(_flareOver, cx, cy, 8f * K, 2f, 1f);
        }

        // one of the two, thrown back: the ki that held them together is torn off him and streams back to where they parted. <x>, <foot>: the middle of his picture's lower edge
        private void Thrown(float x, float foot, float w, float h, float p, float seed, float t)
        {
            float show = 1f - Win(p, 0.55f, 1f);
            if (show <= 0f) { return; }
            float root = Mathf.Sqrt(show), cy = foot - 0.45f * h;
            Ribbons(_under, false, x, cy + h * 0.40f, h * 0.78f, w * 0.44f, t, 0.8f * root, 4, seed, 1f + 0.25f * p, 0.70f, show);
            for (int i = 0; i < 5; i++)
            {
                float l = 0.30f + 0.34f * Rnd(i, seed + 4f), x1 = x + (Rnd(i, seed + 1f) - 0.5f) * w * 0.5f, y1 = cy + (Rnd(i, seed + 2f) - 0.5f) * h * 0.62f, x2 = x1 + (62f * F - x1) * l, y2 = y1 + (-95f * F - y1) * l + (Rnd(i, seed + 7f) - 0.5f) * 40f;
                _under.Add(new[] { P(x1, y1, 1f), P(x1 * 0.55f + x2 * 0.45f, y1 * 0.55f + y2 * 0.45f + (Rnd(i, seed + 9f) - 0.5f) * 50f, (4f + 4f * Rnd(i, seed + 5f)) * root), P(x2, y2, 0f) }, i + seed, show);
            }
            Ribbons(_over, true, x, cy + h * 0.40f, h * 0.78f, w * 0.44f, t, 0.8f * root, 4, seed, 1f + 0.25f * p, 0.70f, show);
        }
    }
}
