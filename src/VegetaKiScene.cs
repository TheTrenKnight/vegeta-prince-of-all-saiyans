using System;
using Godot;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Vfx.Utilities;
using VegetaMod.VegetaCode.Characters;

namespace VegetaMod.VegetaCode.Presentation
{
    internal sealed class VegetaKiScene
    {
        private const float Normal = 0.176f;
        private readonly Sprite2D _him;
        private readonly bool[] _done = new bool[12];
        private NCreature[] _moved = new NCreature[0];
        private bool _over;

        internal VegetaKiPen Front, Back;
        internal float G = 1f, Side = 1f;
        internal Action After;   // called once when it is over, however it ends
        internal Vector2 Mid, Foot;   // the middle and the bottom middle of his picture, every frame anew

        private VegetaKiScene(Sprite2D him) { _him = him; }

        internal Sprite2D Him { get { return _him; } }
        internal bool Alive { get { return !_over && Front != null && Front.Alive; } }
        internal bool HimThere { get { return _him != null && GodotObject.IsInstanceValid(_him) && _him.IsInsideTree() && _him.Texture != null; } }

        internal static float Unit(Sprite2D him) { return him == null ? 1f : Mathf.Max(0.05f, Mathf.Abs(him.GlobalScale.Y) / Normal); }

        // <him>: whose move it is (may be null); <back>: some of it is drawn behind him; <unit>: 0 = from his size
        internal static VegetaKiScene Run(Node parent, Sprite2D him, float unit, float seconds, bool back, Action<VegetaKiScene, float> frame, int z = 30)
        {
            if (parent == null || !GodotObject.IsInstanceValid(parent)) { return null; }
            VegetaKiScene s = new VegetaKiScene(him);
            s.G = unit > 0f ? unit : Unit(him);
            s.Front = new VegetaKiPen(parent, "VegetaKiScene", z);
            if (back && s.HimThere) { s.Back = VegetaKiPen.Behind(him, "VegetaKiScene"); }
            s.Look();
            Node2D root = s.Front.Root;
            root.TreeExiting += s.Undo;
            bool broken = false;
            Tween tw = root.CreateTween();
            tw.TweenMethod(Callable.From<float>(delegate (float t)
            {
                if (broken || s._over || !s.Front.Alive) { return; }
                try
                {
                    s.Look();
                    s.Front.G = s.G; s.Front.Begin();
                    if (s.Back != null) { s.Back.G = s.G; s.Back.Begin(); }
                    frame(s, t);
                    if (s._over) { return; }
                    s.Front.End();
                    if (s.Back != null) { s.Back.End(); }
                }
                catch (Exception ex) { broken = true; VegetaLog.Caught(ex, "VegetaKiScene"); s.Close(); }
            }), 0f, seconds, seconds);
            tw.TweenCallback(Callable.From(new Action(s.Close)));
            return s;
        }

        private void Look()
        {
            if (!HimThere) { return; }
            Rect2 r = _him.GetRect();
            Mid = _him.ToGlobal(r.GetCenter()); Foot = _him.ToGlobal(new Vector2(r.GetCenter().X, r.End.Y));
            Side = _him.FlipH ? -1f : 1f;
        }

        // over before its time
        internal void Stop() { if (!_over) { Close(); } }

        private void Close()
        {
            _over = true;
            Undo();
            if (Front != null) { Front.Free(); }
            if (Back != null) { Back.Free(); }
        }

        private void Undo()
        {
            foreach (NCreature n in _moved) { Shift(n, Vector2.Zero); Press(n, 1f, 1f); }
            _moved = new NCreature[0];
            Action after = After; After = null;
            if (after != null) { try { after(); } catch (Exception ex) { VegetaLog.Caught(ex, "VegetaKiScene"); } }
        }

        // true the first time only
        internal bool Once(int i) { if (_done[i]) { return false; } _done[i] = true; return true; }

        internal static void Shake(ShakeStrength strength, ShakeDuration how = ShakeDuration.Short)
        {
            NGame game = NGame.Instance;
            if (game != null) { game.ScreenShake(strength, how, 180f); }
        }

        internal void Move(NCreature n, Vector2 by)
        {
            if (n == null || !GodotObject.IsInstanceValid(n) || n.Visuals == null) { return; }
            if (Array.IndexOf(_moved, n) < 0) { if (by == Vector2.Zero) { return; } Array.Resize(ref _moved, _moved.Length + 1); _moved[_moved.Length - 1] = n; }
            Shift(n, by * G);
        }

        // the game itself always rests a picture at 0,0 (NCreature)
        private static void Shift(NCreature n, Vector2 by)
        {
            if (n == null || !GodotObject.IsInstanceValid(n) || n.Visuals == null || !GodotObject.IsInstanceValid(n.Visuals)) { return; }
            n.Visuals.Position = by;
        }

        private float _px = 1f, _py = 1f;
        private NCreature _pressed;

        // squashed (flat > 0) or stretched by a blow
        internal void Squash(NCreature n, float flat)
        {
            if (n == null || !GodotObject.IsInstanceValid(n) || n.Visuals == null) { return; }
            if (Array.IndexOf(_moved, n) < 0) { if (Mathf.Abs(flat) < 0.001f) { return; } Array.Resize(ref _moved, _moved.Length + 1); _moved[_moved.Length - 1] = n; }
            if (_pressed != null && _pressed != n) { return; }
            _pressed = n;
            Press(n, 1f - flat, 1f + flat * 0.6f);
        }

        // someone a little bigger while he powers up
        internal void Grow(NCreature n, float big)
        {
            if (n == null || !GodotObject.IsInstanceValid(n) || n.Visuals == null) { return; }
            if (Array.IndexOf(_moved, n) < 0) { if (big < 1.0005f) { return; } Array.Resize(ref _moved, _moved.Length + 1); _moved[_moved.Length - 1] = n; }
            if (_pressed != null && _pressed != n) { return; }
            _pressed = n;
            Press(n, big, big);
        }

        private void Press(NCreature n, float x, float y)
        {
            if (n != _pressed || n == null || !GodotObject.IsInstanceValid(n) || n.Visuals == null || !GodotObject.IsInstanceValid(n.Visuals)) { return; }
            Vector2 now = n.Visuals.Scale;
            n.Visuals.Scale = new Vector2(now.X / _px * x, now.Y / _py * y);
            _px = x; _py = y;
        }

        // how far back a blow throws someone, u seconds after it
        internal static float Knock(float u, float far)
        {
            if (u < 0f) { return 0f; }
            return far * (u < 0.05f ? VegetaKiPen.Out(u / 0.05f) : 1f - VegetaKiPen.Soft(VegetaKiPen.Win(u, 0.10f, 0.34f)));
        }

        // where someone stands: under the middle of the picture, on the ground
        internal static Vector2 Floor(NCreature n) { return new Vector2(n.VfxSpawnPosition.X, n.GlobalPosition.Y); }
    }
}
