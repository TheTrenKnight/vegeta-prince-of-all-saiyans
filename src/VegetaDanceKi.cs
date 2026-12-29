using System;
using Godot;

namespace VegetaMod.VegetaCode.Presentation
{
    // Their fingertips meet and the ki bursts out between them; the two burn up in it, and one figure of light stands there, ribbons
    // racing round him, until Gogeta is left.
    internal sealed class VegetaDanceKi
    {
        private const float F = VegetaFusionKi.F;
        private const float S = 1.21f / 8f;            // one pixel of the drawings, in older px
        internal const float Mid = 95f;                // where their fingertips meet, older px from his feet
        internal const float One = 2.74f;              // from here on they are one
        private const string Dir = "res://Vegeta/Images/Charui/vegeta_fusion_";

        private readonly Node2D _root;
        private readonly VegetaKiBrush _under, _over, _top;
        private readonly VegetaKiStrokes _flares;
        private readonly VegetaKiMoves.Sparks _sparks;
        private readonly Sprite2D _heart, _flash, _vegRim, _gokuRim, _oneRim, _vegLight, _gokuLight, _oneLight;
        private readonly Vector2 _feet;
        private readonly float _side, _unit;

        // <behind>: a node below the fighters' pictures, <before>: one above them; both without an offset of their own in <root>
        internal VegetaDanceKi(Node2D root, Node2D behind, Node2D before, Vector2 feet, float side, float unit)
        {
            _root = root; _feet = feet; _side = side; _unit = unit;
            _under = new VegetaKiBrush(behind);
            _heart = White(behind);
            _vegRim = Picture(behind, "veg_ha_rim"); _gokuRim = Picture(behind, "goku_ha_rim"); _oneRim = Picture(behind, "gogeta_rim");
            _vegLight = Picture(before, "veg_ha_light"); _gokuLight = Picture(before, "goku_ha_light"); _oneLight = Picture(before, "gogeta_light");
            _over = new VegetaKiBrush(before);
            _flares = new VegetaKiStrokes(before, false);
            _top = new VegetaKiBrush(before);
            _flash = White(before);
            _sparks = new VegetaKiMoves.Sparks(before, VegetaKiMoves.Gold, 30, 420f * unit, 1100f * unit, 420f * unit, 0.70f, 4, 6f * unit, 0.07f);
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

        // the white middle of the burst: solid, then softly gone at its rim
        private static Texture2D s_white;
        private static Sprite2D White(Node parent)
        {
            if (s_white == null || !GodotObject.IsInstanceValid(s_white))
            {
                float[] at = new float[13]; Color[] c = new Color[13];
                for (int i = 0; i < 13; i++) { float x = i / 12f; at[i] = 0.44f + 0.56f * x; c[i] = new Color(1f, 1f, 0.94f, 1f - x * x * (3f - 2f * x)); }
                Gradient g = new Gradient(); g.Offsets = at; g.Colors = c;
                GradientTexture2D t = new GradientTexture2D();
                t.Gradient = g; t.Fill = GradientTexture2D.FillEnum.Radial; t.FillFrom = new Vector2(0.5f, 0.5f); t.FillTo = new Vector2(1f, 0.5f); t.Width = 256; t.Height = 256;
                s_white = t;
            }
            Sprite2D s = new Sprite2D(); s.Texture = s_white; s.Centered = true; s.Visible = false;
            parent.AddChild(s);
            return s;
        }

        private static float Win(float t, float a, float b) { return VegetaKiMoves.Win(t, a, b); }
        private static float Ease(float t, float a, float b) { float x = Win(t, a, b); return x * x * (3f - 2f * x); }
        private static float Apart(float t) { float s = 1f - VegetaKiMoves.Out(Win(t, 1.70f, 1.90f)), n = Win(t, 2.45f, 2.80f); return 24f * s - 34f * n * n; }

        // the middles of the two leaning drawings, older px from his feet: their fingertips (45 and 24 px from the drawings' inner edges) meet at Mid
        internal static float VegetaX(float t) { return Mid + (45f - 1257f / 2f) * S - Apart(t); }
        internal static float GokuX(float t) { return Mid + (1126f / 2f - 24f) * S + Apart(t); }
        // how bright the burst makes them
        internal static float Lit(float t) { return 1f + 0.25f * Ease(t, 2.02f, 2.16f); }
        internal static float Shake(float t) { return (t < 3.2f ? 1.5f * Win(t, 2.05f, 2.95f) : 0f) + 5f * (Win(t, 3.15f, 3.2f) - Win(t, 3.2f, 3.5f)); }

        private void Place(Sprite2D s, float x, float y, float wide, float high, float alpha, float glow)
        {
            if (s == null || !GodotObject.IsInstanceValid(s)) { return; }
            s.Visible = alpha > 0.004f;
            if (!s.Visible) { return; }
            s.FlipH = _side < 0f; s.Position = _feet + new Vector2(x * _side, y) * _unit; s.Scale = new Vector2(wide, high) * _unit; s.Modulate = new Color(glow, glow, glow, alpha);
        }

        // the white middle, <r> units in radius
        private void Heart(Sprite2D s, float x, float y, float r) { Place(s, x, y, r * 1.25f * 1.15f / 128f, r * 1.25f / 128f, r > 2f ? 1f : 0f, 1f); }

        // <there>: Gogeta's own sprite is shown (the fusion is done), so the light may let go of him
        internal void Draw(float t, bool there)
        {
            _under.Begin(); _over.Begin(); _top.Begin(); _flares.Begin();
            const float x = Mid * F, y = -93f * F;
            float beat = Mathf.Sin(t * 20f), pair = 0f, light = 0f, one = 0f, oneRim = 0f, heart = 0f, flash = 0f, cx = x;
            if (t > 2.02f && t < One)   // the burst between their fingertips
            {
                float k = Ease(t, 2.02f, 2.16f);
                pair = 0.5f * k; light = Ease(t, 2.36f, 2.60f); heart = 62f * k;
                VegetaFusionKi.Star(_under, x, y, 300f, t - 2.02f, t, 58, 3f, 0.12f, 1f, k, 0.80f);
                VegetaFusionKi.Ribbons(_under, false, x, 0f, 330f, 300f, t, 1.05f * k + 0.05f, 5, 2f, 1f, 0.70f, k);
                VegetaFusionKi.Ribbons(_over, true, x, 0f, 330f, 300f, t, 0.55f * k + 0.05f, 3, 2f, 1f, 0.70f, k);
                VegetaFusionKi.Bits(_over, x, -170f, 330f, 180f, t, 18, 4f, k);
                _flares.Flare(x * _unit, -115f * F * _unit, (9f + 3f * beat) * k * F * 0.65f * _unit, 2f, k);
                _flares.Flare(x * _unit, -65f * F * _unit, (8f + 3f * beat) * k * F * 0.65f * _unit, 5f, k);
            }
            if (t >= One && t < 3.80f)   // one figure of light, the ribbons racing round him
            {
                cx = x * (1f - Ease(t, 2.80f, 3.16f));
                float gone = Ease(t, 3.38f, 3.76f), show = 1f - gone, wide = (1.05f + 0.15f * beat) * (1f - 0.6f * gone), open = 0.80f + 0.26f * VegetaKiMoves.Out(Win(t, One, 3.10f)) + 0.35f * gone;
                one = there ? 1f - Ease(t, 3.20f, 3.42f) : 1f; oneRim = (0.35f + 0.65f * one) * show;
                VegetaFusionKi.Ribbons(_under, false, cx, 0f, 350f, 120f, t, wide, 6, 0f, open, 0.70f, show);
                VegetaFusionKi.Ribbons(_over, true, cx, 0f, 350f, 120f, t, wide, 6, 0f, open, 0.70f, show);
                VegetaFusionKi.Bits(_over, cx, -180f, 150f, 190f, t, 16, 0f, show);
            }
            if (t > 2.56f && t < 2.98f)   // the two burn up in it
            {
                float k = Ease(t, 2.56f, 2.73f) * (1f - Ease(t, 2.76f, 2.97f));
                flash = 225f * k;
                VegetaFusionKi.Star(_top, x, y, 330f * k + 40f, 0.2f, t, 64, 3f, 0.12f, 1.1f, Mathf.Min(1f, k * 1.5f), 0.90f);
            }
            float vx = VegetaX(t) * F, gx = GokuX(t) * F, vy = -841f / 2f * S * F, gy = -830f / 2f * S * F, big = S * F;
            Heart(_heart, x, y, heart); Heart(_flash, x, y, flash);
            Place(_vegRim, vx, vy, big * 4f, big * 4f, pair, 1f); Place(_gokuRim, gx, gy, big * 4f, big * 4f, pair, 1f);
            Place(_vegLight, vx, vy, big, big, light, 1.05f); Place(_gokuLight, gx, gy, big, big, light, 1.05f);
            const float size = 0.407493f;   // one pixel of the figure's picture (884 high)
            Place(_oneRim, cx + size, -442f * size, size * 2f, size * 2f, oneRim, 1f); Place(_oneLight, cx + size, -442f * size, size, size, one, 1.05f + 0.12f * beat);
            Vector2 at = _root.GlobalPosition + _feet;
            _sparks.Set(at + new Vector2(20f * F * _side, -95f * F) * _unit, t < 3.24f ? -1f : t - 3.08f);
            _under.Show(_feet, _side, _unit, t); _over.Show(_feet, _side, _unit, t); _top.Show(_feet, _side, _unit, t); _flares.Show(at, _side, t, 1f);
        }
    }
}
