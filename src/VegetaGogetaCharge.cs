using System;
using Godot;

namespace VegetaMod.VegetaCode.Presentation
{
    internal sealed class VegetaGogetaCharge
    {
        private static readonly float[] Shape = { 0.000f, 0.001f, 18.362f, 0.499f, 36.502f, 3.415f, 54.960f, 6.923f, 72.970f, 10.708f, 90.819f, 15.178f, 108.213f, 21.099f, 124.075f, 30.754f, 134.950f, 45.350f, 142.931f, 61.871f, 146.573f, 79.774f, 148.527f, 98.449f, 148.574f, 116.772f, 145.449f, 134.861f, 141.202f, 151.876f, 136.958f, 168.878f, 132.491f, 186.774f, 127.911f, 205.125f, 123.364f, 223.342f, 116.807f, 240.738f, 108.469f, 255.896f, 99.743f, 271.758f, 90.370f, 288.797f, 80.153f, 304.350f, 67.630f, 317.500f, 54.784f, 330.989f, 41.880f, 344.085f, 27.290f, 355.892f, 13.804f, 366.645f, 0.000f, 377.652f };
        private static readonly VegetaKiAura.Fit Round = new VegetaKiAura.Fit { X = 1139.8f * 0.176f - 4f, Foot = 2279.6f * 0.176f + 13f, Wide = 1.053f, High = 1.17f, Out = 31.94f };   // round picture 1, from its corner

        private static Texture2D s_soft;
        private readonly ShaderMaterial _backPaint, _frontPaint;
        private readonly Node2D _back, _front;
        private readonly Sprite2D _aura, _rim, _pool, _dim;
        private readonly VegetaKiBrush _under, _over;

        // <back>: a node under his picture, <front>: one above it
        internal VegetaGogetaCharge(Node2D back, Node2D front)
        {
            _back = back; _front = front;
            _dim = Soft(back, false); _pool = Soft(back, true);
            _backPaint = VegetaKiAura.PaintBack(); _frontPaint = VegetaKiAura.PaintFront();
            _aura = VegetaChargeOrb.Make("GogetaChargeAura", _backPaint); _aura.ZIndex = 0; back.AddChild(_aura);
            _rim = VegetaChargeOrb.Make("GogetaChargeAuraRim", _frontPaint); _rim.ZIndex = 0; front.AddChild(_rim);
            _under = new VegetaKiBrush(back, true); _over = new VegetaKiBrush(front, true);
        }

        // a soft round light: the pool on the ground under him, and the stage going a little darker around him
        private static Sprite2D Soft(Node parent, bool light)
        {
            if (s_soft == null || !GodotObject.IsInstanceValid(s_soft))
            {
                float[] at = new float[17]; Color[] c = new Color[17];
                for (int i = 0; i < 17; i++) { float x = i / 16f; at[i] = x; c[i] = new Color(1f, 1f, 1f, i == 16 ? 0f : Mathf.Exp(-4f * x * x)); }
                Gradient g = new Gradient(); g.Offsets = at; g.Colors = c;
                GradientTexture2D t = new GradientTexture2D();
                t.Gradient = g; t.Fill = GradientTexture2D.FillEnum.Radial; t.FillFrom = new Vector2(0.5f, 0.5f); t.FillTo = new Vector2(1f, 0.5f); t.Width = 128; t.Height = 128;
                s_soft = t;
            }
            Sprite2D s = new Sprite2D(); s.Texture = s_soft; s.Centered = true; s.Visible = false;
            if (light) { CanvasItemMaterial m = new CanvasItemMaterial(); m.BlendMode = CanvasItemMaterial.BlendModeEnum.Add; s.Material = m; }
            parent.AddChild(s);
            return s;
        }

        private static float Win(float t, float a, float b) { return VegetaKiMoves.Win(t, a, b); }
        private static float Ease(float t, float a, float b) { float x = Win(t, a, b); return x * x * (3f - 2f * x); }

        // <t>: animation time (the charge ends at 1.58), <rt>: real seconds; <ball>: the ball's middle and <r> its radius, in units from his feet; <him>: his picture
        internal void Set(Vector2 feet, float side, float unit, float t, float rt, Vector2 ball, float r, Sprite2D him)
        {
            float grow = Ease(t, 0.05f, 0.40f), up = Ease(t, 0.20f, 1.45f), stay = 1f - Win(t, 1.46f, 1.58f), show = grow * stay, u = rt / 1.7f, s = Mathf.Max(0f, Mathf.Sin(u * 9.5f));
            _back.GlobalTransform = Transform2D.Identity; _front.GlobalTransform = Transform2D.Identity;   // everything below is placed on the screen
            _under.Begin(); _over.Begin();
            bool on = show > 0.004f;
            _dim.Visible = _pool.Visible = on;
            bool worn = on && him != null && GodotObject.IsInstanceValid(him) && him.Texture != null;
            _aura.Visible = _rim.Visible = worn;
            if (on)
            {
                _dim.GlobalPosition = feet - new Vector2(0f, 150f * unit); _dim.GlobalScale = new Vector2(16f, 11f) * unit; _dim.Modulate = new Color(0f, 0f, 0f, 0.16f * up * show);
                float wide = (210f + 60f * up) * 1.754f / 64f, high = (26f + 7f * up) * 1.754f / 64f;
                _pool.GlobalPosition = feet + new Vector2(0f, 4f * unit); _pool.GlobalScale = new Vector2(wide, high) * unit; _pool.Modulate = new Color(0.10f, 0.60f, 1f, 0.70f * show * (0.85f + 0.15f * Mathf.Sin(u * 24f)));
                if (worn)
                {
                    // up to 10 Ki as he starts, then on past it, higher with every surge
                    float k = (10f * grow + 4f * up * grow + 0.6f * s * s * s * up) * stay, beyond = Mathf.Clamp((k - 10f) / 4f, 0f, 1f);
                    Rect2 a = VegetaKiAura.Send(_backPaint, Round, k, 0f, 1f, rt * 1.3f, 1f, VegetaKiAura.Blue, him, 0.176f, false, beyond, Shape);
                    Rect2 b = VegetaKiAura.Send(_frontPaint, Round, k, 0f, 1f, rt * 1.3f, 1f, VegetaKiAura.Blue, him, 0.176f, true, beyond, Shape);
                    _aura.GlobalTransform = VegetaKiAura.Place(him.GlobalTransform, 0.176f, Round, a); _rim.GlobalTransform = VegetaKiAura.Place(him.GlobalTransform, 0.176f, Round, b);
                }
                float reach = 150f + 26f * up, open = 0.75f + 0.25f * grow;
                VegetaFusionKi.Ribbons(_under, false, 0f, 16f, 318f, reach, u * 0.8f, (0.60f + 0.35f * up) * grow, 5, 0f, open, 0.70f, show);
                Streams(_under, ball, u, r * 0.8f, 165f + 70f * up, 14, 0.5f + 0.4f * up, show);
                VegetaFusionKi.Ribbons(_over, true, 0f, 16f, 318f, reach, u * 0.8f, (0.36f + 0.20f * up) * grow, 5, 0f, open, 0.50f, show);
                VegetaFusionKi.Bits(_over, 0f, -140f, 210f, 200f, u, 18, 2f, show);
            }
            _under.Show(feet, side, unit, u); _over.Show(feet, side, unit, u);
        }

        // ki drawn in from all round, every strand curving into the ball
        private static void Streams(VegetaKiBrush on, Vector2 c, float t, float near, float far, int count, float wide, float show)
        {
            for (int i = 0; i < count; i++)
            {
                float turn = t * (1.05f + 0.5f * VegetaKiBrush.Rnd(i, 3)) + VegetaKiBrush.Rnd(i, 1), round = Mathf.Floor(turn), p = turn - round;
                float an = 6.2832f * (float)(i * 0.618 % 1.0) + 0.84f * round, from = far * (0.62f + 0.38f * VegetaKiBrush.Rnd(i, 2)), bend = (i % 2 == 1 ? 0.81f : -0.81f) * (0.7f + 0.5f * VegetaKiBrush.Rnd(i, 6));
                float w = (3.2f + 5.2f * VegetaKiBrush.Rnd(i, 4)) * wide * Mathf.Pow(Mathf.Max(Mathf.Sin(Mathf.Pi * p), 0f), 0.6f);
                Vector3[] line = new Vector3[6];
                for (int j = 0; j < 6; j++)
                {
                    float left = 1f - Mathf.Clamp(p * 1.35f - 0.35f * (1f - j / 5f), 0f, 1f), away = near + (from - near) * Mathf.Pow(left, 1.35f), g = an + bend * Mathf.Pow(left, 0.8f);
                    line[j] = new Vector3(c.X + Mathf.Cos(g) * away, c.Y + Mathf.Sin(g) * away * 0.86f, w * Mathf.Sin(Mathf.Pi * Mathf.Min(j / 5f * 0.92f + 0.04f, 1f)));
                }
                on.Add(line, i + 40, show);
            }
        }
    }
}
