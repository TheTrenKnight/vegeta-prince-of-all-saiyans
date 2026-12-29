using System;
using System.Collections.Generic;
using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Nodes.Vfx.Utilities;
using VegetaMod.VegetaCode.Characters;

namespace VegetaMod.VegetaCode.Presentation
{
    // The Great Ape holds it in the open hand of his standing picture, in his palm: under the thumb and behind the fingertips, so
    // nothing of it goes through a finger.
    internal sealed class VegetaScouterCrush
    {
        private const string Sheet = "res://Vegeta/Images/Vfx/scouter_crush.png";
        private const string ApeSheet = "res://Vegeta/Images/Vfx/scouter_crush_ape.png", Ape = "vegeta_combat_model_great_ape";
        internal const float Take = 0.10f, Length = 1.75f;   // when the readout ends; how long all of it runs
        private const float There = 0.20f, Behind = 0.17f, Tight = 0.45f, Squeeze = 0.72f, Fist = 0.70f;
        private const float Unit = 0.176f;
        private static readonly Vector3[] Red = { new Vector3(1f, 0.30f, 0.25f), new Vector3(1f, 0.90f, 0.84f) };
        private static readonly Vector3[] Bits = { new Vector3(0.93f, 0.93f, 0.96f), new Vector3(1f, 0.32f, 0.36f), new Vector3(0.36f, 0.38f, 0.46f) };   // casing, red glass, dark parts
        private static readonly Vector3[] Dust = { Bits[0], Bits[1], new Vector3(0.50f, 0.52f, 0.60f) };
        private static readonly Rect2 Device = new Rect2(475f, 180f, 123f, 103f), Green = new Rect2(137f, 434f, 123f, 103f);
        private static readonly Rect2 ApeDevice = new Rect2(16f, 16f, 132f, 112f), ApeHeld = new Rect2(164f, 16f, 119f, 97f), ApeThumb = new Rect2(393f, 16f, 61f, 59f);
        private static readonly Vector2 ApeEar = new Vector2(736f, 152f), ApeHeldAt = new Vector2(0.5f, 1.5f), ApeThumbAt = new Vector2(766.5f, 367.5f);
        private static readonly Vector3 GreenGlass = new Vector3(0.60f, 0.87f, 0.15f);

        private sealed class Grip
        {
            internal readonly Rect2 Cut; internal readonly Vector2 At, Hold, Knuckles;
            internal Grip(float x, float y, float w, float h, float ax, float ay, float hx, float hy, float fx, float fy)
            {
                Cut = new Rect2(x, y, w, h); At = new Vector2(ax, ay) + Cut.Size * 0.5f; Hold = new Vector2(hx, hy); Knuckles = new Vector2(fx, fy);
            }
        }

        private static readonly Grip Majin = new Grip(270f, 16f, 219f, 129f, 450f, 514f, 555f, 574f, 755f, 632f);   // the same drawing in four forms
        private static readonly Dictionary<string, Grip> Grips = new Dictionary<string, Grip>(StringComparer.Ordinal)
        {
            { Ape, new Grip(299f, 16f, 78f, 163f, 807f, 345f, 798f, 424f, 836f, 470f) },
            { "vegeta_combat_model", new Grip(248f, 321f, 134f, 81f, 564f, 267f, 628f, 272f, 785f, 417f) },
            { "vegeta_combat_model_majin", Majin }, { "vegeta_combat_model_super_saiyan_1", Majin }, { "vegeta_combat_model_super_saiyan_2", Majin }, { "vegeta_combat_model_ultra_ego", Majin },
            { "vegeta_combat_model_super_vegeta", new Grip(16f, 434f, 105f, 60f, 587f, 291f, 645f, 300f, 698f, 566f) },
            { "vegeta_combat_model_super_saiyan_3", new Grip(328f, 180f, 131f, 110f, 514f, 495f, 572f, 540f, 745f, 515f) },
            { "vegeta_combat_model_super_saiyan_4", new Grip(16f, 16f, 238f, 148f, 495f, 463f, 616f, 532f, 810f, 508f) },
            { "vegeta_combat_model_super_saiyan_god", new Grip(125f, 321f, 107f, 90f, 595f, 233f, 650f, 252f, 690f, 517f) },
            { "vegeta_combat_model_super_saiyan_blue", new Grip(398f, 321f, 108f, 72f, 599f, 281f, 652f, 290f, 697f, 640f) },
            { "vegeta_combat_model_super_saiyan_blue_evolved", new Grip(16f, 321f, 93f, 97f, 604f, 230f, 647f, 258f, 705f, 560f) },
            { "vegeta_combat_model_ultra_ego_destroyer", new Grip(16f, 180f, 296f, 125f, 350f, 403f, 498f, 467f, 685f, 518f) }
        };

        private readonly Creature _me;
        private readonly Sprite2D _model, _device, _fingers, _thumb;   // the thumb: the Great Ape only
        private readonly VegetaKiPen _pen;
        private readonly Grip _grip;
        private readonly string _tap, _open, _fist;
        private readonly bool _red;                           // the glass of the scouter he wears
        private readonly Vector2 _eye;                        // the lens, in his picture's own space
        private Vector2 _burst;
        private int _step;                                    // 0 the tap, 1 the open hand, 2 the fist, 3 something else took his picture: nothing more of it

        // null: this form keeps the old end
        internal static VegetaScouterCrush Make(Node2D root, Creature me, Sprite2D model, string stem, string tap, Vector2 lens)
        {
            Grip grip;
            bool ape = stem.EndsWith("/" + Ape, StringComparison.Ordinal);
            string pieces = ape ? ApeSheet : Sheet, open = ape ? stem + ".png" : stem + "_power_ball_pose.png", fist = stem + "_charge_pose.png";
            if (!Grips.TryGetValue(stem.Substring(stem.LastIndexOf('/') + 1), out grip) || !ResourceLoader.Exists(open, "") || !ResourceLoader.Exists(fist, "") || !ResourceLoader.Exists(pieces, "") || (ape && !tap.EndsWith("_scouter_tap.png", StringComparison.Ordinal))) { return null; }
            Texture2D sheet = ResourceLoader.Load<Texture2D>(pieces, null, ResourceLoader.CacheMode.Reuse);
            return sheet == null ? null : new VegetaScouterCrush(root, me, model, grip, sheet, stem, tap, open, fist, lens);
        }

        private VegetaScouterCrush(Node2D root, Creature me, Sprite2D model, Grip grip, Texture2D sheet, string stem, string tap, string open, string fist, Vector2 lens)
        {
            _me = me; _model = model; _grip = grip; _tap = tap; _open = open; _fist = fist; _eye = model.ToLocal(lens);
            bool ape = stem.EndsWith("/" + Ape, StringComparison.Ordinal);
            if (stem.EndsWith("_super_saiyan_3", StringComparison.Ordinal)) { _eye = Spot(new Vector2(662f, 292f)); }
            _red = ape || stem.EndsWith("/vegeta_combat_model", StringComparison.Ordinal);
            _device = Piece(root, sheet, ape ? ApeDevice : _red ? Device : Green); _fingers = Piece(root, sheet, grip.Cut); _thumb = ape ? Piece(root, sheet, ApeThumb) : null;
            _pen = new VegetaKiPen(root, "VegetaScouterCrush", 1);
        }

        private static Sprite2D Piece(Node2D root, Texture2D sheet, Rect2 cut)
        {
            Sprite2D s = new Sprite2D { Texture = sheet, RegionEnabled = true, RegionRect = cut, Visible = false, TextureFilter = CanvasItem.TextureFilterEnum.LinearWithMipmaps };
            root.AddChild(s);
            return s;
        }

        private static float Win(float t, float a, float b) { return VegetaKiPen.Win(t, a, b); }
        private static float R(float a, float b) { return VegetaKiPen.Rnd(a, b); }

        // a pixel of the 1024 px pictures, in his picture's own space
        private Vector2 Spot(Vector2 px) { return new Vector2((px.X * 2f - 1024f) * (_model.FlipH ? -1f : 1f), px.Y * 2f - 1024f); }

        private void Lay(Sprite2D s, Vector2 at, float degrees, float size)
        {
            float side = _model.FlipH ? -1f : 1f;
            s.GlobalTransform = _model.GlobalTransform * new Transform2D(Mathf.DegToRad(degrees) * side, new Vector2(2f * size, 2f * size), 0f, at);
            s.FlipH = _model.FlipH;
        }

        // every frame; <b>: seconds since the number was full
        internal void Show(float b)
        {
            if (!_pen.Alive) { return; }
            _device.Visible = false; _fingers.Visible = false;
            if (_thumb != null) { _thumb.Visible = false; }
            _pen.Begin();
            if (_step < 3 && b >= Take)
            {
                if (_me == null || _me.IsDead || !GodotObject.IsInstanceValid(_model) || !_model.IsInsideTree()) { if (_step < 2) { _step = 3; } }
                else if (_step == 0) { _step = VegetaFrames.ShownPath(_model) == _tap && VegetaPoseHold.Cut(_model, _open, Squeeze - Take + 0.15f) ? 1 : 3; }
                else if (_step == 1 && VegetaFrames.ShownPath(_model) != _open) { _step = 3; }
                else if (_step == 1 && b >= Squeeze)
                {
                    _step = VegetaPoseHold.Cut(_model, _fist, Fist) ? 2 : 3;
                    if (_step == 2) { _burst = _model.ToGlobal(Spot(_grip.Knuckles)); _pen.G = Mathf.Max(0.05f, Mathf.Abs(_model.GlobalScale.Y) / Unit); VegetaKiScene.Shake(ShakeStrength.Weak); }
                }
                if (_step == 1) { if (_thumb != null) { HoldApe(b); } else { Hold(b); } }
                else if (_step == 2) { Burst(b - Squeeze); }
            }
            _pen.End();
        }

        private void Hold(float b)
        {
            float e = VegetaKiPen.Out(Win(b, Take, There)), tight = Win(b, Tight, Squeeze), side = _model.FlipH ? -1f : 1f;
            Vector2 at = _eye.Lerp(Spot(_grip.Hold), e) + new Vector2(Mathf.Sin(b * 90f) * Win(b, 0.42f, Squeeze) * 1.6f / Unit * side, 0f);
            Lay(_device, at, 14f - 10f * e - 5f * Mathf.Sin(b * 60f) * tight, 1f - 6f / 46f * tight);
            _device.Visible = true;
            if (b < Behind) { return; }
            Lay(_fingers, Spot(_grip.At), 0f, 1f);
            _fingers.Modulate = _model.Modulate; _fingers.SelfModulate = _model.SelfModulate; _fingers.Visible = true;
        }

        private void HoldApe(float b)
        {
            float e = VegetaKiPen.Out(Win(b, Take, There)), tight = Win(b, Tight, Squeeze), side = _model.FlipH ? -1f : 1f, turn = -(19f - 15f * e + 3f * Mathf.Sin(b * 60f) * tight), size = 0.95f - 0.07f * e - 0.05f * tight;
            bool lies = e > 0.985f;
            Vector2 at = Spot(ApeEar).Lerp(Spot(_grip.Hold), e) + new Vector2(Mathf.Sin(b * 90f) * Win(b, 0.42f, Squeeze) * 3.2f * side, 0f);
            _device.RegionRect = lies ? ApeHeld : ApeDevice;
            if (lies) { Lay(_device, at + new Vector2(ApeHeldAt.X * 2f * side, ApeHeldAt.Y * 2f), turn + 4f, size / 0.88f); } else { Lay(_device, at, turn, size); }
            Lay(_fingers, Spot(_grip.At), 0f, 1f); Lay(_thumb, Spot(ApeThumbAt), 0f, 1f);
            _fingers.Modulate = _thumb.Modulate = _model.Modulate; _fingers.SelfModulate = _thumb.SelfModulate = _model.SelfModulate;
            _device.Visible = true; _fingers.Visible = true; _thumb.Visible = e > 0.9f;
        }

        private void Burst(float c)
        {
            Vector2 p = _burst;
            float g = _pen.G, o = c / 0.20f;
            _pen.Star(p, 60f, c, 0.22f, Red, 0.3f);
            if (o < 1f) { _pen.Dot(p, 52f * 2.0706f * (0.5f + 0.9f * o), 1f - o, new Vector3(1f, 0.93f, 0.86f)); }
            _pen.Streaks(Red);
            for (int i = 0; i < 18; i++)
            {
                float v = c / (0.20f + 0.22f * R(i, 242));
                if (v >= 1f) { continue; }
                float far = 34f + 90f * R(i, 243), v0 = Mathf.Max(0f, v - 0.25f);
                Vector2 d = VegetaKiPen.Dir(6.283f * R(i, 241));
                _pen.Streak(p + (d * (far * VegetaKiPen.Out(v0)) + new Vector2(0f, 60f * v0 * v0)) * g, p + (d * (far * VegetaKiPen.Out(v)) + new Vector2(0f, 60f * v * v)) * g, 3.6f + 2.6f * R(i, 244), 1f - v * 0.6f);
            }
            _pen.Done();
            float[] turn = { 0f, 1.5f, 3.2f, 4.6f }, size = { 1f, 0.7f, 1f, 0.6f };
            _pen.Cut();
            for (int k = 0; k < 3 && c < 0.85f; k++)
            {
                for (int i = 0; i < (k < 2 ? 12 : 4); i++)
                {
                    float an = -1.57f + (R(i, 261 + k) - 0.5f) * 3.5f, speed = 90f + 210f * R(i, 264 + k), s = (4.5f + 5.5f * R(i, 267 + k)) * 1.05f, spin = 6.3f * R(i, 270 + k) + c * (R(i, 273 + k) - 0.5f) * 40f;
                    Vector2 at = p + (VegetaKiPen.Dir(an) * (speed * c) + new Vector2(0f, 620f * c * c)) * g;
                    Vector2[] q = new Vector2[4];
                    for (int j = 0; j < 4; j++) { q[j] = at + VegetaKiPen.Dir(spin + turn[j]) * (s * size[j] * g); }
                    _pen.Piece(q, k == 1 && !_red ? GreenGlass : Bits[k], 1f - Win(c, 0.60f, 0.85f));
                }
            }
            for (int i = 0; i < 9; i++)                                             // crumbs out of his fist
            {
                float v = c - 0.18f - 0.05f * i;
                if (v <= 0f || v >= 0.55f) { continue; }
                float s = (2.2f + 2f * R(i, 271)) * g;
                Vector2 at = p + new Vector2((R(i, 272) - 0.5f) * 26f, 14f + 520f * v * v) * g, w = new Vector2(s * 0.5f, 0f), h = new Vector2(0f, s * 0.5f);
                _pen.Piece(new Vector2[] { at - w - h, at + w - h, at + w + h, at - w + h }, i % 3 == 1 && !_red ? GreenGlass : Dust[i % 3], 1f - Win(v, 0.40f, 0.55f));
            }
            _pen.CutDone();
        }
    }
}
