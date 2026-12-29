using System;
using System.Collections.Generic;
using System.Globalization;
using Godot;
using VegetaMod.VegetaCode.Characters;

namespace VegetaMod.VegetaCode.Presentation
{
    internal static class VegetaKiAura
    {
        internal const float Most = 10f;   // more Ki than this looks the same

        // deep, main, white-hot
        internal static readonly Vector3[] White = { new Vector3(0.60f, 0.68f, 0.80f), new Vector3(0.90f, 0.95f, 1f), Vector3.One };
        internal static readonly Vector3[] Gold = { new Vector3(1f, 0.72f, 0.06f), new Vector3(1f, 0.90f, 0.26f), new Vector3(1f, 1f, 0.84f) };
        internal static readonly Vector3[] God = { new Vector3(0.78f, 0.03f, 0.04f), new Vector3(1f, 0.20f, 0.12f), new Vector3(1f, 0.74f, 0.55f) };
        internal static readonly Vector3[] Blue = { new Vector3(0f, 0.54f, 0.95f), new Vector3(0.24f, 0.87f, 1f), new Vector3(0.90f, 1f, 1f) };
        internal static readonly Vector3[] Evolved = { new Vector3(0.10f, 0.10f, 0.78f), new Vector3(0.30f, 0.38f, 1f), new Vector3(0.88f, 0.92f, 1f) };
        internal static readonly Vector3[] Fourth = { new Vector3(1f, 0.70f, 0f), new Vector3(1f, 0.93f, 0.18f), new Vector3(1f, 1f, 0.86f) };
        internal static readonly Vector3[] Ego = { new Vector3(0.42f, 0.05f, 0.85f), new Vector3(0.80f, 0.28f, 1f), new Vector3(1f, 0.86f, 1f) };
        internal static readonly Vector3[] Destroyer = { new Vector3(0.32f, 0.02f, 0.62f), new Vector3(0.64f, 0.18f, 0.98f), new Vector3(0.98f, 0.80f, 1f) };

        internal static Vector3[] Mixed(Vector3[] a, Vector3[] b, float u) { return new Vector3[] { a[0].Lerp(b[0], u), a[1].Lerp(b[1], u), a[2].Lerp(b[2], u) }; }

        // ------------------------------------------------------------ the outline round a picture
        internal struct Fit
        {
            internal float X, Foot, Wide, High, Out;   // the outline's bottom middle, from the sprite's own spot, and its size

            internal static float To(float a, float b, float up, float down) { return a + (b - a) * (b > a ? up : down); }
        }

        private static Dictionary<string, float[]> s_poses;

        private static Dictionary<string, float[]> Poses()
        {
            if (s_poses != null) { return s_poses; }
            Dictionary<string, float[]> all = new Dictionary<string, float[]>();
            foreach (string row in (VegetaKiAuraPoses.All + VegetaMod.VegetaCode.Monsters.FriezaForce.DodoriaStage.Outlines).Split(';'))
            {
                string[] p = row.Split(' ');
                if (p.Length != 6) { continue; }
                float[] v = new float[5];
                for (int i = 0; i < 5; i++) { v[i] = int.Parse(p[i + 1], CultureInfo.InvariantCulture) * (i == 2 || i == 3 ? 0.001f : 0.1f); }
                all[p[0].Replace("~", "vegeta_combat_model")] = v;
            }
            return s_poses = all;
        }

        // units per picture pixel: his size in the fight the numbers were taken at
        private static float Unit(string path)
        {
            return path.Contains("/Cell/") ? 0.273f : path.Contains("/Android19/") ? 0.3516f : path.Contains("/Dodoria/") ? 0.2057f : 0.176f;
        }

        // the outline for the picture <s> shows; false: a picture without one
        internal static bool Of(Sprite2D s, out Fit fit, out float unit)
        {
            fit = new Fit(); unit = 0.176f;
            Texture2D tex = s == null || !GodotObject.IsInstanceValid(s) ? null : s.Texture;
            string path = tex == null ? null : tex.ResourcePath;
            if (string.IsNullOrEmpty(path)) { return false; }
            unit = Unit(path);
            float[] v;
            string name = path.Substring(path.LastIndexOf('/') + 1).Replace(".png", "");
            if (path.Contains("/Dodoria/")) { name = name.Replace("_scouter", ""); }
            if (!Poses().TryGetValue(name, out v)) { return false; }
            Vector2 mid = s.GetRect().GetCenter() * unit;
            fit.X = mid.X + (s.FlipH ? -v[0] : v[0]); fit.Foot = mid.Y + v[1]; fit.Wide = v[2]; fit.High = v[3]; fit.Out = v[4];
            return true;
        }

        // the outline follows his poses: quick to grow, slower to shrink
        internal sealed class Follower
        {
            private Fit _now;
            private bool _any;
            private ulong _last;

            internal Fit Step(Fit goal, bool known)
            {
                ulong ms = Time.GetTicksMsec();
                float step = Mathf.Min((ms - _last) / 1000f, 0.1f);
                bool fresh = !_any || ms - _last > 400uL;
                _last = ms;
                if (!known) { if (_any) { return _now; } }
                if (fresh) { _now = goal; _any = known; return _now; }
                float up = 1f - Mathf.Exp(-26f * step), down = 1f - Mathf.Exp(-9f * step);
                _now.X = Fit.To(_now.X, goal.X, up, up); _now.Foot = Fit.To(_now.Foot, goal.Foot, up, down);
                _now.Wide = Fit.To(_now.Wide, goal.Wide, up, down); _now.High = Fit.To(_now.High, goal.High, up, down); _now.Out = Fit.To(_now.Out, goal.Out, up, down);
                return _now;
            }
        }

        // ------------------------------------------------------------ the numbers for a strength
        private static readonly float[] Steps = { 1f, 3f, 5f, 7f, 8.5f, 10f };

        private static float At(float k, float a, float b, float c, float d, float e, float f)
        {
            float[] v = { a, b, c, d, e, f };
            if (k <= Steps[0]) { return a; }
            for (int i = 1; i < 6; i++) { if (k <= Steps[i]) { return Mathf.Lerp(v[i - 1], v[i], (k - Steps[i - 1]) / (Steps[i] - Steps[i - 1])); } }
            return f;
        }

        // how far the outline is pushed out
        internal static float Grow(float k, float flare) { return At(k, -4f, 0f, 5f, 11f, 17f, 24f) + 12f * flare; }

        // everything the shader needs. <k> his strength 0..10, <flare> 0 at rest .. 1 as he powers up, <solid> 1, more for bright places; gives back the square it fills, from the outline's bottom middle
        internal static Rect2 Send(ShaderMaterial m, Fit f, float k, float flare, float solid, float t, float fade, Vector3[] c, Sprite2D him, float unit, bool front, float beyond = 0f, float[] outline = null)
        {
            if (outline == null) { outline = VegetaKiAuraPoses.Outline; }
            k = Mathf.Clamp(k, 0f, Most);
            float z = Mathf.Min(1f, k), grow = Grow(k, flare), spike = At(k, 17f, 24f, 33f, 46f, 58f, 72f) * (1f + 0.22f * flare);
            grow = Mathf.Lerp(grow, 33f, beyond); spike = Mathf.Lerp(spike, 108f, beyond);
            int n = outline.Length / 2;
            Vector3[] pt = new Vector3[n];
            float all = 0f, wide = 0f;
            for (int i = 0; i < n; i++)
            {
                pt[i] = new Vector3(outline[2 * i] * f.Wide, outline[2 * i + 1] * f.High, 0f);
                if (i > 0) { all += new Vector2(pt[i].X - pt[i - 1].X, pt[i].Y - pt[i - 1].Y).Length(); }
                pt[i].Z = all; wide = Mathf.Max(wide, pt[i].X);
            }
            for (int i = 0; i < n; i++) { pt[i].Z /= Mathf.Max(all, 1f); }
            float reach = Mathf.Max(0f, f.Out + grow) + spike * 1.15f + 70f;
            Rect2 r = front ? new Rect2(-wide - reach, -44f, 2f * (wide + reach), 44f + reach) : new Rect2(-wide - reach, -pt[n - 1].Y - reach, 2f * (wide + reach), pt[n - 1].Y + 2f * reach);
            m.SetShaderParameter("t", t); m.SetShaderParameter("fade", fade); m.SetShaderParameter("view", new Vector4(r.Position.X, r.Position.Y, r.Size.X, r.Size.Y));
            m.SetShaderParameter("pt", pt); m.SetShaderParameter("per", all); m.SetShaderParameter("half_w", wide); m.SetShaderParameter("out_e", f.Out);
            m.SetShaderParameter("big", k <= 4f ? 0.45f * Mathf.Max(k - 1f, 0f) / 3f : 0.45f + 0.55f * (k - 4f) / 6f);
            m.SetShaderParameter("pa", new Vector4(grow, spike, Mathf.Lerp(At(k, 15f, 21f, 28f, 36f, 44f, 54f) * (1f + 0.15f * flare), 70f, beyond), Mathf.Lerp(Mathf.Min(0.95f, At(k, 0.52f, 0.58f, 0.64f, 0.70f, 0.75f, 0.80f) * solid) * z, 0.95f, beyond)));
            m.SetShaderParameter("pb", new Vector4(At(k, 0.70f, 0.80f, 0.88f, 0.95f, 1f, 1f) * z, Mathf.Lerp(Mathf.Min(1f, At(k, 0.05f, 0.16f, 0.32f, 0.50f, 0.68f, 0.90f) + 0.12f * flare), 1.45f, beyond), Mathf.Lerp(At(k, 0.16f, 0.22f, 0.30f, 0.42f, 0.54f, 0.70f) * z * (1f + 0.25f * flare), 1f, beyond), Mathf.Lerp(At(k, 0.01f, 0.015f, 0.02f, 0.03f, 0.045f, 0.06f) * z, 0.13f, beyond)));
            bool seen = him != null && GodotObject.IsInstanceValid(him) && him.Texture != null;
            m.SetShaderParameter("pc", new Vector4(seen ? Mathf.Lerp(At(k, 0.18f, 0.26f, 0.36f, 0.50f, 0.62f, 0.78f) * z, 1f, beyond) : 0f, At(k, 0f, 0f, 3f, 8f, 14f, 20f), -13f, 0f));
            m.SetShaderParameter("c0", c[0]); m.SetShaderParameter("c1", c[1]); m.SetShaderParameter("c2", c[2]);
            if (seen && !front)
            {
                Rect2 q = him.GetRect();
                Vector2 mid = q.GetCenter() * unit;
                m.SetShaderParameter("body", him.Texture); m.SetShaderParameter("pic", new Vector4(mid.X - f.X, mid.Y - f.Foot, q.Size.X * unit * (him.FlipH ? -1f : 1f), q.Size.Y * unit));
            }
            return r;
        }

        // where that square lies on the screen, for a node drawn with a 4 x 4 picture
        internal static Transform2D Place(Transform2D his, float unit, Fit f, Rect2 r)
        {
            Vector2 mid = new Vector2(f.X, f.Foot) + r.GetCenter();
            return his * new Transform2D(new Vector2(r.Size.X / (4f * unit), 0f), new Vector2(0f, r.Size.Y / (4f * unit)), mid / unit);
        }

        // ------------------------------------------------------------ moves that show his pose on a copy of his sprite: the aura goes round the copy
        private static readonly Dictionary<ulong, Sprite2D> s_copies = new Dictionary<ulong, Sprite2D>();

        internal static void Worn(Sprite2D real, Sprite2D copy)
        {
            if (real == null || copy == null || !GodotObject.IsInstanceValid(real)) { return; }
            s_copies[real.GetInstanceId()] = copy;
        }

        internal static void Forget() { s_copies.Clear(); }

        internal static Sprite2D Shown(Sprite2D real)
        {
            Sprite2D copy;
            ulong id = real.GetInstanceId();
            if (!s_copies.TryGetValue(id, out copy)) { return real; }
            if (copy == null || !GodotObject.IsInstanceValid(copy) || copy.IsQueuedForDeletion() || !copy.IsInsideTree()) { s_copies.Remove(id); return real; }
            return copy.Visible && copy.Texture != null && real.Modulate.A < 0.5f ? copy : real;
        }

        // ------------------------------------------------------------ the aura one of them wears
        internal sealed class Figure
        {
            private readonly Sprite2D _back, _front;
            private readonly ShaderMaterial _b, _f;
            private readonly Follower _fit = new Follower();
            private float _k, _time;
            private readonly VegetaKiExtras _extras;        // stones, wind, swirl and sound; null in the transformation scenes
            internal bool Mine;                             // this player's own Vegeta: only his aura is heard
            internal bool Bare;                             // no stones, wind or sound from this one: while he is fused the fusion's aura has them (else its whirlwind was drawn twice)
            internal MegaCrit.Sts2.Core.Entities.Creatures.Creature Who;   // whose it is: in co-op it is thinner over the teammates behind him
            internal MegaCrit.Sts2.Core.Entities.Creatures.Creature Dark;  // whose Black Star Dragon Balls burn in it; null: nobody's (the fusions)
            private float _evil;                            // 0 none .. 1 all seven, eased
            private Texture2D _far;                         // how far every spot is from his body: only the evil fire of the regular aura asks
            private readonly VegetaAuraMates _mates = new VegetaAuraMates();
            private readonly VegetaGodKiAura.Layers _god;   // God, Blue, Blue Evolved and Ultra Ego have their own (VegetaGodKiAura)

            internal Figure(Node parent, bool extras = true)
            {
                _b = Paint(VegetaKiAuraShader.Back, ref s_back); _f = Paint(VegetaKiAuraShader.Front, ref s_front);
                _back = VegetaChargeOrb.Make("KiAuraBack", _b); _back.ZIndex = 0;
                _front = VegetaChargeOrb.Make("KiAuraFront", _f); _front.ZIndex = 1;
                parent.AddChild(_back, false, Node.InternalMode.Disabled); parent.AddChild(_front, false, Node.InternalMode.Disabled);
                _god = new VegetaGodKiAura.Layers(parent, _back);
                if (extras) { _extras = new VegetaKiExtras(parent); }
            }

            // <ki>: how much he has; <burst>: 0..1 while he powers up
            internal void Frame(Sprite2D model, float step, float ki, float burst, float alpha, Vector3[] c, float[] god = null)
            {
                if (!GodotObject.IsInstanceValid(_back) || !GodotObject.IsInstanceValid(_front)) { return; }
                ki = Mathf.Clamp(ki, 0f, Most);
                _k += (ki - _k) * (1f - Mathf.Exp(-6f * step));
                if (Mathf.Abs(ki - _k) < 0.02f) { _k = ki; }
                _time += step * (1f + 0.35f * burst);
                if (_time >= 3600f) { _time -= 3600f; }
                float k = Mathf.Max(_k, Mathf.Lerp(_k, Most, burst));
                float goalEvil = Dark == null ? 0f : VegetaEvilAura.Of(Dark);
                _evil += (goalEvil - _evil) * (1f - Mathf.Exp(-3.5f * step));
                if (Mathf.Abs(goalEvil - _evil) < 0.004f) { _evil = goalEvil; }
                Sprite2D him = Shown(model);
                Fit goal; float unit;
                bool known = Of(him, out goal, out unit);
                if (!known) { goal.Foot = 193f; goal.Wide = 0.9f; goal.High = 1.15f; goal.Out = 12f; unit = 0.176f; }
                bool on = k > 0.03f && alpha > 0.01f && him.Texture != null;
                float plain = alpha * (1f - VegetaGodKiAura.Share(god));   // what the regular aura has left
                Fit f = _fit.Step(goal, known);
                if (_extras != null) { _extras.Frame(him, f, unit, Bare ? 0f : _k, _time, step, Bare ? 0f : alpha, c, Mine); }
                _back.Visible = _front.Visible = on && plain > 0.004f;
                if (!on) { _god.Hide(); return; }
                _mates.Look(Who, him, f, unit, step);
                float evil = _evil * Mathf.Min(1f, k);          // it goes with the last of his Ki
                _god.Frame(him, f, unit, k, 0.9f * burst, _time, alpha, god, _mates, evil);
                if (plain <= 0.004f) { return; }
                Rect2 a = Send(_b, f, k, 0.9f * burst, 1f, _time, plain, c, him, unit, false), own = a, b = Send(_f, f, k, 0.9f * burst, 1f, _time, plain, c, him, unit, true);
                if (evil > 0f) { _far = VegetaEvilAura.Map(him.Texture, unit) ?? _far; }
                if (evil > 0f && _far != null)
                {
                    a = VegetaEvilAura.Room(a, evil);
                    _b.SetShaderParameter("view", new Vector4(a.Position.X, a.Position.Y, a.Size.X, a.Size.Y)); _b.SetShaderParameter("far", _far);
                }
                VegetaEvilAura.Feed(_b, _time, _far == null ? 0f : evil, 0, VegetaKiAuraPoses.Outline[24] * f.Wide, VegetaKiAuraPoses.Outline[59] * f.High, Grow(k, 0.9f * burst), own); _f.SetShaderParameter("evil", _far == null ? 0f : evil);
                _mates.Send(_b, _far == null ? 0f : evil);
                _back.GlobalTransform = Place(him.GlobalTransform, unit, f, a); _front.GlobalTransform = Place(him.GlobalTransform, unit, f, b);
            }
        }

        private static Shader s_back, s_front;

        internal static ShaderMaterial PaintBack() { return Paint(VegetaKiAuraShader.Back, ref s_back); }
        internal static ShaderMaterial PaintFront() { return Paint(VegetaKiAuraShader.Front, ref s_front); }

        private static ShaderMaterial Paint(string code, ref Shader made)
        {
            if (made == null || !GodotObject.IsInstanceValid(made)) { made = new Shader(); made.Code = code; }
            ShaderMaterial m = new ShaderMaterial(); m.Shader = made;
            return m;
        }

        // the Ki he has right now (the game's Stars)
        internal static float KiOf(MegaCrit.Sts2.Core.Entities.Creatures.Creature c)
        {
            if (MegaCrit.Sts2.Core.Combat.CombatManager.Instance == null || !MegaCrit.Sts2.Core.Combat.CombatManager.Instance.IsInProgress) { return 0f; }
            return c == null || c.Player == null || c.Player.PlayerCombatState == null ? 0f : Mathf.Max(0, c.Player.PlayerCombatState.Stars);
        }
    }
}
