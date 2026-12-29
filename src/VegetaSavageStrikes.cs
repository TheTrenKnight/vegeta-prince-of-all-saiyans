using System;
using Godot;

namespace VegetaMod.VegetaCode.Presentation
{
    // Every form uses its Pressure Sign kick (ps_4) as the second pose of the volley.
    internal sealed class VegetaSavageStrikes
    {
        internal const float From = 1.05f, Until = 2.21f;
        private const float Near = 1.17f, End = 2.05f;
        private const float Unit = 5.681818f;

        private readonly Node2D _root = new Node2D();
        private readonly Sprite2D[] _ghost = new Sprite2D[3];
        private readonly VegetaKiStrokes[] _ghostKi = new VegetaKiStrokes[2];
        private readonly VegetaKiStrokes _star, _under, _over;
        private readonly Sprite2D _man, _ring;
        private readonly Sprite2D[] _burst = new Sprite2D[5];
        private readonly VegetaKiMoves.Sparks[] _sparks = new VegetaKiMoves.Sparks[5];
        private readonly Sprite2D _real;
        private readonly Texture2D[] _pics = new Texture2D[8];
        private readonly int _form;
        private readonly float _s, _px, _mv, _side, _near;
        private readonly Vector2 _foot, _target;   // the middle of his picture's lower edge at his spot; the enemy

        internal VegetaSavageStrikes(Node parent, Sprite2D real, int form, Texture2D[] pics, Vector2 foot, Vector2 target, float side, float scale, float mv)
        {
            _real = real; _form = form; _s = scale; _px = scale * Unit; _mv = mv; _side = side; _foot = foot; _target = target;
            for (int i = 0; i < 8; i++) { _pics[i] = pics[i]; }
            _near = target.X - 104f * mv * side - foot.X;
            _root.Name = "VegetaSavageStrikes"; parent.AddChild(_root);
            int look = form == 0 ? 2 : (form == 3 ? 1 : 0);
            for (int i = 0; i < 3; i++) { if (i < 2) { _ghostKi[i] = new VegetaKiStrokes(_root, look); } _ghost[i] = Man(); }
            _star = new VegetaKiStrokes(_root, look); _under = new VegetaKiStrokes(_root, look);
            _man = Man();
            _over = new VegetaKiStrokes(_root, look);
            Vector3[] c = look == 2 ? VegetaKiMoves.White : (look == 1 ? VegetaKiMoves.Blue : VegetaKiMoves.Gold);
            for (int i = 0; i < 5; i++)
            {
                float k = i == 4 ? 1.7f : 0.85f;
                _burst[i] = VegetaKiMoves.Ball(_root, c);
                _sparks[i] = new VegetaKiMoves.Sparks(_root, c, i == 4 ? 26 : 12, 240f * k, 600f * k, 500f, 0.24f * Mathf.Sqrt(k), i + 3);
            }
            _ring = VegetaKiMoves.Ring(_root, c);
        }

        private Sprite2D Man() { Sprite2D s = new Sprite2D(); s.Visible = false; s.Centered = true; _root.AddChild(s); return s; }

        internal void Hide() { if (GodotObject.IsInstanceValid(_root)) { _root.Visible = false; } }

        // ------------------------------------------------------------ the pictures' measures
        private static Vector3 P(float x, float y, float w) { return new Vector3(x, y, w); }

        private static Vector3[] Slash(float x, float y, float x1, float y1, float w, float bow) { return new[] { P(x, y, 0f), P((x + x1) / 2f - (y1 - y) * bow, (y + y1) / 2f + (x1 - x) * bow, w), P(x1, y1, 0f) }; }

        // how far towards the enemy and how high a pose stands
        private float Shift(int n)
        {
            if (n == 5) { return _form == 2 ? 34f : (_form == 3 ? 73f : 69f); }
            if (n == 7) { return -6f; }
            return 0f;
        }

        private float Lift(int n)
        {
            if (n == 7) { return -46f; }
            return 0f;
        }

        // where the kicking boot is
        private Vector2 Boot(int n)
        {
            if (_form == 0) { return n == 4 ? new Vector2(1648f, 1327f) : (n == 7 ? new Vector2(1975f, 912f) : new Vector2(1290f, 900f)); }
            if (_form == 1) { return n == 4 ? new Vector2(1657f, 1314f) : (n == 7 ? new Vector2(1992f, 889f) : new Vector2(1299f, 807f)); }
            if (_form == 3) { return n == 4 ? new Vector2(1655f, 1317f) : (n == 7 ? new Vector2(1988f, 894f) : new Vector2(1281f, 879f)); }
            return n == 7 ? new Vector2(2030f, 795f) : new Vector2(1736f, 844f);
        }

        // the boot he stands on in the finishing kick
        private Vector2 Standing() { return _form == 0 ? new Vector2(455f, 2080f) : (_form == 1 ? new Vector2(464f, 1987f) : (_form == 3 ? new Vector2(446f, 2059f) : new Vector2(629f, 2130f))); }

        // the way of the kick: x, y, half width in screen units
        private static Vector3[] Arc(int form, int n)
        {
            if (form == 0)   // base
            {
                if (n == 4) { return new[] { P(702f, 2011f, 0f), P(930f, 1920f, 12f), P(1203f, 1794f, 24f), P(1466f, 1635f, 31f), P(1659f, 1441f, 25f), P(1773f, 1259f, 0f) }; }
                if (n == 7) { return new[] { P(1215f, 1532f, 0f), P(1415f, 1452f, 12f), P(1645f, 1302f, 25f), P(1845f, 1112f, 31f), P(1995f, 922f, 24f), P(2015f, 742f, 0f) }; }
                return new[] { P(730f, 1650f, 0f), P(930f, 1540f, 13f), P(1140f, 1390f, 25f), P(1330f, 1180f, 31f), P(1440f, 960f, 24f), P(1450f, 790f, 0f) };
            }
            if (form == 1)   // Super Saiyan
            {
                if (n == 4) { return new[] { P(692f, 2012f, 0f), P(924f, 1919f, 12f), P(1203f, 1791f, 24f), P(1471f, 1628f, 31f), P(1669f, 1430f, 25f), P(1785f, 1244f, 0f) }; }
                if (n == 7) { return new[] { P(1217f, 1521f, 0f), P(1421f, 1440f, 12f), P(1655f, 1287f, 25f), P(1859f, 1093f, 31f), P(2012f, 899f, 24f), P(2033f, 716f, 0f) }; }
                return new[] { P(739f, 1557f, 0f), P(939f, 1447f, 13f), P(1149f, 1297f, 25f), P(1339f, 1087f, 31f), P(1449f, 867f, 24f), P(1459f, 697f, 0f) };
            }
            if (form == 2)   // Super Saiyan 4
            {
                if (n == 7) { return new[] { P(1270f, 1415f, 0f), P(1470f, 1335f, 12f), P(1700f, 1185f, 25f), P(1900f, 995f, 31f), P(2050f, 805f, 24f), P(2070f, 625f, 0f) }; }
                return new[] { P(926f, 1579f, 0f), P(1156f, 1419f, 13f), P(1376f, 1229f, 25f), P(1556f, 1029f, 31f), P(1676f, 859f, 24f), P(1736f, 719f, 0f) };
            }
            if (n == 4) { return new[] { P(695f, 2011f, 0f), P(926f, 1919f, 12f), P(1204f, 1791f, 24f), P(1470f, 1629f, 31f), P(1667f, 1433f, 25f), P(1782f, 1248f, 0f) }; }
            if (n == 7) { return new[] { P(1217f, 1523f, 0f), P(1420f, 1442f, 12f), P(1653f, 1290f, 25f), P(1856f, 1097f, 31f), P(2008f, 904f, 24f), P(2029f, 721f, 0f) }; }
            return new[] { P(721f, 1629f, 0f), P(921f, 1519f, 13f), P(1131f, 1369f, 25f), P(1321f, 1159f, 31f), P(1431f, 939f, 24f), P(1441f, 769f, 0f) };
        }

        private static Vector3[] Thin(int form, int n, bool second)
        {
            if (form == 0)
            {
                if (n == 4) { return second ? Slash(1431f, 1247f, 1739f, 1270f, 6f, -0.14f) : Slash(1078f, 1886f, 1523f, 1601f, 8f, -0.1f); }
                if (n == 7) { return second ? Slash(1715f, 732f, 1985f, 752f, 6f, -0.14f) : Slash(1545f, 1422f, 1875f, 1062f, 8f, -0.1f); }
                return second ? Slash(1150f, 780f, 1420f, 800f, 6f, -0.14f) : Slash(1060f, 1510f, 1320f, 1100f, 8f, -0.1f);
            }
            if (form == 1)
            {
                if (n == 4) { return second ? Slash(1436f, 1233f, 1750f, 1256f, 6f, -0.14f) : Slash(1076f, 1884f, 1529f, 1593f, 8f, -0.1f); }
                if (n == 7) { return second ? Slash(1727f, 705f, 2002f, 726f, 6f, -0.14f) : Slash(1553f, 1409f, 1890f, 1042f, 8f, -0.1f); }
                return second ? Slash(1159f, 687f, 1429f, 707f, 6f, -0.14f) : Slash(1069f, 1417f, 1329f, 1007f, 8f, -0.1f);
            }
            if (form == 2)
            {
                if (n == 7) { return second ? Slash(1770f, 615f, 2040f, 635f, 6f, -0.14f) : Slash(1600f, 1305f, 1930f, 945f, 8f, -0.1f); }
                return second ? Slash(1436f, 709f, 1706f, 729f, 6f, -0.14f) : Slash(1286f, 1389f, 1556f, 999f, 8f, -0.1f);
            }
            if (n == 4) { return second ? Slash(1435f, 1236f, 1748f, 1259f, 6f, -0.14f) : Slash(1076f, 1884f, 1528f, 1595f, 8f, -0.1f); }
            if (n == 7) { return second ? Slash(1724f, 711f, 1998f, 732f, 6f, -0.14f) : Slash(1552f, 1412f, 1886f, 1046f, 8f, -0.1f); }
            return second ? Slash(1141f, 759f, 1411f, 779f, 6f, -0.14f) : Slash(1051f, 1489f, 1311f, 1079f, 8f, -0.1f);
        }

        // the streaks behind him flying in: x, y on his back edge, length, half width
        private static Vector4[] Trail(int form)
        {
            if (form == 0) { return new[] { new Vector4(2274f, 811f, 330f, 9f), new Vector4(2199f, 958f, 290f, 12f), new Vector4(1634f, 1105f, 380f, 15f), new Vector4(1535f, 1252f, 300f, 12f), new Vector4(1542f, 1399f, 330f, 13f), new Vector4(1707f, 1546f, 420f, 19f), new Vector4(1513f, 1693f, 320f, 14f), new Vector4(1359f, 1840f, 300f, 15f), new Vector4(1264f, 1986f, 330f, 13f), new Vector4(1167f, 2133f, 250f, 11f) }; }
            if (form == 1) { return new[] { new Vector4(2196f, 703f, 330f, 9f), new Vector4(2095f, 854f, 290f, 12f), new Vector4(1535f, 1004f, 380f, 15f), new Vector4(1421f, 1155f, 300f, 12f), new Vector4(1434f, 1305f, 330f, 13f), new Vector4(1597f, 1456f, 420f, 19f), new Vector4(1402f, 1606f, 320f, 14f), new Vector4(1248f, 1757f, 300f, 15f), new Vector4(1147f, 1907f, 330f, 13f), new Vector4(1047f, 2058f, 250f, 11f) }; }
            if (form == 2) { return new[] { new Vector4(1214f, 793f, 330f, 9f), new Vector4(1118f, 925f, 290f, 12f), new Vector4(990f, 1056f, 380f, 15f), new Vector4(362f, 1187f, 300f, 12f), new Vector4(546f, 1318f, 330f, 13f), new Vector4(408f, 1449f, 420f, 19f), new Vector4(388f, 1580f, 320f, 14f), new Vector4(561f, 1711f, 300f, 15f), new Vector4(430f, 1842f, 330f, 13f), new Vector4(324f, 1974f, 250f, 11f) }; }
            return new[] { new Vector4(1354f, 646f, 330f, 9f), new Vector4(1279f, 795f, 290f, 12f), new Vector4(704f, 944f, 380f, 15f), new Vector4(604f, 1093f, 300f, 12f), new Vector4(611f, 1242f, 330f, 13f), new Vector4(778f, 1391f, 420f, 19f), new Vector4(582f, 1540f, 320f, 14f), new Vector4(426f, 1689f, 300f, 15f), new Vector4(329f, 1838f, 330f, 13f), new Vector4(230f, 1988f, 250f, 11f) };
        }

        // the other two of him while he kicks: x, y towards the enemy / down
        private Vector2 Other(int n, int i)
        {
            if (n == 4) { return i == 0 ? new Vector2(-120f, -84f) : new Vector2(-270f, 10f); }
            if (n == 7) { return i == 0 ? new Vector2(-170f, 26f) : new Vector2(-330f, -112f); }
            return i == 0 ? new Vector2(-200f, -84f) : new Vector2(-290f, 34f);
        }

        private static float Beat(int i) { return i == 0 ? 1.17f : (i == 1 ? 1.31f : (i == 2 ? 1.45f : (i == 3 ? 1.57f : (i == 4 ? 1.73f : End)))); }
        // Super Saiyan 4 has no sc_4: their high kick (sc_5) and the Pressure Sign kick (ps_4) by turns, starting and ending high
        private int Kick(int i) { return _form == 2 ? (i % 2 == 0 ? 5 : 7) : (i == 1 ? 7 : (i == 2 || i == 4 ? 5 : 4)); }

        // ------------------------------------------------------------ drawing
        private static float Win(float t, float a, float b) { return VegetaKiMoves.Win(t, a, b); }
        private static float Out(float x) { return VegetaKiMoves.Out(x); }
        private static float Smooth(float x) { x = Mathf.Clamp(x, 0f, 1f); return x * x * (3f - 2f * x); }
        private static float Rnd(float a, float b) { return VegetaKiStrokes.Rnd(a, b); }

        // the point his picture <n> stands on: <x> towards the enemy from his spot, <y> down
        private Vector2 Spot(int n, float x, float y) { return _foot + new Vector2(x * _side, y + Lift(n) * _px); }

        private Vector2 On(int n, float x, float y) { return new Vector2((x - _pics[n].GetWidth() * 0.5f) * _s, (y - _pics[n].GetHeight()) * _s); }

        private void Put(Sprite2D s, int n, float x, float y, float alpha)
        {
            if (alpha <= 0.005f) { s.Visible = false; return; }
            Texture2D pic = _pics[n];
            float k = _s;
            s.Texture = pic; s.FlipH = _side < 0f; s.GlobalScale = Vector2.One * k; s.GlobalRotation = 0f;
            s.GlobalPosition = Spot(n, x, y) - new Vector2(0f, pic.GetHeight() * k * 0.5f);
            s.Modulate = new Color(1f, 1f, 1f, alpha); s.Visible = _real.Visible;
        }

        private Vector3[] Place(int n, Vector3[] p, float wide)
        {
            for (int i = 0; i < p.Length; i++) { Vector2 q = On(n, p[i].X, p[i].Y); p[i] = P(q.X, q.Y, p[i].Z * _px * wide); }
            return p;
        }

        private void Sweep(VegetaKiStrokes ki, int n, float u, float wide, int seed)
        {
            float g = Out(u / 0.06f);
            ki.Add(Place(n, Arc(_form, n), wide), 5, 1f, g, 1f, n + seed);
            ki.Add(Place(n, Thin(_form, n, false), wide), 4, 0.55f, g, 0.8f, n + seed + 3);
            ki.Add(Place(n, Thin(_form, n, true), wide), 4, 0.55f, g, 0.8f, n + seed + 4);
        }

        // <t>: seconds since the move began, From .. Until
        internal void Draw(float t)
        {
            if (!GodotObject.IsInstanceValid(_root) || !_root.IsInsideTree()) { return; }
            _root.Visible = true;
            for (int i = 0; i < 3; i++) { _ghost[i].Visible = false; }
            for (int i = 0; i < 2; i++) { _ghostKi[i].Hide(); }
            _star.Hide(); _under.Hide(); _over.Hide();
            if (t < Near) { FlyIn(t); }
            else if (t < End) { Volley(t); }
            else { FlyHome(t); }
            Hits(t);
        }

        private void FlyIn(float t)
        {
            float go = Smooth((t - From) / 0.12f), v = 0.35f + 0.65f * Mathf.Sin(Mathf.Pi * Win(go, -0.1f, 1.1f));
            for (int k = 3; k > 0; k--) { float q = Mathf.Max(0f, go - 0.17f * k); Put(_ghost[3 - k], 3, _near * _side * q, -18f * _mv * Mathf.Sin(q * Mathf.Pi), 0.42f - 0.10f * k); }
            float x = _near * _side * go, y = -18f * _mv * Mathf.Sin(go * Mathf.Pi);
            Vector2 at = Spot(3, x, y);
            Vector4[] trail = Trail(_form);
            _under.Begin();
            for (int i = 0; i < trail.Length; i++)
            {
                Vector2 b = On(3, trail[i].X, trail[i].Y);
                float l = trail[i].Z * v * (0.8f + 0.4f * Rnd(i + Mathf.Floor(t * 20f), 3f)) * _px, w = trail[i].W * _px;
                _under.Add(new[] { P(b.X - l, b.Y + l * 0.16f, 0f), P(b.X - l * 0.55f, b.Y + l * 0.085f, w * 0.55f), P(b.X - l * 0.18f, b.Y + l * 0.03f, w), P(b.X + 26f * _px, b.Y - 4f * _px, 0f) }, 3, 1f, 1f, 0.8f, i);
            }
            _under.Show(at, _side, t, 1f);
            Put(_man, 3, x, y, 1f);
        }

        private void Volley(float t)
        {
            int i = 4;
            while (i > 0 && t < Beat(i)) { i--; }
            bool last = i == 4;
            int n = Kick(i);
            float u = t - Beat(i), x0 = _near * _side, close = 1f - Smooth(u / (last ? 0.30f : (Beat(i + 1) - Beat(i)) * 1.15f)), fade = last ? 1f - Win(t, 1.95f, End) : 1f;
            // the other two of him, fading out
            for (int m = 0; m < 2; m++)
            {
                int q = m == 0 ? (n == 7 ? 5 : 7) : (_form == 2 ? n : (n == 4 ? 5 : 4));
                Vector2 d = Other(n, m) * _px;
                float al = (0.62f - 0.12f * m) * (last ? close : 0.45f + 0.55f * close), x = x0 + Shift(q) * _px + d.X;
                _ghostKi[m].Begin();
                Sweep(_ghostKi[m], q, 0.05f + u, 0.62f, m * 7 + 7);
                _ghostKi[m].Show(Spot(q, x, d.Y), _side, t, al * 0.75f);
                Put(_ghost[m], q, x, d.Y, al);
            }
            if (i > 0 && u < 0.07f) { int was = Kick(i - 1); Put(_ghost[2], was, x0 + Shift(was) * _px, 0f, 0.55f * (1f - u / 0.07f)); }
            float cx = x0 + Shift(n) * _px;
            Vector2 at = Spot(n, cx, 0f), boot = On(n, Boot(n).X, Boot(n).Y);
            if (last) { Star(at, boot, u, t, fade); }
            _under.Begin();
            Sweep(_under, n, u, 1f, 0);
            _under.Show(at, _side, t, last ? 1f - Win(u, 0.10f, 0.24f) : 1f);
            Put(_man, n, cx, 0f, 1f);
            _over.Begin();
            if (n == 5)
            {
                Vector2 b = On(5, Standing().X, Standing().Y);
                for (int k = 0; k < 7; k++)
                {
                    float s = k > 2 && k < 6 ? 1f : -1f, l = (44f + 58f * Rnd(k + Mathf.Floor(t * 15f), 4f)) * _px * Out(u / 0.06f);
                    _over.Add(new[] { P(b.X - s * 6f * _px, b.Y + 10f * _px, 3f * _px), P(b.X + s * l * 0.45f, b.Y - s * 0.165f * l, 5.5f * _px), P(b.X + s * l, b.Y - s * (0.45f + 0.2f * Rnd(k, 8f)) * l, 0f) }, 3, 1f, 1f, 0.7f, k + 40);
                }
            }
            _over.Flare(boot.X + 6f * _px, boot.Y, (last ? 34f : 21f) * _px * (1f - 0.25f * Win(u, 0.06f, 0.2f)), n + 1, 1f);
            _over.Soft(last);
            _over.Show(at, _side, t, fade);
        }

        // the finishing kick: ki bursts out of his boot in long torn spikes
        private void Star(Vector2 at, Vector2 b, float u, float t, float fade)
        {
            float g = Out(u / 0.07f), k = Mathf.Floor(t * 15f);
            _star.Begin();
            for (int i = 0; i < 34; i++)
            {
                float an = 6.2832f * (i * 0.618f - Mathf.Floor(i * 0.618f)) + 0.25f * (Rnd(i, 3f) - 0.5f), c = Mathf.Cos(an), s = Mathf.Sin(an), big = Mathf.Pow(Rnd(i, 7f), 2.2f);
                float l = (46f + 185f * big) * (0.72f + 0.38f * c) * (0.86f + 0.28f * Rnd(i + k, 2f)) * g * _px, w = (3.2f + 8.5f * big) * _px * (1f - 0.35f * Win(u, 0.12f, 0.3f)), bow = (Rnd(i, 12f) - 0.5f) * 0.16f * l;
                _star.Add(new[] { P(b.X + c * 10f * _px, b.Y + s * 10f * _px, w * 0.7f), P(b.X + c * l * 0.42f - s * bow, b.Y + s * l * 0.42f + c * bow, w), P(b.X + c * l, b.Y + s * l, 0f) }, 2, big > 0.3f ? 1f : 0.6f, 1f, 0.5f, i);
            }
            _star.Flare(b.X + 6f * _px, b.Y, 34f * _px * (1f - 0.25f * Win(u, 0.06f, 0.2f)), 6f, 1f);   // the same flare burns over his boot (Volley); here it melts into the spikes
            _star.Show(at, _side, t, fade);
        }

        private void FlyHome(float t)
        {
            float back = Smooth(Win(t, End, Until)), x0 = _near * _side;
            if (t < 2.12f) { int was = Kick(4); Put(_ghost[0], was, x0 + Shift(was) * _px, 0f, 1f - Win(t, End, 2.12f)); }
            for (int k = 2; k > 0; k--)
            {
                float q = Mathf.Max(0f, back - 0.2f * k);
                if (back < 1f) { Put(_ghost[3 - k], 6, x0 * (1f - q), -18f * _mv * Mathf.Sin(q * Mathf.Pi), 0.36f - 0.12f * k); }
            }
            Put(_man, 6, x0 * (1f - back), -18f * _mv * Mathf.Sin(back * Mathf.Pi), 1f);
        }

        // every kick lands
        private void Hits(float t)
        {
            for (int i = 0; i < 5; i++)
            {
                float q = t - Beat(i) - (i == 4 ? 0.05f : 0.03f), k = i == 4 ? 1.7f : 0.85f;
                Vector2 at = _target + (i == 4 ? new Vector2(0f, -10f) : new Vector2(-(16f - 10f * (i % 3)) * _side, -34f + 26f * (i * 2 % 4))) * _px;
                VegetaKiMoves.SetBurst(_burst[i], at, 46f * k * _px, q, 0.26f * Mathf.Sqrt(k), t + i);
                _sparks[i].Set(at, q);
                if (i == 4) { float r = (40f + 190f * Out(q / 0.3f)) * _px; VegetaKiMoves.SetRing(_ring, _target, new Vector2(r, r), t, q >= 0f ? 1f - Win(q, 0.12f, 0.34f) : 0f, 1.1f); }
            }
        }
    }
}
