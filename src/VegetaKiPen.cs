using System;
using System.Collections.Generic;
using Godot;
using VegetaMod.VegetaCode.Characters;

namespace VegetaMod.VegetaCode.Presentation
{
    internal sealed class VegetaKiPen
    {
        private sealed class Slot
        {
            internal Node2D Node;
            internal readonly Dictionary<string, Sprite2D> Pics = new Dictionary<string, Sprite2D>();
            internal CanvasItem Shown;
            internal MeshInstance2D Ink;
            internal ArrayMesh Mesh;
            internal VegetaKiStrokes Flow;
        }

        internal static readonly Vector3[] Orange = { new Vector3(1f, 0.52f, 0.10f), new Vector3(1f, 0.88f, 0.60f) };
        internal static readonly Vector3[] Violet = { new Vector3(0.80f, 0.16f, 1f), new Vector3(0.95f, 0.74f, 1f) };
        internal static readonly Vector3[] Cyan = { new Vector3(0.10f, 0.74f, 1f), new Vector3(0.66f, 0.96f, 1f) };
        internal static readonly Vector3[] Green = { new Vector3(0.20f, 1f, 0.35f), new Vector3(0.75f, 1f, 0.78f) };
        internal static readonly Vector3[] Warm = { new Vector3(1f, 0.80f, 0.30f), new Vector3(1f, 0.97f, 0.78f) };
        private static readonly Vector3 White = new Vector3(1f, 0.98f, 0.92f);

        private static readonly Dictionary<string, Shader> Shaders = new Dictionary<string, Shader>();
        private readonly Node2D _root = new Node2D();
        private readonly List<Slot> _slots = new List<Slot>();
        private int _n;
        internal float G = 1f;

        internal VegetaKiPen(Node parent, string name, int z)
        {
            _root.Name = name; _root.ZIndex = z;
            parent.AddChild(_root);
        }

        // behind him: a child of his own sprite that is drawn before it
        internal static VegetaKiPen Behind(Sprite2D model, string name)
        {
            Node2D holder = new Node2D(); holder.Name = name + "Back"; holder.ShowBehindParent = true;
            model.AddChild(holder, false, Node.InternalMode.Disabled);
            VegetaKiPen pen = new VegetaKiPen(holder, name, 0);
            pen._holder = holder;
            return pen;
        }

        private Node2D _holder;
        private Sprite2D _last;   // the square drawn last
        internal Node2D Root { get { return _root; } }
        internal bool Alive { get { return GodotObject.IsInstanceValid(_root) && _root.IsInsideTree(); } }
        internal void Free() { Node2D n = _holder ?? _root; if (GodotObject.IsInstanceValid(n)) { n.QueueFree(); } }

        internal static float Rnd(float a, float b) { return VegetaKiStrokes.Rnd(a, b); }
        internal static float Win(float t, float a, float b) { return Mathf.Clamp((t - a) / (b - a), 0f, 1f); }
        internal static float Out(float x) { x = Mathf.Clamp(x, 0f, 1f); return 1f - (1f - x) * (1f - x); }
        internal static float Soft(float x) { x = Mathf.Clamp(x, 0f, 1f); return x * x * (3f - 2f * x); }
        internal static Vector2 Dir(float an) { return new Vector2(Mathf.Cos(an), Mathf.Sin(an)); }

        internal void Begin() { _n = 0; }

        internal void End()
        {
            for (int i = _n; i < _slots.Count; i++) { if (GodotObject.IsInstanceValid(_slots[i].Node)) { _slots[i].Node.Visible = false; } }
        }

        private Slot Next()
        {
            if (!Alive) { return null; }
            Slot s;
            if (_n < _slots.Count) { s = _slots[_n]; }
            else { s = new Slot(); s.Node = new Node2D(); _root.AddChild(s.Node); _slots.Add(s); }
            _n++;
            s.Node.Visible = true;
            return s;
        }

        private static void Turn(Slot s, CanvasItem on)
        {
            if (s.Shown != null && s.Shown != on && GodotObject.IsInstanceValid(s.Shown)) { s.Shown.Visible = false; }
            s.Shown = on; on.Visible = true;
        }

        private static Shader Get(string kind, string code)
        {
            Shader sh;
            if (Shaders.TryGetValue(kind, out sh) && GodotObject.IsInstanceValid(sh)) { return sh; }
            sh = new Shader(); sh.Code = code; Shaders[kind] = sh;
            return sh;
        }

        // one square with a shader on it: <x> and <y> are its whole edges
        private ShaderMaterial Quad(string kind, string code, Vector2 at, Vector2 x, Vector2 y, float t, float fade, Vector3[] c)
        {
            if (fade <= 0.004f) { return null; }
            Slot s = Next();
            if (s == null) { return null; }
            Sprite2D p;
            if (!s.Pics.TryGetValue(kind, out p))
            {
                ShaderMaterial made = new ShaderMaterial(); made.Shader = Get(kind, code);
                p = VegetaChargeOrb.Make("Ki", made); p.ZIndex = 0;
                s.Node.AddChild(p); s.Pics[kind] = p;
            }
            Turn(s, p);
            p.GlobalTransform = new Transform2D(x / 4f, y / 4f, at);
            _last = p;
            ShaderMaterial m = (ShaderMaterial)p.Material;
            m.SetShaderParameter("t", t); m.SetShaderParameter("fade", fade);
            if (c != null) { m.SetShaderParameter("glow", c[0]); m.SetShaderParameter("pale", c[1]); }
            return m;
        }

        private ShaderMaterial Square(string kind, string code, Vector2 at, float w, float h, float t, float fade, Vector3[] c)
        {
            return Quad(kind, code, at, new Vector2(w * G, 0f), new Vector2(0f, h * G), t, fade, c);
        }

        // ------------------------------------------------------------ ki
        // <turn>: null, or how far Stardust Breaker's rainbow has turned
        internal void Ball(Vector2 at, float r, float t, Vector3[] c, float hole = 0f, float fade = 1f, float? turn = null)
        {
            if (r < 1.5f) { return; }
            float room = VegetaKiBall.Room;
            ShaderMaterial m = turn.HasValue ? Square("rainball", VegetaKiPenShaders.Rainbow(VegetaKiMoves.BallCode), at, r * room * 2f, r * room * 2f, t, fade, null) : Square("ball", VegetaKiMoves.BallCode, at, r * room * 2f, r * room * 2f, t, fade, c);
            if (m == null) { return; }
            m.SetShaderParameter("room", room); m.SetShaderParameter("hole", hole);
            if (turn.HasValue) { Hue(m, turn.Value, Vector2.One); }
        }

        private static void Hue(ShaderMaterial m, float turn, Vector2 shape, float middle = 0.5f) { m.SetShaderParameter("centre", new Vector2(middle, 0.5f)); m.SetShaderParameter("turn", turn); m.SetShaderParameter("shape", shape); }

        // it lands: swells and burns away from the inside
        internal void Boom(Vector2 at, float r, float u, float life, float t, Vector3[] c, float? turn = null)
        {
            float p = u / life;
            if (p < 0f || p >= 1f) { return; }
            Ball(at, r * (0.45f + 0.55f * Out(p / 0.45f)), t, c, Mathf.Max(0f, (p - 0.30f) / 0.70f) * 1.5f, 1f - Win(p, 0.8f, 1f), turn);
        }

        internal void Comet(Vector2 from, Vector2 at, float r, float t, Vector3[] c, float reach = 5.6f, float fade = 1f, bool tip = false, float? turn = null)
        {
            const float tall = 1.6f;
            Vector2 way = at - from;
            float unit = r * G, len = Mathf.Min(reach, way.Length() / Mathf.Max(unit, 1f));
            if (len < 0.05f || r <= 0f) { return; }
            Vector2 dir = way.Normalized(), down = new Vector2(-dir.Y, dir.X), x = dir * (len * unit), y = down * (tall * 2f * unit), mid = at - dir * (len * unit * 0.5f);
            ShaderMaterial m = turn.HasValue ? Quad("raintail", VegetaKiPenShaders.Rainbow(VegetaKiMoves.TailCode), mid, x, y, t, fade, null) : Quad("tail", VegetaKiMoves.TailCode, mid, x, y, t, fade, c);
            if (m == null) { return; }
            m.SetShaderParameter("len", len); m.SetShaderParameter("tall", tall); m.SetShaderParameter("px", 1f / Mathf.Max(unit, 1f)); m.SetShaderParameter("tip", tip ? 1f : 0f);
            if (turn.HasValue) { Hue(m, turn.Value + dir.Angle() / Mathf.Tau, new Vector2(len, tall * 2f), 1f); }   // the colours turn round the ball
        }

        internal void Shot(Vector2 from, Vector2 at, float r, float t, Vector3[] c, float reach = 5.6f) { Comet(from, at, r, t, c, reach); Ball(at, r, t, c); }

        // a ball on a curved way, <e> 0..1 along it, its tail lying along the same curve
        internal void Arc(Vector2 from, Vector2 to, float e, float r, float t, Vector3[] c, float tail, float bow, float fade = 1f, bool head = true)
        {
            float unit = r * G, way = from.DistanceTo(to) / Mathf.Max(unit, 1f), side = bow / Mathf.Max(r, 0.5f), wide = Mathf.Abs(side) + 5f;
            if (way < 0.5f) { return; }
            if (e > 0.001f)
            {
                Vector2 dir = (to - from).Normalized(), down = new Vector2(-dir.Y, dir.X);
                ShaderMaterial m = Quad("arc", VegetaKiMoves.ArcCode, (from + to) * 0.5f, dir * ((way + 4f) * unit), down * (wide * 2f * unit), t, fade, c);
                if (m != null)
                {
                    m.SetShaderParameter("way", way); m.SetShaderParameter("bow", side); m.SetShaderParameter("at", e); m.SetShaderParameter("tail", tail);
                    m.SetShaderParameter("wide", wide); m.SetShaderParameter("px", 1f / Mathf.Max(unit, 1f));
                }
            }
            if (head) { Ball(VegetaKiMoves.OnArc(from, to, bow * G, e), r, t, c); }
        }

        // <half>: only the near half of it (what goes round in front of someone)
        internal void Ring(Vector2 at, float rx, float ry, float t, float fade, Vector3[] c, float width = 1f, bool half = false, float? turn = null)
        {
            if (rx <= 1f || ry <= 1f) { return; }
            ShaderMaterial m = turn.HasValue ? Square("rainring", VegetaKiPenShaders.Rainbow(VegetaKiMoves.RingCode), at, rx * 3f, ry * 3f, t, fade, null) : Square("ring", VegetaKiMoves.RingCode, at, rx * 3f, ry * 3f, t, fade, c);
            if (m == null) { return; }
            m.SetShaderParameter("width", width); m.SetShaderParameter("cut", half ? 1f : 0f);
            if (turn.HasValue) { Hue(m, turn.Value, Vector2.One); }
        }

        // ki bursting out of a fist: short jagged spikes that jump
        internal void Burst(Vector2 at, float r, float t, Vector3[] c, float fade, float seed = 0f, float? turn = null)
        {
            if (r <= 1f) { return; }
            ShaderMaterial m = turn.HasValue ? Square("rainflare", VegetaKiPenShaders.Rainbow(VegetaKiPenShaders.Flare), at, r * 7.2f, r * 7.2f, t, fade, null) : Square("flare", VegetaKiPenShaders.Flare, at, r * 7.2f, r * 7.2f, t, fade, c);
            if (m == null) { return; }
            m.SetShaderParameter("seed", seed); m.SetShaderParameter("px", 1f / r);
            if (turn.HasValue) { Hue(m, turn.Value, Vector2.One); }
        }

        internal void Muzzle(Vector2 at, float u, float s, float t, Vector3[] c, float way)
        {
            if (u < 0f || u >= 0.22f) { return; }
            Burst(at, 30f * s * Out(u / 0.05f) * (1f - 0.75f * Win(u, 0.06f, 0.20f)), t, c, 1f - Win(u, 0.12f, 0.20f), 2f);
            Spray(at, u, 0.22f, c, 9, 260f * s, 620f * s, way, 0.75f, 0f, 3, 5.5f * Mathf.Sqrt(s));
        }

        internal void Land(Vector2 at, float u, float s, float t, Vector3[] c, float? turn = null)
        {
            if (u >= 0f && u < 0.32f) { float e = Out(u / 0.28f), g = Win(u, 0.10f, 0.28f); Ring(at, (40f + 88f * e) * s, (30f + 62f * e) * s, t, 1f - g * g, c, 1.3f * (1f - 0.85f * Win(u, 0.06f, 0.28f)), false, turn); }
            Boom(at, 52f * s, u, 0.36f, t, c, turn);
            if (!turn.HasValue) { Sparks(at, u, 0.32f, c, 18, 260f * s, 640f * s, 500f, 7); }
        }

        // ------------------------------------------------------------ meshes: streaks, sparks, stones, lightning
        private readonly List<Vector2> _p = new List<Vector2>();
        private readonly List<Color> _c = new List<Color>();
        private readonly List<int> _low = new List<int>(), _top = new List<int>();

        private void Start() { _p.Clear(); _c.Clear(); _low.Clear(); _top.Clear(); }

        private void Finish(float fade)
        {
            if (_p.Count == 0 || fade <= 0.004f) { return; }
            Slot s = Next();
            if (s == null) { return; }
            if (s.Ink == null)
            {
                ShaderMaterial m = new ShaderMaterial(); m.Shader = Get("mesh", VegetaKiPenShaders.Mesh);
                s.Mesh = new ArrayMesh(); s.Ink = new MeshInstance2D(); s.Ink.Mesh = s.Mesh; s.Ink.Material = m; s.Node.AddChild(s.Ink);
            }
            Turn(s, s.Ink);
            s.Ink.GlobalTransform = Transform2D.Identity;
            Color[] c = _c.ToArray();
            if (fade < 1f) { for (int i = 0; i < c.Length; i++) { c[i] = new Color(c[i].R * fade, c[i].G * fade, c[i].B * fade, c[i].A * fade); } }
            _low.AddRange(_top);
            Godot.Collections.Array a = new Godot.Collections.Array();
            a.Resize((int)Mesh.ArrayType.Max);
            a[(int)Mesh.ArrayType.Vertex] = _p.ToArray(); a[(int)Mesh.ArrayType.Color] = c; a[(int)Mesh.ArrayType.Index] = _low.ToArray();
            s.Mesh.ClearSurfaces();
            s.Mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, a);
        }

        private int Point(Vector2 p, Color c) { _p.Add(p); _c.Add(c); return _p.Count - 1; }
        private static void Tri(List<int> on, int a, int b, int c) { on.Add(a); on.Add(b); on.Add(c); }
        private static Color Ink(Vector3 c, float a) { return new Color(c.X * a, c.Y * a, c.Z * a, a); }

        private static readonly float[] Steps = { 0f, 2f, 5f, 9f, 15f, 24f };
        private readonly int[] _row = new int[8], _was = new int[8];

        // a pointed bit from <tail> to <head>, widest <mid> of the way; its light is a blur of s1 and s2 units, g1 and g2 strong
        private void Bit(Vector2 tail, Vector2 head, float k, float mid, float al, Vector3 core, Vector3 glow, float s1, float g1, float s2, float g2)
        {
            Vector2 d = head - tail;
            float l = d.Length();
            if (l < 0.01f || k <= 0f || al <= 0.01f) { return; }
            d /= l;
            Vector2 n = new Vector2(-d.Y, d.X), m = tail + d * (l * mid);
            float w = k * 1.1f, kk = k * G, f1 = g1 * Mathf.Min(1f, w / (s1 * 2.5f)), f2 = s2 > 0f ? g2 * Mathf.Min(1f, w / (s2 * 2.5f)) : 0f;
            for (int j = 0; j < Steps.Length; j++)
            {
                float o = Steps[j], q = o + k * 0.3f, v = (f1 * Mathf.Exp(-q * q / (2f * s1 * s1)) + (s2 > 0f ? f2 * Mathf.Exp(-q * q / (2f * s2 * s2)) : 0f)) * al;
                if (j == Steps.Length - 1) { v = 0f; }
                v = Mathf.Min(v, 1f); o *= G;
                Color c = new Color(glow.X * v, glow.Y * v, glow.Z * v, 0f);
                float e = o * 0.75f;
                _row[0] = Point(tail - d * o, c); _row[1] = Point(tail + n * e, c); _row[2] = Point(m + n * (kk + o), c); _row[3] = Point(head + n * e, c);
                _row[4] = Point(head + d * o, c); _row[5] = Point(head - n * e, c); _row[6] = Point(m - n * (kk + o), c); _row[7] = Point(tail - n * e, c);
                if (j > 0) { for (int i = 0; i < 8; i++) { int b = (i + 1) % 8; Tri(_low, _was[i], _was[b], _row[b]); Tri(_low, _was[i], _row[b], _row[i]); } }
                Array.Copy(_row, _was, 8);
                if (v <= 0.004f) { break; }
            }
            Color ink = Ink(core, al), none = new Color(0f, 0f, 0f, 0f);
            float edge = 0.7f * G;
            int a0 = Point(tail, ink), a1 = Point(m + n * kk, ink), a2 = Point(head, ink), a3 = Point(m - n * kk, ink), b1 = Point(m + n * (kk + edge), none), b3 = Point(m - n * (kk + edge), none);
            Tri(_top, a0, a1, a2); Tri(_top, a0, a2, a3); Tri(_top, a0, b1, a1); Tri(_top, a1, b1, a2); Tri(_top, a0, a3, b3); Tri(_top, a3, a2, b3);
        }

        // streaks of ki: Streaks(c), Streak(...) for each, Done()
        private Vector3 _core, _glow;
        internal void Streaks(Vector3[] c) { Start(); _core = c[1] * 0.35f + new Vector3(0.65f, 0.65f, 0.65f); _glow = c[0]; }
        // streaks of one deep colour, not white in the middle
        internal void Streaks(Vector3 core, Vector3 glow) { Start(); _core = core; _glow = glow; }
        // the next streaks in another colour
        internal void Tint(Vector3[] c) { _core = c[1] * 0.35f + new Vector3(0.65f, 0.65f, 0.65f); _glow = c[0]; }
        internal void Streak(Vector2 tail, Vector2 head, float k, float al) { if (al > 0.02f) { Bit(tail, head, k * Mathf.Sqrt(al), 0.6f, Mathf.Min(1f, al * 1.5f), _core, _glow, 2.9f, 1.5f, 10f, 1.6f); } }
        internal void Done(float fade = 1f) { Finish(fade); }

        private void Throw(Vector2 at, float an, float v, float fall, float u, float life, float all, float w, float len, int i, Vector3 core, Vector3 glow, float s1)
        {
            Func<float, Vector2> go = delegate (float s) { float r = v * s * (1f - 0.35f * s / all); return at + new Vector2(Mathf.Cos(an) * r, Mathf.Sin(an) * r + fall * s * s) * G; };
            Bit(go(Mathf.Max(0f, u - len - len * Rnd(i, 9))), go(u), w * Mathf.Sqrt(1f - u / life), 0.75f, 1f, core, glow, s1, 2.2f, 0f, 0f);
        }

        internal void Sparks(Vector2 at, float u, float all, Vector3[] c, int count, float slow, float fast, float fall, int seed, float w = 6.5f, float len = 0.06f)
        {
            if (u < 0f || u > all) { return; }
            Start();
            Vector3 core = c[1] * 0.4f + new Vector3(0.6f, 0.6f, 0.6f);
            for (int i = 0; i < count; i++)
            {
                float life = all * (0.6f + 0.4f * Rnd(i, seed + 2));
                if (u < life) { Throw(at, Mathf.Tau * (i + 0.7f * Rnd(i, seed)) / count, slow + (fast - slow) * Rnd(i, seed + 1), fall, u, life, all, w, len, i, core, c[0], 3.2f); }
            }
            Finish(1f);
        }

        // the same bits, thrown one way
        internal void Spray(Vector2 at, float u, float all, Vector3[] c, int count, float slow, float fast, float way, float spread, float fall, int seed, float w = 6.5f, float len = 0.06f)
        {
            if (u < 0f || u > all) { return; }
            Start();
            Vector3 core = c[1] * 0.4f + new Vector3(0.6f, 0.6f, 0.6f);
            for (int i = 0; i < count; i++)
            {
                float life = all * (0.6f + 0.4f * Rnd(i, seed + 2));
                if (u < life) { Throw(at, way + spread * (2f * (i + 0.5f) / count - 1f) + (Rnd(i, seed) - 0.5f) * 0.3f, slow + (fast - slow) * Rnd(i, seed + 1), fall, u, life, all, w, len, i, core, c[0], 4.3f); }
            }
            Finish(1f);
        }

        // a sharp glint of ki that opens and thins away
        internal void Star(Vector2 at, float len, float u, float life, Vector3[] c, float rot = 0f, int n = 4)
        {
            if (u < 0f || u >= life) { return; }
            float p = u / life, g = Win(p, 0.45f, 1f), k = Out(p / 0.35f) * (1f - g * g * 0.6f), al = 1f - Win(p, 0.4f, 1f);
            Streaks(c);
            for (int i = 0; i < n; i++) { Streak(at + Dir(rot + i * Mathf.Tau / n) * (len * (i % 2 == 0 ? 1f : 0.62f) * k * G), at, 5.2f * (1f - 0.6f * p), al); }
            Done();
        }

        // streaks of ki rising round someone who stands on <foot>
        internal void Rise(Vector2 foot, float u, float life, Vector3[] c, int n, float w, float high, int seed)
        {
            if (u < 0f || u >= life) { return; }
            Streaks(c);
            for (int i = 0; i < n; i++)
            {
                float v = u - life * 0.55f * Rnd(i, seed), p = v / (life * 0.45f);
                if (p < 0f || p >= 1f) { continue; }
                Vector2 at = foot + new Vector2((Rnd(i, seed + 1) - 0.5f) * 2f * w, -high * p * (0.6f + 0.5f * Rnd(i, seed + 2))) * G;
                float half = (17f + 23f * Rnd(i, seed + 3)) * G;
                Streak(at + new Vector2(0f, half), at - new Vector2(0f, half), 1.8f + 2.2f * Rnd(i, seed + 4), Mathf.Sin(p * Mathf.Pi));
            }
            Done();
        }

        internal void Gather(Vector2 at, float t, float first, float spread, float fly, int n, float r0, float r1, float squash, float trail, float w0, float w1, Vector3[] c, int seed, float tall = 0f)
        {
            Streaks(c);
            for (int i = 0; i < n; i++)
            {
                float v = (t - first - spread * Rnd(i, seed)) / fly;
                if (v <= 0f || v >= 1f) { continue; }
                float far = r0 + r1 * Rnd(i, seed + 2), p0 = Mathf.Max(0f, v - trail);
                Vector2 d = Dir(Mathf.Tau * Rnd(i, seed + 1)) * new Vector2(1f, squash), to = at + new Vector2(0f, (Rnd(i, seed + 3) - 0.5f) * tall * G);
                Streak(to + d * (far * (1f - Mathf.Pow(p0, 1.5f)) * G), to + d * (far * (1f - Mathf.Pow(v, 1.5f)) * G), w0 + w1 * Rnd(i, seed + 4), Mathf.Pow(Mathf.Sin(v * Mathf.Pi), 0.6f));
            }
            Done();
        }

        // a shape in one colour, soft at the very edge; its points must all be seen from its middle
        private void Shape(Vector2[] q, Vector3 colour, float al, bool top)
        {
            Vector2 mid = Vector2.Zero;
            foreach (Vector2 v in q) { mid += v; }
            mid /= q.Length;
            Color ink = Ink(colour, al), none = new Color(0f, 0f, 0f, 0f);
            int m = Point(mid, ink), first = _p.Count;
            foreach (Vector2 v in q) { Point(v, ink); Point(v + (v - mid).Normalized() * (0.9f * G), none); }
            List<int> on = top ? _top : _low;
            for (int i = 0; i < q.Length; i++)
            {
                int a = first + i * 2, b = first + (i + 1) % q.Length * 2;
                Tri(on, m, a, b); Tri(on, a, a + 1, b + 1); Tri(on, a, b + 1, b);
            }
        }

        // the arm coming down: a hard sweep round <at> from <from>, <turn> further, thin where it began and <w> thick (half) where the fist is; <side> -1: mirrored
        internal void Sweep(Vector2 at, float r, float from, float turn, float w, float thick, float side, Vector3 colour, float fade)
        {
            if (turn <= 0f || thick <= 0f) { return; }
            Start();
            Color ink = Ink(colour, 1f), none = new Color(0f, 0f, 0f, 0f);
            int was = 0;
            for (int j = 0; j <= 24; j++)
            {
                float q = from + turn * j / 24f, k = (w * Mathf.Pow(j / 24f, 1.4f) + 0.4f) * thick;
                Vector2 d = new Vector2(Mathf.Cos(q) * side, Mathf.Sin(q)) * G;
                int a = Point(at + d * (r + k + 0.9f), none); Point(at + d * (r + k), ink); Point(at + d * (r - k), ink); Point(at + d * (r - k - 0.9f), none);
                if (j > 0) { for (int i = 0; i < 3; i++) { Tri(_top, was + i, was + i + 1, a + i); Tri(_top, was + i + 1, a + i + 1, a + i); } }
                was = a;
            }
            Finish(fade);
        }

        // stones knocked out of the ground
        internal void Chips(Vector2 at, float u, int n, float slow, float fast, int seed, float big = 8f)
        {
            const float all = 0.75f;
            if (u < 0f || u >= all) { return; }
            Start();
            for (int i = 0; i < n; i++)
            {
                float v = slow + (fast - slow) * Rnd(i, seed + 1), way = i % 2 == 1 ? 1f : -1f, an = -Mathf.Pi / 2f + way * (0.25f + 0.85f * Rnd(i, seed)), floor = 6f + 22f * Rnd(i, seed + 5);
                float x = way * (66f + 60f * Rnd(i, seed + 4)) + Mathf.Cos(an) * v * u, y = Mathf.Sin(an) * v * u + 1125f * u * u;
                float s = big * (0.5f + 0.8f * Rnd(i, seed + 2)) * (1f - Win(u, all * 0.7f, all)), q = u * (9f + 14f * Rnd(i, seed + 3)) * way;
                if (s <= 0.05f) { continue; }
                if (y > floor) { y = floor; q = i; }
                Vector2 mid = at + new Vector2(x, y) * G;
                Vector2[] big5 = new Vector2[5], lit = new Vector2[5];
                for (int k = 0; k < 5; k++)
                {
                    Vector2 o = Dir(q + k * 1.2566f + Rnd(i, k) * 0.5f) * (s * (0.7f + 0.5f * Rnd(i, k + 7)) * G);
                    big5[k] = mid + o; lit[k] = mid + o * 0.62f - new Vector2(0.18f, 0.22f) * (s * G);
                }
                Shape(big5, new Vector3(0.13f, 0.14f, 0.09f), 1f, false); Shape(lit, new Vector3(0.40f, 0.41f, 0.30f), 1f, true);
            }
            Finish(1f);
        }

        // healing crosses: a white-hot cross with a rim of ki and its light
        internal void Cross(Vector2 at, float size, Vector3[] c)
        {
            if (size <= 1f) { return; }
            Start();
            Vector3 rim = c[0] * 0.55f + c[1] * 0.45f, heart = new Vector3(0.97f, 1f, 0.94f);
            for (int k = 0; k < 2; k++)
            {
                float s = (k == 0 ? size : size * 0.72f) * G, a = 0.16f * s, b = 0.5f * s;
                Vector2[] q = { new Vector2(-a, -b), new Vector2(a, -b), new Vector2(a, -a), new Vector2(b, -a), new Vector2(b, a), new Vector2(a, a), new Vector2(a, b), new Vector2(-a, b), new Vector2(-a, a), new Vector2(-b, a), new Vector2(-b, -a), new Vector2(-a, -a) };
                if (k == 0)
                {
                    int was = -1;
                    foreach (float o in Steps)
                    {
                        float v = o >= 24f ? 0f : 0.62f * Mathf.Exp(-o * o / 90f) + 0.18f * Mathf.Exp(-o / 9f);
                        int row = _p.Count;
                        foreach (Vector2 p in q) { Point(at + p + p.Normalized() * (o * G), new Color(c[0].X * v, c[0].Y * v, c[0].Z * v, v * 0.75f)); }
                        if (was >= 0) { for (int i = 0; i < 12; i++) { int j = (i + 1) % 12; Tri(_low, was + i, was + j, row + j); Tri(_low, was + i, row + j, row + i); } }
                        was = row;
                    }
                }
                for (int i = 0; i < 12; i++) { q[i] += at; }
                Shape(q, k == 0 ? rim : heart, 1f, true);
            }
            Finish(1f);
        }

        internal void Bolts() { Start(); }

        internal void Bolt(Vector2 from, Vector2 to, float w, float t, int i, int seed, Vector3[] c)
        {
            const int n = 8;
            float k = Mathf.Floor(t * 14f), len = from.DistanceTo(to);
            if (len < 2f) { return; }
            Vector2 d = (to - from) / len, side = new Vector2(-d.Y, d.X);
            Vector2[] p = new Vector2[n + 1];
            for (int j = 0; j <= n; j++)
            {
                bool inner = j > 0 && j < n;
                float off = inner ? (Rnd(k * 3.1f + i * 7 + j, seed) - 0.5f) * len * 0.26f : 0f, on = inner ? (Rnd(k + i * 5 + j, seed + 3) - 0.5f) * len * 0.06f : 0f;
                p[j] = from + d * (len * j / n + on) + side * off;
            }
            Vector3 core = c[1] * 0.5f + new Vector3(0.5f, 0.5f, 0.5f);
            w *= G;
            for (int j = 0; j < n; j++) { Piece(p[j], p[j + 1], w * Mathf.Pow(1f - (float)j / n, 0.7f), w * Mathf.Pow(1f - (j + 1f) / n, 0.7f), core, c[0]); }
            for (int b = 3; b <= 5; b += 2)
            {
                float g = (Rnd(i + b, k) - 0.5f) * 2f, sg = g < 0f ? -1f : 1f, an = Mathf.Atan2(d.Y, d.X) + sg * (0.5f + 0.5f * Mathf.Abs(g));
                Vector2 q = p[b] + Dir(an) * (len * 0.13f), r = q + Dir(an - 0.7f * sg) * (len * 0.12f);
                Piece(p[b], q, w * 0.55f, w * 0.32f, core, c[0]); Piece(q, r, w * 0.32f, 0f, core, c[0]);
            }
        }

        private void Piece(Vector2 a, Vector2 b, float w0, float w1, Vector3 core, Vector3 glow)
        {
            Vector2 d = (b - a).Normalized(), n = new Vector2(-d.Y, d.X);
            Color ink = Ink(core, 1f), none = new Color(0f, 0f, 0f, 0f);
            float e = 0.7f * G;
            int p0 = Point(a + n * w0, ink), p1 = Point(b + n * w1, ink), p2 = Point(b - n * w1, ink), p3 = Point(a - n * w0, ink), q0 = Point(a + n * (w0 + e), none), q1 = Point(b + n * (w1 + e), none), q2 = Point(b - n * (w1 + e), none), q3 = Point(a - n * (w0 + e), none);
            Tri(_top, p0, p1, p2); Tri(_top, p0, p2, p3); Tri(_top, q0, q1, p1); Tri(_top, q0, p1, p0); Tri(_top, p3, p2, q2); Tri(_top, p3, q2, q3);
            float s = 4.6f, f0 = Mathf.Min(1f, 2.6f * Mathf.Min(1f, w0 / G * 2f / (s * 2.5f))), f1 = Mathf.Min(1f, 2.6f * Mathf.Min(1f, w1 / G * 2f / (s * 2.5f)));
            for (int sg = -1; sg <= 1; sg += 2)
            {
                int la = -1, lb = -1;
                foreach (float o in Steps)
                {
                    float v = o >= 15f ? 0f : 0.8f * Mathf.Exp(-o * o / (2f * s * s));
                    int na = Point(a + n * (sg * (w0 + o * G)) - d * (o * 0.3f * G), new Color(glow.X * v * f0, glow.Y * v * f0, glow.Z * v * f0, 0.45f * v * f0)), nb = Point(b + n * (sg * (w1 + o * G)) + d * (o * 0.3f * G), new Color(glow.X * v * f1, glow.Y * v * f1, glow.Z * v * f1, 0.45f * v * f1));
                    if (la >= 0) { Tri(_low, la, lb, nb); Tri(_low, la, nb, na); }
                    la = na; lb = nb;
                    if (o >= 15f) { break; }
                }
            }
        }

        internal void BoltsDone(float fade) { Finish(fade); }

        // sharp lightning that crawls over someone
        internal void Crawl(Vector2 at, float t, int n, float rx, float ry, float len, float w, float al, Vector3[] c, int seed)
        {
            if (al <= 0.004f) { return; }
            float k = Mathf.Floor(t * 14f);
            Bolts();
            for (int i = 0; i < n; i++)
            {
                if (Rnd(k + i * 3, seed) < 0.30f) { continue; }
                float g = 6.283f * ((float)i / n + Rnd(k * 1.7f + i, seed + 1) * 0.2f), q = g + (Rnd(k + i, seed + 4) - 0.5f) * 2.4f;
                Vector2 a = at + new Vector2(Mathf.Cos(g) * rx * (0.55f + 0.45f * Rnd(k + i, seed + 2)), Mathf.Sin(g) * ry * (0.55f + 0.45f * Rnd(k + i, seed + 3))) * G;
                Bolt(a, a + Dir(q) * (len * (0.6f + 0.7f * Rnd(k + i, seed + 5)) * G), w, t, i, seed, c);
            }
            BoltsDone(al);
        }

        // ------------------------------------------------------------ blows of the fist
        private static Vector2[] Spiky(float r, float seed, float rot, float reach, float inn)
        {
            Vector2[] p = new Vector2[25];
            for (int i = 0; i < 24; i++)
            {
                float an = rot + Mathf.Pi * i / 12f + (Rnd(i, seed) - 0.5f) * 0.16f, f = Mathf.Cos(an - rot), al = 1f + (reach - 1f) * Mathf.Pow(Mathf.Max(0f, f), 3f) + 0.25f * Mathf.Pow(Mathf.Max(0f, -f), 4f);
                p[i] = Dir(an) * (r * (i % 2 == 0 ? al * (0.72f + 0.55f * Rnd(i, seed + 1)) : inn * (0.8f + 0.4f * Rnd(i, seed + 2))));
            }
            p[24] = p[0];
            return p;
        }

        // the blow itself: white, hard edged, held for a moment, then torn open from the middle
        internal void Slam(Vector2 at, float r, float u, float life, float rot, float seed, float reach = 1.6f, Vector3? edge = null)
        {
            if (u < 0f || u >= life) { return; }
            float p = u / life, g = 0.72f + 0.28f * Out(u / 0.03f) + 0.34f * Out(Win(p, 0.35f, 1f)), s = seed + (u > 0.04f ? 7f : 0f), hole = Win(p, 0.34f, 1f), half = 0f;
            Vector2[] a = Spiky(r * g, s, rot, reach, 0.42f), b = Spiky(r * g * (0.25f + Out(hole)), s + 3f, rot + 0.2f, reach * 0.95f, 0.62f);
            foreach (Vector2 v in a) { half = Mathf.Max(half, v.Length()); }
            half = half * 1.13f + 24f;
            ShaderMaterial m = Square("slam", VegetaKiPenShaders.Slam, at, half * 2f, half * 2f, 0f, 1f - Win(p, 0.72f, 1f), null);
            if (m == null) { return; }
            m.SetShaderParameter("half_size", new Vector2(half, half)); m.SetShaderParameter("sa", a); m.SetShaderParameter("sb", b); m.SetShaderParameter("hole", hole > 0f ? 1f : 0f); m.SetShaderParameter("edge", edge ?? new Vector3(0.95f, 0.64f, 0.242f));
            m.SetShaderParameter("dark", 0.45f * (1f - Win(p, 0.2f, 0.6f)));
        }

        // the force running out of it: hard white wedges, most of them the way the fist goes
        internal void Lines(Vector2 at, float u, float life, float r, float rot, int n, int seed, float w = 5f)
        {
            if (u < 0f || u >= life) { return; }
            float p = u / life;
            Start();
            for (int i = 0; i < n; i++)
            {
                float q = (i + 0.5f * Rnd(i, seed)) / n * 2f - 1f, an = rot + (q < 0f ? -1f : 1f) * Mathf.Pow(Mathf.Abs(q), 1.5f) * Mathf.Pi * 0.95f, f = 0.55f + 0.75f * Mathf.Max(0f, Mathf.Cos(an - rot));
                float r0 = r * (0.75f + 1.5f * Out(p)) * f, r1 = r0 + r * (1f + 0.7f * Rnd(i, seed + 1)) * f * Mathf.Pow(1f - p, 0.8f), k = w * (0.6f + 0.8f * Rnd(i, seed + 2)) * Mathf.Pow(1f - p, 0.6f);
                Vector2 d = Dir(an), side = new Vector2(-d.Y, d.X) * (k * G), mid = at + d * ((r0 * 0.75f + r1 * 0.25f) * G);
                Shape(new Vector2[] { at + d * (r0 * G), mid + side, at + d * (r1 * G), mid - side }, White, 1f, true);
            }
            Finish(0.95f * (1f - Win(p, 0.6f, 1f)));
        }

        // the air it pushes out through the far side
        internal void Air(Vector2 at, float u, float life, float r, float rot, float go)
        {
            if (u < 0f || u >= life) { return; }
            float p = u / life, e = Out(p), w = r * (0.35f + 0.75f * e) * 2.5f * G;
            Vector2 d = Dir(rot);
            ShaderMaterial m = Quad("air", VegetaKiPenShaders.Air, at + d * (go * e * G), d * (w * 0.30f), new Vector2(-d.Y, d.X) * w, 0f, 1f, null);
            if (m == null) { return; }
            m.SetShaderParameter("gone", p); m.SetShaderParameter("u", u); m.SetShaderParameter("r", r);
        }

        // dust thrown up off the ground, both ways
        internal void Smoke(Vector2 at, float u, float life, float wide, float high, float seed)
        {
            if (u < 0f || u >= life) { return; }
            float w = wide * 2.9f, h = high * 1.6f, top = -high * 1.25f;
            ShaderMaterial m = Square("smoke", VegetaKiPenShaders.Smoke, at + new Vector2(0f, (top + h * 0.5f) * G), w, h, 0f, 1f, null);
            if (m == null) { return; }
            m.SetShaderParameter("box", new Vector4(-w * 0.5f, top, w, h)); m.SetShaderParameter("gone", u / life); m.SetShaderParameter("u", u); m.SetShaderParameter("wide", wide); m.SetShaderParameter("high", high); m.SetShaderParameter("seed", seed);
        }

        internal void Shell(Vector2 at, float rx, float ry, float t, float fade, Vector3[] c, float beat)
        {
            ShaderMaterial m = Square("shell", VegetaKiPenShaders.Shell, at, rx * 2.6f, ry * 2.6f, t, fade, c);
            if (m != null) { m.SetShaderParameter("beat", beat); }
        }

        internal void Card(Vector2 at, float turn, float k, float fade, float t, float seed, Vector3[] c, float thin)
        {
            ShaderMaterial m = Square("card", VegetaKiPenShaders.Card, at, 124f * k, 124f * k, t, fade, c);
            if (m == null) { return; }
            m.SetShaderParameter("turn", turn); m.SetShaderParameter("thin", thin); m.SetShaderParameter("seed", seed); m.SetShaderParameter("size", k * G);
        }

        // someone's aura as strong as wanted, round the picture he shows, turning with it: lv 0..1, flare 0..1.2
        internal void Worn(Sprite2D him, float t, float lv, float flare, bool front, Vector3[] c)
        {
            VegetaKiAura.Fit f; float unit;
            if (lv <= 0.02f || !VegetaKiAura.Of(him, out f, out unit)) { return; }
            ShaderMaterial m = Quad(front ? "wornf" : "wornb", front ? VegetaKiAuraShader.Front : VegetaKiAuraShader.Back, him.GlobalPosition, new Vector2(4f, 0f), new Vector2(0f, 4f), t, 1f, null);
            if (m == null) { return; }
            m.SetShaderParameter("join", 1f);
            Rect2 r = VegetaKiAura.Send(m, f, 9.5f * lv, flare, 1f, t + 3f, Mathf.Min(1f, lv * 3f), c, him, unit, front);
            _last.GlobalTransform = VegetaKiAura.Place(him.GlobalTransform, unit, f, r);
        }

        // a soft dot of added light, strongest in its middle
        internal void Dot(Vector2 at, float r, float fade, Vector3 c) { Square("dot", VegetaKiPenShaders.Dot, at, r * 2f, r * 2f, 0f, fade, new Vector3[] { c, c }); }

        // flat pieces in one colour each (glass, casing): Cut(), Piece(...) for each, CutDone()
        internal void Cut() { Start(); }
        internal void Piece(Vector2[] q, Vector3 colour, float al) { if (al > 0.01f) { Shape(q, colour, al, true); } }
        internal void CutDone() { Finish(1f); }

        internal void Flash(Vector2 at, float fade, Vector3? tint = null)
        {
            Quad("white", VegetaKiPenShaders.White, at, new Vector2(8000f, 0f), new Vector2(0f, 5000f), 0f, Mathf.Clamp(fade, 0f, 1f), new Vector3[] { tint ?? Vector3.One, Vector3.One });
        }

        // a stroke of living ki along <p>; <tail>: how much of its start has burnt out
        internal void Blade(Vector3[] p, float t, float head, float tail, float fade, float seed, float torn, Vector3[] c, Vector3 deep, float light = 1f)
        {
            if (fade <= 0.01f || head <= 0f || p.Length < 2) { return; }
            Slot s = Next();
            if (s == null) { return; }
            if (s.Flow == null) { s.Flow = new VegetaKiStrokes(s.Node, 0); }
            Turn(s, s.Flow.Picture);
            const int per = 8;
            Vector2 at = new Vector2(p[0].X, p[0].Y);
            Vector3[] q = new Vector3[(p.Length - 1) * per + 1];
            float all = 0f;
            for (int i = 0; i < q.Length; i++)
            {
                int k = Math.Min(i / per, p.Length - 2);
                float u = (i - k * per) / (float)per;
                Vector3 b = p[k], d = p[k + 1], a = k > 0 ? p[k - 1] : 2f * b - d, e = k + 2 < p.Length ? p[k + 2] : 2f * d - b;
                Vector3 v = 0.5f * (2f * b + (d - a) * u + (2f * a - 5f * b + 4f * d - e) * (u * u) + (3f * b - a - 3f * d + e) * (u * u * u));
                q[i] = new Vector3(v.X - at.X, v.Y - at.Y, Mathf.Max(v.Z, 0f) * G);
                if (i > 0) { all += new Vector2(q[i].X - q[i - 1].X, q[i].Y - q[i - 1].Y).Length(); }
            }
            if (tail > 0f)
            {
                float l = 0f; Vector3 was = q[0];
                for (int i = 0; i < q.Length; i++)
                {
                    l += new Vector2(q[i].X - was.X, q[i].Y - was.Y).Length(); was = q[i];
                    q[i].Z *= Mathf.Pow(Mathf.Clamp((l - tail * all) / 50f, 0f, 1f), 0.7f);
                }
            }
            s.Flow.Paint(c[0], c[1], deep);
            s.Flow.Begin(); s.Flow.Add(q, 1, torn, head, light, seed); s.Flow.Show(at, 1f, t, fade);
        }

        // ------------------------------------------------------------ his picture and the ki round it
        private static readonly string MaskFile = "res://Vegeta/Images/Vfx/vegeta_aura_neutral_mask.png";
        private static Texture2D s_mask;

        private static Texture2D Mask()
        {
            if (s_mask == null || !GodotObject.IsInstanceValid(s_mask)) { s_mask = ResourceLoader.Exists(MaskFile, "") ? ResourceLoader.Load<Texture2D>(MaskFile, (string)null, (ResourceLoader.CacheMode)1) : null; }
            return s_mask;
        }

        private void Mist(Vector2 at, float t, float lv, float flare, bool front, float ws, float hs, Vector3[] c, float fade)
        {
            Texture2D mask = Mask();
            if (mask == null || lv <= 0.02f) { return; }
            float w = 338f * 1.0947f * ws, h = 582f * 0.8591f * hs;
            ShaderMaterial m = Square(front ? "mistf" : "mistb", front ? VegetaKiPenShaders.AuraFront : VegetaKiPenShaders.AuraBack, at, w + 140f, h + 140f, t, fade, null);
            if (m == null) { return; }
            m.SetShaderParameter("body", mask); m.SetShaderParameter("lv", lv); m.SetShaderParameter("fl", flare); m.SetShaderParameter("size", new Vector2(w, h));
            m.SetShaderParameter("c0", c[0]); m.SetShaderParameter("c1", c[1]); m.SetShaderParameter("c2", c[2]); m.SetShaderParameter("c3", c[3]); m.SetShaderParameter("c4", c[4]);
        }

        // Vegeta's flare: <foot> the bottom middle of his picture
        internal void Aura(Vector2 foot, float t, float lv, float flare, bool front, float ws, float hs, Vector3[] c, float fade = 1f)
        {
            float g = (0.90f + 0.10f * lv) * (1f + 0.085f * flare), h = 582f * 0.8591f * hs * g;
            Mist(foot + new Vector2(0f, (-537f * 0.352f - 0.35f * (g - 1f) * h) * G), t, lv, flare, front, ws * g, hs * g, c, fade);
        }

        internal Sprite2D Him;
        private readonly VegetaKiAura.Follower _fit = new VegetaKiAura.Follower();

        // the bosses' aura, the same one as Vegeta's (VegetaKiAura): lv 0..1 = 0..10 Ki, flare 0..1.2 as he powers up. Without a picture it knows it goes round
        // someone <tall> high who stands on <foot>
        internal void Flame(Vector2 foot, float t, float lv, float flare, bool front, float ws, float hs, Vector3[] c, float tall = 368f, float fade = 1f)
        {
            if (lv <= 0.02f) { return; }
            VegetaKiAura.Fit f; float unit;
            bool known = VegetaKiAura.Of(Him, out f, out unit);
            Transform2D his = known ? Him.GlobalTransform : new Transform2D(0f, new Vector2(G * unit, G * unit), 0f, foot);
            if (known) { f = _fit.Step(f, true); }
            else { f.Foot = 13f; f.Wide = ws * 0.98f * tall / 368f; f.High = hs * tall / 310f; }
            ShaderMaterial m = Quad(front ? "auraf" : "aurab", front ? VegetaKiAuraShader.Front : VegetaKiAuraShader.Back, foot, new Vector2(4f, 0f), new Vector2(0f, 4f), t, fade, null);
            if (m == null) { return; }
            Rect2 r = VegetaKiAura.Send(m, f, VegetaKiAura.Most * lv * (front ? 1.35f : 1f), front ? 0f : Mathf.Min(flare, 1.2f), 1.18f, t, fade, c, known ? Him : null, unit, front);
            _last.GlobalTransform = VegetaKiAura.Place(his, unit, f, r);
        }

        // a god ki aura round his picture (VegetaGodKiAura); false: a picture without an outline
        internal bool GodFlame(int kind, Vector2 foot, float t, float lv, float flare, float fade = 1f)
        {
            VegetaKiAura.Fit f; float unit;
            if (kind < 0 || lv <= 0.02f || !VegetaKiAura.Of(Him, out f, out unit)) { return false; }
            f = _fit.Step(f, true);
            ShaderMaterial m = Quad("god" + kind, VegetaGodKiAura.Text(kind), foot, new Vector2(4f, 0f), new Vector2(0f, 4f), t, fade, null);
            if (m == null) { return true; }
            Rect2 r = VegetaGodKiAura.Dress(m, f, unit, VegetaKiAura.Most * lv, Mathf.Min(flare, 1.2f), t, fade, Him, kind);
            _last.GlobalTransform = VegetaKiAura.Place(Him.GlobalTransform, unit, f, r);
            return true;
        }

        private ShaderMaterial Picture(string kind, string code, Sprite2D s, Vector2 mid, Vector2 scale, Vector2 pad, Vector2 shift, float t, float fade, Vector3[] c, out Vector2 size)
        {
            size = Vector2.Zero;
            Texture2D tex = s == null || !GodotObject.IsInstanceValid(s) ? null : s.Texture;
            if (tex == null) { return null; }
            Vector2 big = s.GlobalScale * scale * tex.GetSize();
            size = new Vector2(Mathf.Abs(big.X), Mathf.Abs(big.Y)) / G;
            float side = (big.X < 0f) != s.FlipH ? -1f : 1f;
            ShaderMaterial m = Quad(kind, code, mid + shift * G, new Vector2(side * (size.X + pad.X) * G, 0f), new Vector2(0f, (size.Y + pad.Y) * G), t, fade, c);
            if (m != null) { m.SetShaderParameter("body", tex); }
            return m;
        }

        // the middle of his picture on the screen
        internal static Vector2 MidOf(Sprite2D s) { return s.ToGlobal(s.GetRect().GetCenter()); }

        // light round his outline
        internal void Halo(Sprite2D s, Vector2 mid, Vector2 scale, float reach, float fade, Vector3[] c)
        {
            Vector2 size;
            const float pad = 60f;
            ShaderMaterial m = Picture("halo", VegetaKiPenShaders.Halo, s, mid, scale, new Vector2(pad * 2f, pad * 2f), Vector2.Zero, 0f, fade, c, out size);
            if (m == null) { return; }
            m.SetShaderParameter("size", size); m.SetShaderParameter("pad", pad); m.SetShaderParameter("reach", reach);
        }

        // ki that licks up off his outline
        internal void Wisps(Sprite2D s, float t, float fade, Vector3[] c, float seed, float high)
        {
            Vector2 size;
            ShaderMaterial m = Picture("wisps", VegetaKiPenShaders.Wisps, s, MidOf(s), Vector2.One, new Vector2(34f, high), new Vector2(0f, -high * 0.5f), t, fade, c, out size);
            if (m == null) { return; }
            m.SetShaderParameter("size", size); m.SetShaderParameter("high", high); m.SetShaderParameter("seed", seed);
        }

        // his picture itself, lit. hot 0..1; spirit 1: a body of pale ki; shade 1: a violet shadow of him; mul: a tint
        internal void Body(Sprite2D s, Vector2 mid, Vector2 scale, float fade, Vector3[] c, float hot, float spirit = 0f, float shade = 0f, Vector3? mul = null, bool plain = false)
        {
            Vector2 size;
            ShaderMaterial m = Picture("body", VegetaKiPenShaders.Body, s, mid, scale, Vector2.Zero, Vector2.Zero, 0f, fade, c, out size);
            if (m == null) { return; }
            m.SetShaderParameter("hot", Mathf.Clamp(hot, 0f, 1f)); m.SetShaderParameter("spirit", spirit); m.SetShaderParameter("shade", shade); m.SetShaderParameter("plain", plain ? 1f : 0f); m.SetShaderParameter("mul", mul.HasValue ? mul.Value : Vector3.One);
        }

        // the light of his ki on him: laid over his real sprite, <b> 0..1
        internal void Lit(Sprite2D s, float b, Vector3[] c)
        {
            b = Mathf.Clamp(b, 0f, 1f);
            if (b <= 0.01f) { return; }
            Vector3 g = c[0] * (1f - b) + c[1] * b;
            g += (Vector3.One - g) * (Mathf.Max(0f, b - 0.35f) / 0.65f);
            Body(s, MidOf(s), Vector2.One, b, new Vector3[] { g, g }, 0f, 0f, 0f, null, true);
        }
    }
}
