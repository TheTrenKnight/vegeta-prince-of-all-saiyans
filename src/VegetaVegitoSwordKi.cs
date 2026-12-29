using System;
using Godot;
using VegetaMod.VegetaCode.Presentation;

namespace VegetaMod.VegetaCode.Cards.Token
{
    internal sealed class VegetaVegitoSwordKi
    {
        private readonly VegetaKiStrokes _back, _front;
        private Vector2 _heel;
        private float _k, _u, _wide, _late, _squash = 1f;
        private Vector2 _moved;
        private int _n, _count;

        internal VegetaVegitoSwordKi(Node behind, Node before, bool blue) { _back = new VegetaKiStrokes(behind, blue); _front = new VegetaKiStrokes(before, blue); }

        internal void Hide() { _back.Hide(); _front.Hide(); }

        private static Vector3 P(float x, float y, float w) { return new Vector3(x, y, w); }

        private static Vector3[] Slash(float x, float y, float x1, float y1, float w, float bow) { return new[] { P(x, y, 0f), P((x + x1) / 2f - (y1 - y) * bow, (y + y1) / 2f + (x1 - x) * bow, w), P(x1, y1, 0f) }; }

        private Vector3[] Place(Vector3[] p)
        {
            for (int i = 0; i < p.Length; i++) { p[i] = P(X(p[i].X), Y(p[i].Y), p[i].Z * _k * _wide); }
            return p;
        }

        private float X(float x) { return (x - _heel.X + _moved.X) * _k; }
        private float Y(float y) { return ((y - _heel.Y) * _squash + _moved.Y) * _k; }

        private void Stroke(bool behind, int per, float torn, float head, Vector3[] p)
        {
            (behind ? _back : _front).Add(Place(p), per, torn > 0f ? torn : 0.55f, _u >= 0f ? head : 0.02f, torn > 0f ? 1f : 0.8f, _count + _n);
            _count++;
        }

        private void Fist(bool behind, int i, float x, float y, float r)
        {
            (behind ? _back : _front).Flare(X(x), Y(y), r * _k * _wide * _late, _n + i * 3, 1f);
        }

        // the second fist of a drawn picture, where it really is
        private void Second(float x, float y, float r) { _front.Flare((x - _heel.X) * _k, (y - _heel.Y) * _k, r * _k * _wide * _late, _n + 3, 1f); }

        // picture <n> of <set>, <u> seconds after he stands there, his anchor at <at>; <k> screen units per picture pixel; <edge>: the screen's edge in picture pixels
        internal void Show(int set, int n, Vector2 heel, Vector2 at, float side, float k, float edge, float u, float t, float fade, float wide)
        {
            _heel = heel; _k = k; _u = u; _wide = wide; _n = n; _count = 0;
            _moved = VegetaVegitoSwords.Moved(set, n); _squash = VegetaVegitoSwords.Squash(set, n); edge -= _moved.X;
            int last = set == 3 ? 10 : 9;
            _late = n == last ? 1f - 0.35f * VegetaKiMoves.Win(u, 0f, 0.11f) : 1f;
            _back.Begin(); _front.Begin();
            if (set == 3) { Four(this, n, Mathf.Max(u, 0f), edge); } else { Three(this, n, Mathf.Max(u, 0f), edge); }
            if (n == 7 && u > 0.03f) { Ground(set == 3 ? 265f : 243f, set == 3 ? 306f : 334f, u, t); }
            if (u >= 0f || n < 4)
            {
                if (n == 1) { _front.Flare(((set == 3 ? 70f : 52f) - heel.X) * k, ((set == 3 ? 118f : 102f) - heel.Y) * k, 13f * k, 2f, 0.28f); }
                if (set == 3) { FistsFour(this, n); } else { FistsThree(this, n); }
            }
            _back.Show(at, side, t, fade); _front.Show(at, side, t, fade);
        }

        // the ground bursts under the blade
        private void Ground(float cx, float cy, float u, float t)
        {
            float g = VegetaKiMoves.Out((u - 0.03f) / 0.06f);
            for (int i = 0; i < 17; i++)
            {
                float an = -3.02f + 2.9f * (i + 0.5f * VegetaKiStrokes.Rnd(i, 5f)) / 16.5f, len = (74f + 72f * VegetaKiStrokes.Rnd(i, 7f) * (1f - Math.Abs(i - 8) / 16f)) * g * (1f + 0.10f * Mathf.Sin(t * 40f + i * 2f)), w = 11f + 9f * VegetaKiStrokes.Rnd(i, 9f);
                float c = Mathf.Cos(an), s = Mathf.Sin(an), x = cx + c * len * 1.05f, y = cy + s * len;
                _front.Add(Place(new[] { P(cx + c * 6f, cy + s * 4f, w), P((cx + x) / 2f, (cy + y) / 2f, w * 0.62f), P(x, y, 0f) }), 3, 0.6f, 1f, 0.5f, i);
            }
            _front.Add(Place(new[] { P(cx - 92f * g, cy + 2f, 0f), P(cx - 30f, cy - 3f, 15f), P(cx + 30f, cy - 3f, 15f), P(cx + 92f * g, cy + 2f, 0f) }), 4, 1f, 1f, 1f, 21f);
            _front.Flare(X(cx), Y(cy - 12f), 30f * g * _k * _wide, 4f, 1f);
        }

        private static void Three(VegetaVegitoSwordKi d, int n, float u, float edge)
        {
            float g = VegetaKiMoves.Out(u / 0.07f);
            switch (n)
            {
                case 1:
                {
                    d.Stroke(true, 6, 1f, 1f, new[] { P(51f, 128f, 20f), P(52f, 92f, 27f), P(56f, 52f, 13f), P(63f, -2f, 0f) });
                    d.Stroke(false, 4, 0f, 1f, Slash(26f, 152f, 38f, 172f, 5f, -0.5f));
                    d.Stroke(false, 4, 0f, 1f, Slash(8f, 72f, 20f, 100f, 4.5f, 0.3f));
                    d.Stroke(false, 4, 0f, 1f, Slash(82f, 30f, 88f, 12f, 3f, 0f));
                    break;
                }
                case 2:
                {
                    d.Stroke(true, 6, 1f, g, new[] { P(74f, 168f, 17f), P(102f, 114f, 23f), P(148f, 57f, 23f), P(213f, 1f, 0f) });
                    d.Stroke(false, 4, 0f, 1f, Slash(58f, 98f, 68f, 86f, 3f, 0f));
                    d.Stroke(false, 4, 0f, 1f, Slash(84f, 82f, 94f, 66f, 3f, 0f));
                    break;
                }
                case 3: case 8:
                {
                    float y0 = n == 3 ? 83f : 76f;
                    float y1 = n == 3 ? 62f : 79f;
                    float x0 = n == 3 ? 262f : 336f;
                    d.Stroke(true, 6, 1f, VegetaKiMoves.Out((u / 0.07f)), new[] { P(x0, y0, 16f), P((x0 + 110f), (y0 + ((y1 - y0) * 0.3f)), 21f), P((x0 + 300f), y1, 24f), P(((edge * 0.6f) + (x0 * 0.4f)), y1, 24f), P(edge, (y1 - 3f), 22f) });
                    d.Stroke(false, 4, 0f, g, Slash((x0 + 30f), (y0 + 40f), (x0 + 190f), (y0 + 20f), 6f, 0.05f));
                    break;
                }
                case 4:
                {
                    d.Stroke(false, 5, 1f, VegetaKiMoves.Out((u / 0.11f)), new[] { P(338f, 82f, 19f), P(430f, 84f, 27f), P(495f, 95f, 33f), P(520f, 112f, 33f), P(480f, 132f, 33f), P(405f, 152f, 27f), P(290f, 179f, 19f), P(150f, 207f, 13f), P(33f, 236f, 0f) });
                    d.Stroke(false, 6, 0f, g, new[] { P(455f, 100f, 14f), P(505f, 106f, 20f), P(550f, 111f, 0f) });
                    d.Stroke(false, 4, 0f, g, Slash(385f, 197f, 478f, 165f, 9f, 0.05f));
                    d.Stroke(false, 4, 0f, g, Slash(398f, 44f, 478f, 46f, 4f, -0.05f));
                    d.Stroke(false, 4, 0f, g, Slash(340f, 223f, 384f, 210f, 3.5f, 0f));
                    break;
                }
                case 5:
                {
                    d.Stroke(false, 5, 1f, VegetaKiMoves.Out((u / 0.1f)), new[] { P(214f, 20f, 10f), P(268f, 36f, 18f), P(332f, 100f, 27f), P(376f, 185f, 34f), P(405f, 272f, 31f), P(437f, 356f, 0f) });
                    d.Stroke(false, 6, 1f, g, new[] { P(294f, 232f, 16f), P(335f, 272f, 19f), P(385f, 314f, 19f), P(434f, 354f, 0f) });
                    d.Stroke(false, 4, 0f, g, Slash(278f, 22f, 350f, 92f, 6f, -0.12f));
                    d.Stroke(false, 4, 0f, g, Slash(396f, 150f, 416f, 232f, 5f, -0.1f));
                    break;
                }
                case 6:
                {
                    d.Stroke(false, 6, 1f, g, new[] { P(306f, 117f, 18f), P(370f, 138f, 21f), P(440f, 161f, 17f), P(502f, 182f, 0f) });
                    d.Stroke(false, 4, 0f, 1f, Slash(176f, 148f, 300f, 134f, 6f, 0.02f));
                    d.Stroke(false, 4, 0f, 1f, Slash(388f, 112f, 492f, 150f, 9f, -0.15f));
                    d.Stroke(false, 4, 0f, 1f, Slash(362f, 229f, 470f, 184f, 10f, 0.08f));
                    break;
                }
                case 7:
                {
                    d.Stroke(false, 6, 2f, VegetaKiMoves.Out((u / 0.06f)), new[] { P(172f, 38f, 15f), P(200f, 92f, 24f), P(225f, 155f, 31f), P(238f, 235f, 33f), P(244f, 338f, 32f) });
                    d.Stroke(false, 4, 0f, g, Slash(205f, 50f, 246f, 140f, 6f, -0.12f));
                    d.Stroke(false, 4, 0f, g, Slash(248f, 120f, 256f, 200f, 5f, -0.05f));
                    break;
                }
                case 9:
                {
                    float q = VegetaKiMoves.Win(u, 0f, 0.11f);
                    d.Stroke(false, 6, 1f, 1f, new[] { P(222f, 103f, (12f * (1f - q))), P(260f, 92f, (16f * (1f - (q * 0.6f)))), P(292f, 68f, (11f * (1f - (q * 0.5f)))), P(320f, 60f, 0f) });
                    d.Stroke(false, 6, 1f, 1f, new[] { P(345f, 98f, 0f), P(385f, 112f, (12f * (1f - (q * 0.4f)))), P(402f, 136f, (11f * (1f - (q * 0.4f)))), P(352f, 162f, 0f) });
                    d.Stroke(false, 4, 0f, 1f, Slash(262f, 183f, 345f, 166f, (7f * (1f - (q * 0.5f))), 0.05f));
                    d.Stroke(false, 4, 0f, 1f, Slash(420f, 164f, 432f, 142f, 4f, 0f));
                    break;
                }
            }
        }

        private static void Four(VegetaVegitoSwordKi d, int n, float u, float edge)
        {
            float g = VegetaKiMoves.Out(u / 0.07f);
            switch (n)
            {
                case 1:
                {
                    d.Stroke(true, 6, 1f, 1f, new[] { P(70f, 124f, 19f), P(72f, 92f, 27f), P(72f, 56f, 17f), P(74f, 10f, 0f) });
                    d.Stroke(false, 4, 0f, 1f, Slash(46f, 120f, 40f, 76f, 5f, 0.2f));
                    d.Stroke(false, 4, 0f, 1f, Slash(92f, 70f, 98f, 34f, 4f, 0f));
                    break;
                }
                case 2:
                {
                    d.Stroke(true, 6, 1f, g, new[] { P(84f, 128f, 16f), P(102f, 96f, 21f), P(124f, 60f, 16f), P(146f, 22f, 0f) });
                    d.Stroke(false, 4, 0f, 1f, Slash(66f, 96f, 78f, 64f, 4f, -0.1f));
                    d.Stroke(false, 4, 0f, 1f, Slash(96f, 56f, 112f, 30f, 3f, 0f));
                    break;
                }
                case 3: case 8:
                {
                    float y0 = n == 3 ? 92f : 80f;
                    float y1 = n == 3 ? 64f : 82f;
                    float x0 = n == 3 ? 314f : 352f;
                    d.Stroke(true, 6, 1f, g, new[] { P(x0, y0, 17f), P((x0 + 110f), (y0 + ((y1 - y0) * 0.55f)), 23f), P((x0 + 300f), y1, 27f), P(((edge * 0.6f) + (x0 * 0.4f)), y1, 27f), P(edge, y1, 25f) });
                    d.Stroke(false, 4, 0f, g, Slash((x0 + 34f), (y0 + 38f), (x0 + 190f), (y0 + 20f), 7f, 0.05f));
                    d.Stroke(false, 4, 0f, g, Slash((x0 + 50f), (y0 - 40f), (x0 + 170f), (y0 - 36f), 5f, -0.05f));
                    break;
                }
                case 4:
                {
                    d.Stroke(false, 5, 1f, VegetaKiMoves.Out((u / 0.11f)), new[] { P(318f, 12f, 0f), P(385f, 48f, 15f), P(452f, 94f, 33f), P(494f, 148f, 47f), P(474f, 198f, 45f), P(402f, 224f, 35f), P(300f, 239f, 24f), P(165f, 254f, 14f), P(4f, 271f, 0f) });
                    d.Stroke(false, 6, 0f, g, new[] { P(404f, 138f, 12f), P(438f, 140f, 20f), P(478f, 150f, 24f), P(505f, 172f, 0f) });
                    d.Stroke(false, 4, 0f, g, Slash(388f, 14f, 486f, 82f, 8f, -0.08f));
                    d.Stroke(false, 4, 0f, g, Slash(486f, 52f, 556f, 140f, 8f, -0.12f));
                    d.Stroke(false, 4, 0f, g, Slash(520f, 232f, 372f, 284f, 9f, 0.1f));
                    break;
                }
                case 5:
                {
                    d.Stroke(false, 5, 1f, VegetaKiMoves.Out((u / 0.1f)), new[] { P(174f, 32f, 11f), P(232f, 62f, 21f), P(292f, 118f, 32f), P(344f, 190f, 38f), P(386f, 268f, 29f), P(414f, 340f, 0f) });
                    d.Stroke(false, 6, 1f, g, new[] { P(302f, 232f, 14f), P(334f, 266f, 22f), P(374f, 304f, 20f), P(412f, 338f, 0f) });
                    d.Stroke(false, 4, 0f, g, Slash(250f, 34f, 336f, 110f, 8f, -0.1f));
                    d.Stroke(false, 4, 0f, g, Slash(352f, 120f, 404f, 216f, 7f, -0.1f));
                    d.Stroke(false, 4, 0f, 1f, Slash(170f, 28f, 136f, 4f, 6f, 0f));
                    d.Stroke(false, 4, 0f, g, Slash(262f, 122f, 318f, 222f, 8f, 0.1f));
                    break;
                }
                case 6:
                {
                    d.Stroke(false, 6, 1f, g, new[] { P(264f, 127f, 18f), P(320f, 148f, 24f), P(390f, 184f, 22f), P(462f, 224f, 0f) });
                    d.Stroke(false, 4, 0f, g, Slash(460f, 224f, 316f, 242f, 9f, -0.03f));
                    d.Stroke(false, 4, 0f, g, Slash(336f, 112f, 408f, 152f, 8f, -0.12f));
                    break;
                }
                case 7:
                {
                    d.Stroke(false, 6, 2f, VegetaKiMoves.Out((u / 0.06f)), new[] { P(168f, 38f, 14f), P(206f, 82f, 24f), P(236f, 142f, 31f), P(254f, 216f, 34f), P(264f, 304f, 33f) });
                    d.Stroke(false, 4, 0f, g, Slash(214f, 34f, 280f, 128f, 8f, -0.12f));
                    d.Stroke(false, 4, 0f, g, Slash(290f, 130f, 300f, 196f, 6f, -0.05f));
                    d.Stroke(false, 4, 0f, 1f, Slash(166f, 34f, 140f, 6f, 6f, 0f));
                    break;
                }
                case 9:
                {
                    g = VegetaKiMoves.Out((u / 0.13f));
                    float q = (1f - (0.25f * VegetaKiMoves.Win(u, 0.1f, 0.18f)));
                    d.Stroke(true, 5, 1f, VegetaKiMoves.Out((u / 0.09f)), new[] { P(170f, 112f, 0f), P(112f, 112f, 8f), P(58f, 130f, 13f), P(34f, 160f, 16f), P(48f, 190f, 14f), P(104f, 208f, 12f), P(170f, 216f, 0f) });
                    d.Stroke(false, 5, 1f, g, new[] { P(160f, 40f, 0f), P(96f, 40f, 8f), P(66f, 50f, 10f), P(100f, 72f, 12f), P(172f, 98f, 14f), P(252f, 130f, 18f), P(322f, 164f, 22f), P(350f, 190f, 21f), P(306f, 214f, 19f), P(214f, 222f, 17f), P(110f, 216f, 12f), P(4f, 216f, 0f) });
                    d.Stroke(false, 4, 0f, g, Slash(272f, 102f, 352f, 160f, 8f, -0.1f));
                    d.Stroke(false, 4, 0f, g, Slash(364f, 196f, 292f, 240f, 8f, -0.12f));
                    d.Stroke(false, 4, 0f, g, Slash(44f, 176f, 96f, 214f, 6f, 0.1f));
                    break;
                }
                case 10:
                {
                    float q = VegetaKiMoves.Win(u, 0f, 0.13f);
                    d.Stroke(true, 4, 1f, 1f, Slash(74f, 150f, 86f, 48f, (9f * (1f - (q * 0.6f))), 0.05f));
                    d.Stroke(false, 6, 1f, 1f, new[] { P(80f, 176f, (15f * (1f - (q * 0.6f)))), P(132f, 229f, (18f * (1f - (q * 0.7f)))), P(186f, 286f, (14f * (1f - (q * 0.8f)))), P(236f, 336f, 0f) });
                    d.Stroke(false, 4, 0f, 1f, Slash(120f, 196f, 176f, 250f, (5f * (1f - q)), 0f));
                    break;
                }
            }
        }

        private static void FistsThree(VegetaVegitoSwordKi d, int n)
        {
            switch (n)
            {
                case 1: d.Fist(true, 0, 50f, 102f, 24f); break;
                case 2: d.Fist(false, 0, 74f, 168f, 25f); break;
                case 3: d.Fist(false, 0, 258f, 85f, 24f); break;
                case 4: d.Fist(false, 0, 336f, 82f, 24f); break;
                case 5: d.Fist(false, 0, 212f, 20f, 17f); d.Second(288.4f, 250f, 19f); break;
                case 6: d.Fist(false, 0, 306f, 115f, 24f); break;
                case 7: d.Fist(false, 0, 170f, 38f, 24f); break;
                case 8: d.Fist(false, 0, 334f, 76f, 24f); break;
                case 9: d.Fist(false, 0, 216f, 103f, 23f); break;
            }
        }

        private static void FistsFour(VegetaVegitoSwordKi d, int n)
        {
            switch (n)
            {
                case 1: d.Fist(true, 0, 68f, 118f, 23f); break;
                case 2: d.Fist(false, 0, 79f, 127f, 24f); break;
                case 3: d.Fist(false, 0, 313f, 92f, 25f); break;
                case 4: d.Fist(false, 0, 405f, 138f, 22f); d.Second(325.7f, 137.7f, 14f); break;
                case 5: d.Fist(false, 0, 174f, 32f, 18f); d.Second(306.1f, 220.5f, 18f); break;
                case 6: d.Fist(false, 0, 262f, 124f, 24f); break;
                case 7: d.Fist(false, 0, 166f, 36f, 23f); break;
                case 8: d.Fist(false, 0, 350f, 80f, 25f); break;
                case 9: d.Fist(false, 0, 269f, 108f, 13f); break;
                case 10: d.Fist(false, 0, 78f, 174f, 23f); break;
            }
        }
    }
}
