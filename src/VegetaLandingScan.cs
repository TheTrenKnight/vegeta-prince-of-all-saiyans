using System;
using System.Collections.Generic;
using System.Globalization;
using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Vfx.Utilities;
using VegetaMod.VegetaCode.Characters;

namespace VegetaMod.VegetaCode.Presentation
{
    // After his fly-in Vegeta taps his scouter and scans the enemies: the light climbs every one of them at once, each has its own
    // power level beside it.
    internal sealed class VegetaLandingScan
    {
        private const string Dir = "res://Vegeta/Images/Charui/vegeta_combat_model";
        private const string Pose = Dir + "_scouter_pose.png", Hurt = Dir + "_hurt_pose.png", Landed = Dir + "_frame_block_3_recover.png";
        internal const float From = 0.12f, Up = 0.95f, Out = 1.95f;          // the light starts, is at the head, the numbers go
        private const float Blow = Up + 0.42f, End = Blow + 1.35f;
        private const long Turns = 9000L, TooMuch = 530000L;
        private const float Unit = 0.176f;
        private static readonly Vector3[] Red = { new Vector3(1f, 0.30f, 0.25f), new Vector3(1f, 0.90f, 0.84f) };
        private static readonly Vector3[] Bits = { new Vector3(0.93f, 0.93f, 0.96f), new Vector3(1f, 0.32f, 0.36f), new Vector3(0.36f, 0.38f, 0.46f) };   // casing, red glass, dark parts

        // the Vegetas who fly into the same fight
        internal sealed class Group
        {
            internal int Count;
            internal VegetaLandingScan First;                                 // draws the lit enemies and the numbers
            internal float Lost = -1f;                                        // when a scouter blew up, on its clock: the numbers go with it
        }

        private sealed class Foe
        {
            internal decimal Full, Level;                                     // unhurt; as the scan began
            internal float RedAt = 99f;
        }

        private readonly Group _group;
        private readonly Creature _me;
        private readonly Sprite2D _model, _glint;
        private readonly Node2D _root;
        private readonly Vector2 _lens;
        private readonly float _k;                                            // the readout's scale, like the scouter cards
        private readonly bool _lead, _big;
        private readonly VegetaScouterScan _scan;
        private readonly VegetaRescan.Batch _tags;                            // the lenses and the rings
        private readonly VegetaKiPen _pen;
        private readonly List<Foe> _foes = new List<Foe>();
        private readonly Sprite2D[] _smoke = new Sprite2D[7];
        private float _off = -1f;                                             // when something else took his picture
        private bool _blown;
        private int _heard;
        private Vector2 _eye, _head;

        // from VegetaCrashLanding: he stands again
        internal static void Start(Group group, Creature me, Sprite2D model)
        {
            try
            {
                NCombatRoom room = NCombatRoom.Instance;
                if (room == null || room.CombatVfxContainer == null || me.CombatState == null || !ResourceLoader.Exists(Pose, "")) { return; }
                List<Creature> foes = new List<Creature>();
                foreach (Creature c in me.CombatState.HittableEnemies) { if (c != null && c.IsAlive && c.Monster != null) { foes.Add(c); } }
                if (foes.Count == 0) { return; }
                VegetaLandingScan s = new VegetaLandingScan(group, me, model, room.CombatVfxContainer, foes);
                Tween tw = s._root.CreateTween();
                tw.TweenMethod(Callable.From<float>(s.Show), 0f, End, End);
                tw.TweenCallback(Callable.From(new Action(delegate { if (GodotObject.IsInstanceValid(s._root)) { s._root.QueueFree(); } })));
            }
            catch (Exception ex) { GD.PrintErr("[Vegeta] landing scan skipped: " + ex.Message); }
        }

        private VegetaLandingScan(Group group, Creature me, Sprite2D model, Node layer, List<Creature> foes)
        {
            _group = group; _me = me; _model = model; _lead = group.First == null;
            if (_lead) { group.First = this; }
            _root = new Node2D { Name = "VegetaLandingScan", ZIndex = 30 };
            layer.AddChild(_root);
            _k = Mathf.Abs(model.GlobalScale.Y) / 0.085f;
            Vector2 lens = VegetaScouterPose.BaseLens(model);
            _eye = lens; _lens = _root.ToLocal(lens);
            Transform2D screen = _root.GetGlobalTransformWithCanvas().AffineInverse();
            _glint = new Sprite2D { Texture = VegetaScouterPose.Glow, Material = VegetaScouterPose.Add, Visible = false }; _root.AddChild(_glint);
            _scan = new VegetaScouterScan(_root, _lens, (screen * Vector2.Zero).Y, _k, false, foes);
            foreach (Creature c in foes)
            {
                decimal full = VegetaPowerLevel.Of(c);
                VegetaRescan.Keep(c, full);
                Foe f = new Foe { Full = full, Level = Now(full, c) };
                for (int i = 0; f.Level >= Turns && i <= 400; i++) { if (Climb(f.Level, i / 400f) >= Turns) { f.RedAt = From + (Up - From) * i / 400f; break; } }
                _big |= f.Level >= TooMuch;
                _scan.TurnsRed(c, f.RedAt);
                _foes.Add(f);
            }
            if (_lead) { _tags = VegetaRescan.Lenses(_root, foes, false); }
            for (int i = 0; i < _smoke.Length; i++) { _smoke[i] = new Sprite2D { Texture = VegetaScouterPose.Glow, Visible = false }; _root.AddChild(_smoke[i]); }
            _pen = new VegetaKiPen(_root, "VegetaScouterBlast", 1);
            VegetaHakaiVfx.SwapPose(me, model, Pose, 0.35f);                  // kept up from frame to frame (Hold), so a card's own picture is never held back by it
            Sprite2D before = model.GetNodeOrNull<Sprite2D>(new NodePath("VegetaPoseCrossfade")); Texture2D landed = ResourceLoader.Load<Texture2D>(Landed);
            if (before != null && landed != null) { before.Texture = landed; }
        }

        private static decimal Now(decimal full, Creature c) { return Math.Max(1m, Math.Round(full * VegetaRescan.Part(c))); }

        private static string Say(decimal n) { return n.ToString("N0", CultureInfo.InvariantCulture); }

        // the number on its way up: slow at first, the last of it in a rush
        private static decimal Climb(decimal n, float p)
        {
            if (p >= 1f) { return n; }
            return Math.Floor(n <= 400m ? n * (decimal)p : (decimal)(400.0 * Math.Pow((double)n / 400.0, p * (0.55 + 0.45 * p))));
        }

        private static float Win(float t, float a, float b) { return VegetaKiPen.Win(t, a, b); }
        private static float R(float a, float b) { return VegetaKiPen.Rnd(a, b); }

        private void Show(float t)
        {
            if (!GodotObject.IsInstanceValid(_root)) { return; }
            try
            {
                Hold(t);
                Sounds(t);
                float mine = _off < 0f ? 1f : 1f - Win(t, _off, _off + 0.10f);
                _scan.ShowLanding(t, _lead, mine);
                float g = (t - 0.06f) / 0.16f;
                _glint.Visible = g >= 0f && g <= 1f && _off < 0f;
                if (_glint.Visible) { _glint.Position = _lens; _glint.Scale = Vector2.One * (0.15f + 0.2f * g) * _k; _glint.Modulate = new Color(1f, 0.6f, 0.6f, 1f - g); }
                if (_lead) { Numbers(t); }
                Blast(t - Blow);
            }
            catch (Exception ex) { GD.PrintErr("[Vegeta] landing scan stopped: " + ex.Message); _root.QueueFree(); }
        }

        private void Sounds(float t)
        {
            if (!_lead || _off >= 0f) { return; }
            if (_heard == 0 && t >= From) { _heard = 1; VegetaKiSfx.PlayFrom(_me, "vegeta_scouter_scan", VegetaScouterPose.ScanSlot, VegetaScouterPose.ScanLock - (Up - From)); }
            if (_heard == 1 && _big && t >= Up) { _heard = 2; VegetaKiSfx.PlayOn(_me, "vegeta_scouter_alarm", VegetaScouterPose.BreakSlot); }
        }

        // his own picture: the tap until the numbers go, or until the scouter blows up on his head
        private void Hold(float t)
        {
            if (_off >= 0f || _blown || t >= Out) { return; }
            if (_me.IsDead || !GodotObject.IsInstanceValid(_model) || !_model.IsInsideTree() || VegetaFrames.ShownPath(_model) != Pose) { _off = t; return; }
            if (_big && t >= Blow)
            {
                _blown = true;
                if (_group.Lost < 0f) { _group.Lost = Blow; }
                _head = _model.ToGlobal(new Vector2((_model.FlipH ? 1f : -1f) * 100f, 226f * 2f - 1024f));   // where the scouter sits as his head snaps back
                _pen.G = Mathf.Max(0.05f, Mathf.Abs(_model.GlobalScale.Y) / Unit);
                VegetaPoseHold.Cut(_model, Hurt, 0.32f);
                VegetaKiSfx.PlayOn(_me, "vegeta_scouter_blow", VegetaScouterPose.BreakSlot); VegetaKiScene.Shake(ShakeStrength.Medium);
                return;
            }
            VegetaPoseHold.Bump(_model, Pose, 0.12f);
        }

        private void Numbers(float t)
        {
            float p = Win(t, From, Up), al = VegetaKiPen.Soft(Win(t, From - 0.02f, From + 0.08f)) * (_group.Lost >= 0f ? 1f : 1f - VegetaKiPen.Soft(Win(t, Out - 0.12f, Out)));
            int j = (int)(t * 60f);
            for (int i = 0; i < _foes.Count; i++)
            {
                Foe f = _foes[i]; VegetaRescan.Foe g = _tags.Foes[i];
                if (g.Tag == null) { continue; }
                float shake = t >= f.RedAt ? 2.4f * (1f - Win(t - f.RedAt, 0f, 0.22f)) : 0f;
                if (_big) { shake = Mathf.Max(shake, 3.4f * Win(t, Up - 0.1f, Blow)); }
                g.Shake = new Vector2(R(j, 51 + i) - 0.5f, R(j, 71 + i) - 0.5f) * (2f * VegetaScanLens.U * shake);
                g.Heat = Heat(t, f.RedAt); g.Crack = _big ? Win(t, Up + 0.13f, Blow) : 0f; g.Burst = _group.Lost >= 0f ? t - _group.Lost : -1f;
                g.Colour = VegetaScanLens.Ink; g.Number = Say(Climb(Now(f.Full, g.Who), p)); g.Rolls = p < 1f; g.Small.Text = VegetaRescan.Left(p < 1f, g.Who);
            }
            VegetaRescan.Tell(_tags, t - From, al);
        }

        internal static float Heat(float t, float at) { return VegetaKiPen.Soft(Win(t, at - 0.02f, at + 0.03f)); }

        private void Blast(float b)
        {
            bool on = _blown && b >= 0f && _pen.Alive;
            Vector2 p = _eye.Lerp(_head, VegetaKiPen.Out(Win(b, 0f, 0.05f)));
            float g = _pen.G, k = g * Unit / 0.085f;
            _pen.Begin();
            if (on)
            {
                float o = b / 0.28f;
                _pen.Star(p, 78f, b, 0.28f, Red, 0.4f);
                if (o < 1f) { _pen.Dot(p, 78f * 2.0706f * (0.5f + 0.9f * o), 1f - o, new Vector3(1f, 0.93f, 0.86f)); }
                _pen.Streaks(Red);
                for (int i = 0; i < 26; i++)
                {
                    float v = b / (0.20f + 0.22f * R(i, 42));
                    if (v >= 1f) { continue; }
                    float far = 50f + 135f * R(i, 43), v0 = Mathf.Max(0f, v - 0.25f);
                    Vector2 d = VegetaKiPen.Dir(6.283f * R(i, 41));
                    _pen.Streak(p + (d * (far * VegetaKiPen.Out(v0)) + new Vector2(0f, 60f * v0 * v0)) * g, p + (d * (far * VegetaKiPen.Out(v)) + new Vector2(0f, 60f * v * v)) * g, 3.6f + 2.6f * R(i, 44), 1f - v * 0.6f);
                }
                _pen.Done();
                float[] turn = { 0f, 1.5f, 3.2f, 4.6f }, size = { 1f, 0.7f, 1f, 0.6f };
                _pen.Cut();
                for (int c = 0; c < 3 && b < 0.70f; c++)
                {
                    for (int i = 0; i < (c < 2 ? 10 : 3); i++)
                    {
                        float an = -1.57f + (R(i, 61 + c) - 0.5f) * 2.9f, speed = 130f + 230f * R(i, 64 + c), s = 4.5f + 5.5f * R(i, 67 + c), spin = 6.3f * R(i, 70 + c) + b * (R(i, 73 + c) - 0.5f) * 40f;
                        Vector2 at = p + (VegetaKiPen.Dir(an) * (speed * b) + new Vector2(0f, 620f * b * b)) * g;
                        Vector2[] q = new Vector2[4];
                        for (int j = 0; j < 4; j++) { q[j] = at + VegetaKiPen.Dir(spin + turn[j]) * (s * size[j] * g); }
                        _pen.Piece(q, Bits[c], 1f - Win(b, 0.45f, 0.70f));
                    }
                }
                _pen.CutDone();
            }
            _pen.End();
            for (int i = 0; i < _smoke.Length; i++)
            {
                float v = (b - 0.05f - 0.07f * i) / 0.75f;
                _smoke[i].Visible = on && v > 0f && v < 1f;
                if (!_smoke[i].Visible) { continue; }
                float r = (7f + 20f * v) * g * (1f + 0.3f * R(i, 81));
                _smoke[i].Position = _root.ToLocal(p + new Vector2((R(i, 82) - 0.5f) * 26f - 14f * v, -(10f + 78f * v)) * g);
                _smoke[i].Scale = Vector2.One * (r / 64f); _smoke[i].Modulate = new Color(0.34f, 0.34f, 0.37f, 0.5f * (1f - v) * Mathf.Min(1f, v * 6f));
            }
        }
    }
}
