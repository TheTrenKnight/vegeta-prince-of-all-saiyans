using System;
using System.Collections.Generic;
using Godot;

namespace VegetaMod.VegetaCode.Presentation
{
    internal sealed class VegetaKiBrush
    {
        private const string Code = "shader_type canvas_item; render_mode unshaded, blend_premul_alpha;\nvoid fragment() { }\n";
        private static Shader s_shader;

        private readonly MeshInstance2D _node = new MeshInstance2D();
        private readonly ArrayMesh _mesh = new ArrayMesh();
        private readonly List<Vector3[]> _strokes = new List<Vector3[]>();
        private readonly List<float> _seeds = new List<float>(), _shown = new List<float>();
        private readonly List<Vector2> _points = new List<Vector2>();
        private readonly List<Color> _colours = new List<Color>();
        private readonly List<int>[] _layers = { new List<int>(), new List<int>(), new List<int>(), new List<int>() };
        private readonly List<int> _corners = new List<int>();
        private readonly Color _light = new Color(1f, 0.72f, 0.16f, 0.62f), _body = new Color(1f, 0.80f, 0.13f), _pale = new Color(1f, 0.98f, 0.68f), _heart = new Color(1f, 1f, 0.96f), _splint = new Color(1f, 0.86f, 0.32f);
        private bool _empty = true;
        private float _t;
        private int _back;   // how many points before this row the row before it began

        internal VegetaKiBrush(Node parent, bool blue = false)
        {
            if (blue) { _light = new Color(0.06f, 0.46f, 1f, 0.62f); _body = new Color(0.16f, 0.62f, 1f); _pale = new Color(0.66f, 0.95f, 1f); _heart = new Color(1f, 1f, 1f); _splint = new Color(0.32f, 0.73f, 1f); }
            if (s_shader == null || !GodotObject.IsInstanceValid(s_shader)) { s_shader = new Shader(); s_shader.Code = Code; }
            ShaderMaterial m = new ShaderMaterial(); m.Shader = s_shader;
            _node.Name = "VegetaKiBrush"; _node.Mesh = _mesh; _node.Material = m;
            parent.AddChild(_node);
        }

        internal static float Rnd(double a, double b) { double r = Math.Sin(a * 12.9898 + b * 78.233) * 43758.5453; return (float)(r - Math.Floor(r)); }

        private static float Noise(double x, double y)
        {
            double ix = Math.Floor(x), iy = Math.Floor(y);
            float fx = (float)(x - ix), fy = (float)(y - iy);
            fx = fx * fx * (3f - 2f * fx); fy = fy * fy * (3f - 2f * fy);
            float a = Rnd(ix, iy), b = Rnd(ix + 1, iy), c = Rnd(ix, iy + 1), d = Rnd(ix + 1, iy + 1);
            return (a + (b - a) * fx) * (1f - fy) + (c + (d - c) * fx) * fy;
        }

        internal void Begin() { _strokes.Clear(); _seeds.Clear(); _shown.Clear(); }

        // <show>: 1 burning .. 0 gone; the ki dies down to thin bright threads, it does not go dull
        internal void Add(Vector3[] p, float seed, float show)
        {
            if (show <= 0f || p.Length < 3) { return; }
            if (show < 1f) { for (int i = 0; i < p.Length; i++) { p[i].Z *= 0.12f + 0.88f * show; } }
            _strokes.Add(p); _seeds.Add(seed); _shown.Add(Mathf.Min(1f, show * 3.2f));
        }

        internal void Show(Vector2 at, float side, float unit, float t)
        {
            if (!GodotObject.IsInstanceValid(_node)) { return; }
            if (_strokes.Count == 0) { if (!_empty) { _mesh.ClearSurfaces(); _empty = true; } return; }
            _t = t;
            _points.Clear(); _colours.Clear(); _corners.Clear();
            for (int i = 0; i < 4; i++) { _layers[i].Clear(); }
            for (int i = 0; i < _strokes.Count; i++) { Stroke(_strokes[i], _seeds[i], _shown[i]); }
            for (int i = 0; i < 4; i++) { _corners.AddRange(_layers[i]); }
            _mesh.ClearSurfaces(); _empty = true;
            if (_corners.Count == 0) { return; }
            Godot.Collections.Array arrays = new Godot.Collections.Array();
            arrays.Resize((int)Mesh.ArrayType.Max);
            arrays[(int)Mesh.ArrayType.Vertex] = _points.ToArray();
            arrays[(int)Mesh.ArrayType.Color] = _colours.ToArray();
            arrays[(int)Mesh.ArrayType.Index] = _corners.ToArray();
            _mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
            _empty = false;
            _node.Transform = new Transform2D(new Vector2(side * unit, 0f), new Vector2(0f, unit), at);
        }

        // how much light lies at <x> across a band from -<a> to <b>, blurred by <s>
        private static float Band(float x, float a, float b, float s) { return Soft((b - x) / s) - Soft((-a - x) / s); }
        private static float[] s_soft;   // a blurred edge, from 5 blur widths outside to 5 inside (looked up: thousands per frame)
        private static float Soft(float z)
        {
            if (s_soft == null) { float[] a = new float[642]; for (int i = 0; i < 642; i++) { a[i] = 1f / (1f + Mathf.Exp(-1.702f * (i / 64f - 5f))); } s_soft = a; }
            if (z >= 5f) { return 1f; }
            if (z <= -5f) { return 0f; }
            float q = (z + 5f) * 64f; int k = (int)q;
            return s_soft[k] + (s_soft[k + 1] - s_soft[k]) * (q - k);
        }

        // how far out the five steps of the light lie
        private static float Step(int k) { return k == 0 ? 0f : (k == 1 ? 4f : (k == 2 ? 10f : (k == 3 ? 19f : 31f))); }

        // one row of the light: across the stroke at <at>, <past> beyond its end (0 = on the stroke)
        private void Lit(float x, float y, float nx, float ny, float left, float right, float past, float show)
        {
            float near = past > 0f ? 2f * Soft(-past / 4f) : 1f, far = past > 30f ? 0f : (past > 0f ? 2f * Soft(-past / 11f) : 1f), wide = left + right;
            for (int j = 0; j < 10; j++)
            {
                int k = j < 5 ? 4 - j : j - 5;
                float o = Step(k), g = k == 4 ? 0f : show * Mathf.Min(0.8f, 0.75f * near * (Soft(-o / 4f) - Soft(-(o + wide) / 4f)) + 0.55f * far * (Soft(-o / 11f) - Soft(-(o + wide) / 11f)));
                float off = j < 5 ? -left - o : right + o;
                Dot(x + nx * off, y + ny * off, _light, _light.A, g);
            }
        }

        // the light goes on round the end of a stroke
        private void Cap(Vector3 at, float nx, float ny, float left, float right, float dir, float show)
        {
            List<int> l = _layers[0]; int first = _points.Count;
            for (int k = 0; k < 5; k++) { float o = Step(k) * dir; Lit(at.X + ny * o, at.Y - nx * o, nx, ny, left, right, Step(k), show); }
            for (int k = 0; k < 4; k++) { for (int j = 0; j < 9; j++) { int a = first + k * 10 + j; l.Add(a); l.Add(a + 1); l.Add(a + 10); l.Add(a + 1); l.Add(a + 11); l.Add(a + 10); } }
        }

        private void Dot(float x, float y, Color c, float a, float k) { _points.Add(new Vector2(x, y)); _colours.Add(new Color(c.R * k, c.G * k, c.B * k, a * k)); }

        private void Row(int layer, int first, int count, bool open)
        {
            if (!open) { return; }
            List<int> l = _layers[layer]; int was = first - _back;
            for (int j = 0; j < count - 1; j++) { l.Add(was + j); l.Add(was + j + 1); l.Add(first + j); l.Add(was + j + 1); l.Add(first + j + 1); l.Add(first + j); }
        }

        private const int RowSize = 24;   // points across one place of a stroke: 10 of light, 4 gold, 5 pale, 5 white

        private void Stroke(Vector3[] p, float seed, float show)
        {
            float rough = 0f;
            for (int i = 1; i < p.Length; i++) { rough += new Vector2(p[i].X - p[i - 1].X, p[i].Y - p[i - 1].Y).Length(); }
            int parts = p.Length - 1, per = Math.Max(2, Math.Min(72, (int)(rough / (_strokes.Count > 40 ? 6f : 4f)) + 5) / parts), n = parts * per + 1;
            Vector3[] c = new Vector3[n];
            float wide = 0.1f;
            for (int i = 0; i < n; i++)
            {
                int k = Math.Min(i / per, parts - 1);
                float u = (i - k * per) / (float)per;
                Vector3 b = p[k], d = p[k + 1], a = k > 0 ? p[k - 1] : 2f * b - d, e = k + 2 < p.Length ? p[k + 2] : 2f * d - b;
                c[i] = 0.5f * (2f * b + (d - a) * u + (2f * a - 5f * b + 4f * d - e) * (u * u) + (3f * b - a - 3f * d + e) * (u * u * u));
                if (c[i].Z < 0f) { c[i].Z = 0f; }
                wide = Mathf.Max(wide, c[i].Z);
            }
            float q = 0f; double line = seed * 7.1; int atStart = 0;
            for (int i = 0; i < n; i++)
            {
                Vector3 was = c[Math.Max(i - 1, 0)], next = c[Math.Min(i + 1, n - 1)], at = c[i];
                float dx = next.X - was.X, dy = next.Y - was.Y, l = Mathf.Sqrt(dx * dx + dy * dy) + 0.000001f, nx = -dy / l, ny = dx / l;
                if (i > 0) { q += new Vector2(at.X - was.X, at.Y - was.Y).Length(); }
                float right = at.Z * Torn(q, 5, 10, line), left = at.Z * Torn(q, 1, 8, line), heart = 0.5f * Mathf.Clamp((at.Z / wide - 0.12f) * 1.6f, 0f, 1f), hr = right * heart, hl = left * heart;
                int first = _points.Count;
                Lit(at.X, at.Y, nx, ny, left, right, 0f, show);   // the light around it
                float full = show * Mathf.Min(1f, left + right);
                for (int j = 0; j < 4; j++) { float x = j == 0 ? -left - 0.8f : (j == 1 ? -left + 0.4f : (j == 2 ? right - 0.4f : right + 0.8f)); Dot(at.X + nx * x, at.Y + ny * x, _body, 1f, j == 0 || j == 3 ? 0f : full); }
                for (int j = 0; j < 5; j++) { float x = j < 2 ? -left * (1f - 0.5f * j) : right * 0.5f * (j - 2); Dot(at.X + nx * x, at.Y + ny * x, _pale, 1f, full * Mathf.Clamp(Band(x, left, right, 1.6f) * 1.5f - 0.55f, 0f, 1f)); }
                for (int j = 0; j < 5; j++) { float x = j == 0 ? -hl - 1.2f : (j == 1 ? -hl * 0.6f : (j == 2 ? 0f : (j == 3 ? hr * 0.6f : hr + 1.2f))); x = Mathf.Clamp(x, -left, right); Dot(at.X + nx * x, at.Y + ny * x, _heart, 1f, j == 0 || j == 4 ? 0f : full * Mathf.Clamp(Band(x, hl, hr, 0.8f) * 1.15f, 0f, 1f)); }
                _back = RowSize + (i == 1 ? atStart : 0);
                Row(0, first, 10, i > 0); Row(1, first + 10, 4, i > 0); Row(2, first + 14, 5, i > 0); Row(3, first + 19, 5, i > 0);
                if (i == 0) { Cap(at, nx, ny, left, right, -1f, show); atStart = _points.Count - first - RowSize; } else if (i == n - 1) { Cap(at, nx, ny, left, right, 1f, show); }
            }
            for (int k = 0; k < 3; k++)   // splinters that come loose along it
            {
                int i = (int)(n * (0.18f + 0.6f * Rnd(k, seed + 3))), j = Math.Min(n - 1, i + (int)(n * (0.12f + 0.14f * Rnd(k, seed + 5)))), m = (i + j) / 2;
                if (j - i < 2) { continue; }
                float o = c[i].Z * (1.5f + 1.3f * Rnd(k, seed + 6)) * (Rnd(k, seed + 8) > 0.5f ? 1f : -1f), w = Mathf.Max(c[i].Z * 0.30f, 0.5f);
                float dx = c[j].X - c[i].X, dy = c[j].Y - c[i].Y, l = Mathf.Sqrt(dx * dx + dy * dy) + 0.000001f, nx = -dy / l, ny = dx / l; int first = _points.Count;
                float k1 = show * Mathf.Min(1f, w * 1.4f), sx = c[m].X, sy = c[m].Y;
                Dot(c[i].X + nx * o * 0.5f, c[i].Y + ny * o * 0.5f, _splint, 1f, k1); Dot(sx + nx * (o + w), sy + ny * (o + w), _splint, 1f, k1);
                Dot(c[j].X + nx * o * 1.35f, c[j].Y + ny * o * 1.35f, _splint, 1f, k1); Dot(sx + nx * (o - w), sy + ny * (o - w), _splint, 1f, k1);
                Dot(sx + nx * (o + w + 1f), sy + ny * (o + w + 1f), _splint, 1f, 0f); Dot(sx + nx * (o - w - 1f), sy + ny * (o - w - 1f), _splint, 1f, 0f);   // soft edges
                List<int> g = _layers[1]; g.Add(first); g.Add(first + 1); g.Add(first + 2); g.Add(first); g.Add(first + 2); g.Add(first + 3);
                g.Add(first); g.Add(first + 1); g.Add(first + 4); g.Add(first + 1); g.Add(first + 2); g.Add(first + 4); g.Add(first); g.Add(first + 3); g.Add(first + 5); g.Add(first + 3); g.Add(first + 2); g.Add(first + 5);
            }
        }

        // the torn edge that races along the stroke
        private float Torn(float q, int a, int b, double line)
        {
            return 0.52f + 0.95f * Mathf.Pow(Mathf.Clamp((Noise(q * 0.045 + a - _t * 26.0, line + a) - 0.28f) / 0.5f, 0f, 1f), 1.4f) + 0.30f * Noise(q * 0.16 + b - _t * 40.0, line + b);
        }
    }
}
