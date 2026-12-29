using System;
using System.Collections.Generic;
using Godot;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Vfx.Utilities;

namespace VegetaMod.VegetaCode.Presentation
{
    internal static class VegetaKiGogetaFx
    {
        internal static readonly Vector3[] Blue = { new Vector3(0.16f, 0.52f, 1f), new Vector3(0.72f, 0.92f, 1f) };
        internal static readonly Vector3[] BlueAura = VegetaKiBuffs.Five(0.05f, 0.40f, 0.95f, 0.32f, 0.78f, 1f, 0.92f, 1f, 1f, 0.12f, 0.60f, 1f, 0.1f, 0.14f, 0f);
        private static readonly Vector3[] Violet = { new Vector3(0.52f, 0.14f, 0.95f), new Vector3(0.88f, 0.66f, 1f) };
        private static readonly Vector3[] Red = { new Vector3(1f, 0.16f, 0.08f), new Vector3(1f, 0.70f, 0.50f) };
        private static readonly Vector3[] Wind = { new Vector3(0.8f, 0.8f, 0.8f), Vector3.One };

        private static float Win(float t, float a, float b) { return VegetaKiPen.Win(t, a, b); }
        private static float Out(float x) { return VegetaKiPen.Out(x); }
        private static float In(float x) { x = Mathf.Clamp(x, 0f, 1f); return x * x; }
        private static float Bump(float t, float a, float b) { return Mathf.Sin(Win(t, a, b) * Mathf.Pi); }
        private static float Rnd(float a, float b) { return VegetaKiPen.Rnd(a, b); }
        private static float Frac(float x) { return x - Mathf.Floor(x); }
        private static float Way(float r, float side) { return side > 0f ? r : Mathf.Pi - r; }

        // time stands still for <hold> seconds when a heavy blow lands
        private static float Held(float u, float at, float hold) { return u < at ? u : u < at + hold ? at : u - hold; }

        // a scene with a second layer under him; both go into the move's list
        private static VegetaKiScene Two(Node layer, Sprite2D model, float seconds, List<Node2D> parts, int under, int over, Action<VegetaKiScene, VegetaKiPen, float> frame)
        {
            if (layer == null || !GodotObject.IsInstanceValid(layer)) { return null; }
            VegetaKiPen low = new VegetaKiPen(layer, "VegetaKiGogetaBack", under);
            VegetaKiScene s = VegetaKiScene.Run(layer, model, 0f, seconds, false, delegate (VegetaKiScene q, float t)
            {
                low.G = q.G; low.Begin();
                frame(q, low, t);
                low.End();
            }, over);
            if (s == null) { low.Free(); return null; }
            s.After = low.Free;
            if (parts != null) { parts.Add(low.Root); parts.Add(s.Front.Root); }
            return s;
        }

        // the trail of a kick: a blade of ki that follows the foot, then burns out from its tail
        internal static void Kick(VegetaKiPen p, Vector3[] way, float t, float g, float u, Vector3[] c, float seed)
        {
            if (g <= 0f || u >= 1f) { return; }
            p.Blade(way, t, Mathf.Max(g, 0.05f), Win(u, 0.05f, 0.95f) * 0.9f, 1f - Win(u, 0.55f, 1f), seed, 1f, c, c[0] * new Vector3(0.92f, 0.62f, 0.90f));
        }

        internal static Vector3[] Curve(Vector2 at, float r, float a0, float a1, float w, float side, float g, int n = 9)
        {
            Vector3[] q = new Vector3[n];
            for (int i = 0; i < n; i++)
            {
                float k = i / (float)(n - 1), an = a0 + (a1 - a0) * k;
                q[i] = new Vector3(at.X + Mathf.Cos(an) * r * side * g, at.Y + Mathf.Sin(an) * r * g, Mathf.Max(w * Mathf.Pow(Mathf.Sin((0.08f + 0.84f * k) * Mathf.Pi), 0.8f), 1f));
            }
            return q;
        }

        private static void Blow(VegetaKiPen p, Vector2 at, float u, float s, float r, int seed, bool big = false, Vector2 floor = default(Vector2))
        {
            if (u < 0f) { return; }
            if (big) { p.Air(at + VegetaKiPen.Dir(r) * (20f * p.G), u - 0.02f, 0.20f, 140f * s, r, 200f * s); }
            p.Lines(at, u, big ? 0.24f : 0.18f, 92f * s, r, big ? 18 : 13, seed, 7f * s);
            p.Slam(at, 92f * s, u, big ? 0.20f : 0.14f, r, seed + 3f, big ? 1.9f : 1.6f);
            if (big) { p.Chips(floor, u, 14, 260f, 760f, seed + 5, 9.5f); }
        }

        // ------------------------------------------------------------ How Long Do You Think You Can Keep Up With Me?
        // <now>: 0 = the middle of his moving picture, 1 = where the enemy he kicked away is
        internal static void KeepUp(Node layer, Sprite2D model, NCreature foeNode, float length, float side, Vector2 mid, Vector2 foot, Vector2 body, Vector2 head, Vector2 chest, Vector2 air, Vector2 mountain, Vector2[] now, List<Node2D> parts)
        {
            Vector2 floor = VegetaKiScene.Floor(foeNode);
            Vector3[] gold = VegetaKiMoves.Gold;
            Two(layer, model, length, parts, 29, 33, delegate (VegetaKiScene s, VegetaKiPen low, float t)
            {
                VegetaKiPen p = s.Front;
                float g = s.G, x = side * g, h1 = t - 0.46f, h2 = t - 0.60f, v2 = Held(h2, 0.03f, 0.04f);
                s.Move(foeNode, new Vector2(side * (h2 < 0f ? VegetaKiScene.Knock(h1, 8f) : VegetaKiScene.Knock(v2, 40f)), 0f));
                s.Squash(foeNode, h2 >= 0f ? 0.1f * (1f - Win(v2, 0.05f, 0.2f)) : h1 >= 0f ? 0.20f * (1f - Win(h1, 0.02f, 0.12f)) : 0f);
                if (h2 >= 0f) { low.Smoke(floor, v2 - 0.01f, 0.5f, 190f, 110f, 3f); }
                float lv = Bump(t, 0f, 0.24f);
                if (t < 0.24f) { low.Aura(foot + (now[0] - mid), t, Mathf.Sqrt(Mathf.Max(lv, 0f)), 0.7f * lv, false, 1.15f, 1f, VegetaKiBuffs.GoldAura); }
                float fp = Win(t, 0.60f, 0.82f);
                if (t >= 0.60f && t < 0.83f)
                {
                    Vector2 away = (mountain - body).Normalized();
                    low.Streaks(Wind);
                    for (int i = 0; i < 6; i++)
                    {
                        Vector2 at = now[1] + new Vector2(0f, (i / 6f - 0.5f) * 140f * (1f - 0.7f * fp) * g);
                        low.Streak(at - away * ((240f + 120f * Frac(i / 6f * 5.3f)) * g), at, 3f, 0.8f * (1f - fp * 0.6f));
                    }
                    low.Done();
                }
                float g1 = Out(Win(t, 0.38f, 0.47f)), g2 = Out(Win(t, 0.52f, 0.61f));
                if (t >= 0.52f && t < 0.86f) { Kick(low, Curve(chest + new Vector2(-20f * x, 190f * g), 226f, -2.5f, -0.62f, 25f, side, g), t, g2, Win(t, 0.64f, 0.86f), gold, 4f); }
                if (t >= 0.38f && t < 0.70f)
                {
                    Vector2 from = air + new Vector2(40f * x, 20f * g), to = head + new Vector2(-12f * x, 0f);
                    Vector3[] q = new Vector3[7];
                    for (int i = 0; i < 7; i++) { float k = i / 6f; Vector2 v = from.Lerp(to, k); q[i] = new Vector3(v.X, v.Y - 26f * Mathf.Sin(k * Mathf.Pi) * g, 4f + 31f * Mathf.Pow(k, 1.3f)); }
                    Kick(p, q, t, g1, Win(t, 0.47f, 0.70f), gold, 2f);
                }
                if (h2 < 0f || h1 < 0.14f) { Blow(p, head + new Vector2(-10f * x, 6f * g), h1, 0.72f, Way(0.80f, side), 31); }
                if (h2 >= 0f) { Blow(p, chest, v2, 1.05f, Way(0.02f, side), 41, true, floor); }
                p.Star(now[0] + new Vector2(28f * x, -82f * g), 64f, t - 1.16f, 0.30f, VegetaKiPen.Warm, 0.3f);
            });
        }

        // ------------------------------------------------------------ Rising Vortex
        internal static void RisingVortex(Node layer, Sprite2D model, NCreature foeNode, float length, float side, Vector2 close, Vector2 body, Vector2 head, Vector2 chest, float foeH, Vector2[] now, List<Node2D> parts)
        {
            Vector2 floor = VegetaKiScene.Floor(foeNode);
            Vector3[] gold = VegetaKiMoves.Gold;
            Two(layer, model, length + 0.25f, parts, 29, 33, delegate (VegetaKiScene s, VegetaKiPen low, float t)
            {
                VegetaKiPen p = s.Front;
                float g = s.G, x = side * g, h0 = t - 0.25f, h1 = t - 0.55f, h2 = t - 0.82f, v3 = Held(h2, 0.03f, 0.05f);
                float hop = h0 < 0f || h0 >= 0.30f ? 0f : 4f * (h0 / 0.30f) * (1f - h0 / 0.30f);
                s.Move(foeNode, new Vector2(h2 < 0f ? side * VegetaKiScene.Knock(h1, 30f) : 0f, -34f * hop));
                s.Squash(foeNode, h2 >= 0f ? 0.34f * (1f - Win(v3, 0.06f, 0.40f)) : h1 >= 0f ? 0.12f * (1f - Win(h1, 0.02f, 0.15f)) : 0f);
                if (h2 >= 0f) { low.Smoke(floor, v3 - 0.01f, 0.62f, 260f, 150f, 6f); }
                float wl = Bump(t, 0.60f, 0.82f), we = Win(t, 0.62f, 0.80f);
                if (wl > 0f)   // the whirl: rings of ki racing round him, the far half behind him
                {
                    for (int i = 0; i < 3; i++)
                    {
                        Vector2 at = now[0] + new Vector2(0f, (180f - 70f - 62f * i) * g);
                        float rx = 96f + 16f * i - 10f * we, al = Mathf.Pow(wl, 0.6f);
                        low.Ring(at, rx, 20f, t * 2.2f + i * 3f, al, gold, 1.5f);
                        p.Ring(at, rx, 20f, t * 2.2f + i * 3f, al, gold, 1.5f, true);
                    }
                }
                if (t >= 0.36f && t < 0.54f) { Kick(p, Curve(close + new Vector2(140f * x, -20f * g), 126f, -1.9f, 1.4f, 20f, -side, g), t, Out(Win(t, 0.36f, 0.46f)), Win(t, 0.46f, 0.54f), Red, 7f); }
                if (t >= 0.19f && t < 0.59f) { Kick(p, Curve(head + new Vector2(-60f * x, 80f * g), 124f, 2.6f, 4.9f, 26f, side, g), t, Out(Win(t, 0.19f, 0.27f)), Win(t, 0.29f, 0.49f), gold, 10f); Blow(p, head + new Vector2(-20f * x, 0f), h0, 0.78f, Way(-1.25f, side), 50); }
                if (t >= 0.49f && t < 0.89f) { Kick(p, Curve(chest + new Vector2(-120f * x, 0f), 80f, -0.9f, 0.9f, 20f, side, g), t, Out(Win(t, 0.49f, 0.57f)), Win(t, 0.59f, 0.75f), gold, 11f); Blow(p, chest + new Vector2(-16f * x, 0f), h1, 0.82f, Way(0.03f, side), 59); }
                if (t >= 0.76f)
                {
                    Kick(p, Curve(body + new Vector2(-80f * x, -120f * g), 206f, -1.3f, 1.25f, 36.7f, side, g), t, Out(Win(t, 0.76f, 0.84f)), Win(t, 0.86f, 1.12f), gold, 12f);
                    if (h2 >= 0f)
                    {
                        float e = Out(v3 / 0.4f);
                        p.Ring(floor + new Vector2(0f, 2f * g), 60f + 230f * e, 16f + 52f * e, t, 1f - Win(v3, 0.16f, 0.42f), VegetaKiPen.Warm, 1.3f * (1f - 0.8f * Win(v3, 0.08f, 0.4f)));
                        Blow(p, body + new Vector2(0f, foeH * 0.1f), v3, 1.10f, Way(1.45f, side), 70, true, floor);
                    }
                }
            });
        }

        // ------------------------------------------------------------ Punisher Drive
        // he lights up violet as he fades and shoots off to the enemy
        internal static void DriveOff(Node layer, Sprite2D model, Vector2 home, Vector2 body)
        {
            VegetaKiScene.Run(layer, model, 0f, 0.18f, false, delegate (VegetaKiScene s, float t)
            {
                VegetaKiPen p = s.Front;
                float al = 1f - Win(t, 0f, 0.10f);
                if (s.HimThere && al > 0.01f) { p.Body(s.Him, s.Mid, Vector2.One, al * Win(t, 0f, 0.05f), Violet, Win(t, 0f, 0.10f) * 0.8f); }
                Vector2 a = home + new Vector2(0f, 20f * s.G), b = body + new Vector2(0f, 20f * s.G), d = b - a;
                float e = Out(Win(t, 0f, 0.08f)), q = Win(t, 0.04f, 0.17f);
                p.Streaks(Violet);
                for (int i = 0; i < 9; i++)
                {
                    float o = (Rnd(i, 2) - 0.5f) * 130f * (1f - 0.6f * e) * s.G;
                    p.Streak(a + d * q * new Vector2(0.6f + 0.4f * Rnd(i, 3), 1f) + new Vector2(0f, o), a + d * e * new Vector2(0.75f + 0.25f * Rnd(i, 1), 1f) + new Vector2(0f, o * 0.5f), 1.5f + 2.4f * Rnd(i, 4), 1f - Win(t, 0.09f, 0.17f));
                }
                p.Done();
            }, 40);
        }

        // one strike of his shadows. <pics>: the lead one winding up, landing, the two behind it; <side> -1: from the player's side
        internal static void DriveStrike(Node layer, Sprite2D model, NCreature foeNode, Texture2D windup, Texture2D jab, Texture2D coil, Vector2 contact, float side, float angleA, float angleB, int i, bool last)
        {
            if (model == null || !GodotObject.IsInstanceValid(model) || model.Texture == null) { return; }
            Vector2 gs = model.GlobalScale, scale = new Vector2(Mathf.Abs(gs.X), Mathf.Abs(gs.Y)) * 0.92f;
            float reach = side * model.Texture.GetWidth() * scale.X * 0.16f;
            Sprite2D[] him = new Sprite2D[2];   // never shown themselves: the drawing takes the picture, its size and the way it faces from them
            for (int k = 0; k < 2; k++) { him[k] = new Sprite2D(); him[k].Texture = k == 0 ? windup : coil; him[k].Scale = scale; him[k].FlipH = side > 0f; him[k].Visible = false; layer.AddChild(him[k]); him[k].GlobalScale = scale; }
            float far = (i == 3 ? 36f : i == 0 ? 12f : 14f) * (i % 2 == 0 ? 1f : -1f);
            VegetaKiScene s0 = VegetaKiScene.Run(layer, null, VegetaKiScene.Unit(model), last ? 0.95f : 0.42f, false, delegate (VegetaKiScene s, float u)
            {
                VegetaKiPen p = s.Front;
                float g = s.G, e = Out(u / 0.08f), hit = u - 0.08f;
                s.Move(foeNode, new Vector2(VegetaKiScene.Knock(hit, Mathf.Abs(far)) * Mathf.Sign(far), 0f));
                for (int j = 2; j >= 0; j--)
                {
                    float f = (1f - Win(u, 0.08f, 0.26f)) * 0.85f * (1f - 0.38f * j);
                    Sprite2D pic = him[j == 0 ? 0 : 1];
                    if (f <= 0.02f || !GodotObject.IsInstanceValid(pic)) { continue; }
                    if (j == 0) { pic.Texture = u >= 0.048f ? jab : windup; }
                    Vector2 at = contact + new Vector2(reach + side * 110f * (1f - (1f - 0.35f * j) * e) * g, 0f);
                    p.Halo(pic, at, Vector2.One, 6f, (j == 0 ? 1.15f : 0.6f) * f, Violet);
                    p.Body(pic, at, Vector2.One, Mathf.Min(1f, f * 1.12f), Violet, 0f, 0f, 1f);
                }
                for (int f = 0; f < 2; f++)   // the two punches
                {
                    float v = u - 0.012f - f * 0.028f, an = Mathf.DegToRad(f == 0 ? angleA : angleB) * -side;
                    if (v < 0f) { continue; }
                    Vector2 d = new Vector2(-side * Mathf.Cos(an), -side * Mathf.Sin(an)), to = contact + new Vector2(0f, (f - 0.5f) * 28f * g);
                    Vector3[] q = new Vector3[6];
                    for (int k = 0; k < 6; k++) { float w = k / 5f; Vector2 at = to - d * ((250f - 262f * w) * g); q[k] = new Vector3(at.X, at.Y + (f == 1 ? 10f : -10f) * Mathf.Sin(w * Mathf.Pi) * g, 2f + 15f * Mathf.Pow(w, 1.2f)); }
                    Kick(p, q, u + i * 0.17f, Out(v / 0.06f), Win(v, 0.07f, 0.24f), Violet, i * 3f + f);
                }
                if (hit >= 0f)
                {
                    if (s.Once(0)) { VegetaKiScene.Shake(last ? ShakeStrength.Strong : ShakeStrength.Weak); }
                    float r = (side < 0f ? 0.05f : Mathf.Pi - 0.05f) + Mathf.DegToRad(angleA) * 0.6f * -side;
                    Blow(p, contact + new Vector2(-side * 22f, -12f) * g, hit, last ? 1.05f : 0.66f, r, 80 + i * 7, last, VegetaKiScene.Floor(foeNode));
                }
            }, 43);
            Action clean = delegate { foreach (Sprite2D n in him) { if (GodotObject.IsInstanceValid(n)) { n.QueueFree(); } } };
            if (s0 == null) { clean(); } else { s0.After = clean; }
        }

        // ------------------------------------------------------------ Meteor Explosion: his aura, the three punches, the kick
        internal static void Meteor(Node layer, Sprite2D model, NCreature foeNode, float side, Vector2 mid, Vector2 foot, Vector2 head, Vector2 chest, Vector2[] now, List<Node2D> parts)
        {
            Vector2 floor = VegetaKiScene.Floor(foeNode);
            Two(layer, model, 1.55f, parts, 29, 32, delegate (VegetaKiScene s, VegetaKiPen low, float t)
            {
                VegetaKiPen p = s.Front;
                float g = s.G, x = side * g, uk = t - 0.80f, lv = Bump(t, 0f, 0.30f), back = 0f, flat = 0f;
                float hop = uk < 0f || uk >= 0.34f ? 0f : 4f * (uk / 0.34f) * (1f - uk / 0.34f);
                for (int i = 0; i < 3 && uk < 0f; i++)
                {
                    float v = t - 0.45f - 0.10f * i;
                    if (v < 0f) { continue; }
                    if (i == 2 || t < 0.65f) { back += VegetaKiScene.Knock(v, i == 0 ? 10f : i == 1 ? 12f : 30f); }
                    flat = Mathf.Max(flat, 0.12f * (1f - Win(v, 0.02f, 0.09f)));
                }
                s.Move(foeNode, new Vector2(side * back, -40f * hop)); s.Squash(foeNode, flat);
                if (t < 0.30f)
                {
                    Vector2 at = foot + (now[0] - mid);
                    low.Aura(at, t, Mathf.Sqrt(Mathf.Max(lv, 0f)), 0.9f * lv, false, 1.2f, 1.05f, BlueAura);
                    p.Aura(at, t, Mathf.Sqrt(Mathf.Max(lv, 0f)) * 0.7f, 0f, true, 1.2f, 1.05f, BlueAura);
                }
                for (int i = 0; i < 3; i++)
                {
                    float u = t - 0.45f - 0.10f * i;
                    if (u < 0f || (t >= 0.72f && i < 2)) { continue; }
                    Vector2 at = chest + new Vector2(-28f * x, (-16f + 20f * i) * g);
                    if (i == 2)
                    {
                        float e = Out(u / 0.26f);
                        if (u < 0.24f) { p.Burst(at + new Vector2(10f * x, 0f), 86f * Out(u / 0.05f) * (1f - 0.6f * Win(u, 0.07f, 0.22f)), t, Blue, 1f - Win(u, 0.10f, 0.24f), 5f); }
                        p.Sparks(at, u, 0.32f, Blue, 18, 300f, 760f, 420f, 9);
                        if (u < 0.26f) { p.Ring(at, 40f + 110f * e, (40f + 110f * e) * 0.9f, t, 1f - Win(u, 0.10f, 0.26f), Blue, 1.2f * (1f - 0.8f * Win(u, 0.05f, 0.26f))); }
                    }
                    Blow(p, at, u, i == 0 ? 0.62f : i == 1 ? 0.66f : 0.95f, Way(i == 0 ? -0.12f : i == 1 ? 0.10f : 0.03f, side), 110 + i * 8, i == 2, floor);
                }
                if (t >= 0.72f && t < 1.04f)
                {
                    Kick(p, Curve(head + new Vector2(-60f * x, 80f * g), 118f, 2.6f, 4.9f, 25f, side, g), t, Out(Win(t, 0.72f, 0.81f)), Win(t, 0.83f, 1.04f), Blue, 13f);
                    Blow(p, head + new Vector2(-4f * x, 8f * g), uk, 0.86f, Way(-1.3f, side), 140);
                }
            });
        }

        // ------------------------------------------------------------ Limit Ultra Kamehameha: the rings on the floor while he charges, none once it fires
        // <q>: the move's own (stretched) time, <t> real time; 1.63 = he fires
        internal static void ChargeRings(VegetaKiPen p, Vector2 feet, float g, float q, float t)
        {
            p.G = g; p.Begin();
            float ch = Win(q, 0f, 1.58f), end = 1f - Win(q, 1.50f, 1.62f);
            if (ch > 0f && end > 0f)
            {
                int first = 0;
                for (int i = 1; i < 4; i++) { if (Frac(q * 1.6f + i * 0.25f) > Frac(q * 1.6f + first * 0.25f)) { first = i; } }
                for (int k = 0; k < 4; k++)   // the widest first
                {
                    int i = (first + 4 - k) % 4;
                    float ph = Frac(q * 1.6f + i * 0.25f), r = 256f * (0.4f + 3f * ph) * 0.95f;
                    float e = Mathf.Min(1f, ph / 0.10f) * Mathf.Min(1f, (1f - ph) / 0.18f) * Mathf.Min(1f, ch * 1.6f) * end;
                    p.Ring(feet - new Vector2(0f, 2f * g), r, r * 0.20f, t * 1.4f + i * 4f, e, Blue, 1.35f * Mathf.Pow(1f - ph, 0.9f) * (0.5f + 0.5f * ch) + 0.10f);
                }
                p.Streaks(Blue);
                for (int i = 0; i < 16; i++)
                {
                    float v = Frac(t / 0.55f + Rnd(i, 1)), an = Rnd(i, 2) * Mathf.Tau, r = 80f + 190f * Rnd(i, 3), z = Mathf.Sin(v * Mathf.Pi);
                    Vector2 at = feet + new Vector2(Mathf.Cos(an) * r, Mathf.Sin(an) * r * 0.22f - 2f - (20f + 120f * v)) * g;
                    p.Streak(at + new Vector2(0f, (16f + 26f * Rnd(i, 4)) * z * g), at, 1.6f + 1.8f * Rnd(i, 5), z * ch * end);
                }
                p.Done();
            }
            p.End();
        }

        // ------------------------------------------------------------ Stardust Breaker
        private static Vector3[] Hue(float h)
        {
            Color a = Color.FromHsv(Frac(h), 0.85f, 1f), b = Color.FromHsv(Frac(h), 0.30f, 1f);
            return new Vector3[] { new Vector3(a.R, a.G, a.B), new Vector3(b.R, b.G, b.B) };
        }

        private const float Spin = 0.55f;

        // strokes of every colour race in and round into the ball
        internal static void StardustGather(VegetaKiPen p, Vector2 hand, float g, float t)
        {
            p.G = g; p.Begin();
            p.Streaks(Hue(0f));
            for (int i = 0; i < 14; i++)
            {
                float q = i / 14f, z = (t - q * 0.34f) / 0.26f;
                if (z < 0f || z >= 1f) { continue; }
                float b = q * Mathf.Tau * 3f + z * 1.6f, r0 = 165f * (1f - Out(Mathf.Max(z - 0.16f, 0f))) * g, r1 = 165f * (1f - Out(z)) * g;
                p.Tint(Hue(q + t));
                p.Streak(hand + VegetaKiPen.Dir(b - 0.25f) * r0, hand + VegetaKiPen.Dir(b) * r1, 4.2f, Mathf.Sqrt(Mathf.Max(0f, Mathf.Sin(Mathf.Min(1f, z * 1.15f) * Mathf.Pi))));
            }
            p.Done();
            p.End();
        }

        // the tail behind the thrown ball; <u> 0..1 on its way
        internal static void StardustTail(VegetaKiPen p, Vector2 from, Vector2 at, float g, float u, float t)
        {
            p.G = g; p.Begin();
            if (u > 0.06f && u < 1f) { p.Comet(from, at, 60f, t, null, 6f, 1f, false, t * Spin + 0.1f); }
            p.End();
        }

        // it bursts on one enemy
        internal static void StardustBoom(Node layer, float g, NCreature foeNode, Vector2 at, float t0)
        {
            Vector2 floor = foeNode == null ? at + new Vector2(0f, 62f * g) : VegetaKiScene.Floor(foeNode);
            float side = 1f;
            VegetaKiScene.Run(layer, null, g, 0.75f, false, delegate (VegetaKiScene s, float e)
            {
                VegetaKiPen p = s.Front;
                float t = t0 + e, w = t * Spin;
                if (s.Once(0)) { VegetaKiScene.Shake(ShakeStrength.Strong, ShakeDuration.Normal); }
                s.Move(foeNode, new Vector2(side * VegetaKiScene.Knock(e, 34f), 0f));
                if (e < 0.30f) { p.Burst(at, 250f * Out(e / 0.06f) * (1f - 0.6f * Win(e, 0.08f, 0.28f)), t, null, 1f - Win(e, 0.12f, 0.30f), 5f, w + 0.2f); }   // behind the ball: its middle stays white
                if (e < 0.60f) { float r = 90f + 430f * Out(e / 0.55f); p.Ring(floor, r, r * 0.20f, t, 1f - Win(e, 0.25f, 0.60f), null, 1.5f * (1f - 0.7f * Win(e, 0.1f, 0.6f)), false, w); }
                if (e < 0.55f) { p.Ball(at, 210f * (0.45f + 0.55f * Out(e / 0.28f)) * Mathf.Max(1f - Mathf.Pow(Win(e, 0.20f, 0.56f), 0.8f), 0.02f), t, null, 0f, 1f, w); }
                if (e < 0.46f) { float r = 60f + 300f * Out(e / 0.42f); p.Ring(at, r, r, t, 1f - Win(e, 0.16f, 0.46f), null, 1.25f * (1f - 0.8f * Win(e, 0.08f, 0.46f)), false, w + 0.4f); }
                for (int k = 0; k < 6; k++) { p.Sparks(at, e - 0.01f * k, 0.55f, Hue(k / 6f), 7, 380f, 1150f, 520f, 20 + k, 7.5f, 0.07f); }
                if (e < 0.10f) { p.Flash(at, 0.85f * (1f - e / 0.10f)); }
            }, 47);
        }

        // he crushes the ball in his fist
        internal static void StardustCrush(Node layer, float g, Vector2 hand, float t0)
        {
            VegetaKiScene.Run(layer, null, g, 0.30f, false, delegate (VegetaKiScene s, float c)
            {
                VegetaKiPen p = s.Front;
                float t = t0 + c, r = 24f + 100f * Out(c / 0.25f);
                p.Burst(hand, 96f * Out(c / 0.05f) * (1f - 0.7f * Win(c, 0.08f, 0.26f)), t, null, 1f - Win(c, 0.12f, 0.28f), 3f, t * Spin);
                p.Ring(hand, r, r, t, 1f - Win(c, 0.10f, 0.28f), null, 1.2f * (1f - 0.75f * Win(c, 0.05f, 0.28f)), false, t * Spin + 0.3f);
            }, 48);
        }

        // ten shards of it fly to every enemy
        internal static void StardustScatter(Node layer, float g, Vector2 hand, List<Vector2> foes)
        {
            VegetaKiScene.Run(layer, null, g, 0.45f + 0.03f * foes.Count, false, delegate (VegetaKiScene s, float t)
            {
                VegetaKiPen p = s.Front;
                for (int f = 0; f < foes.Count; f++)
                {
                    Vector2 to = foes[f], d = (to - hand).Normalized(), m = new Vector2(-d.Y, d.X);
                    for (int pass = 0; pass < 2; pass++)
                    {
                        if (pass == 0) { p.Streaks(Hue(0f)); }
                        for (int j = 0; j < 10; j++)
                        {
                            float u = t - f * 0.03f - j * 0.012f, z = u / 0.18f;
                            if (u < 0f || z >= 1.35f) { continue; }
                            int n = j;
                            Func<float, Vector2> at = delegate (float k) { return hand + (to - hand) * Mathf.Pow(In(k), 0.8f) + m * ((n - 4.5f) * 36f * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(Mathf.Clamp(k, 0f, 1f) * Mathf.Pi)), 0.55f) * g); };
                            Vector2 tip = at(Mathf.Min(1f, z));
                            if (pass == 0) { p.Tint(Hue(j / 10f)); p.Streak(at(Mathf.Min(1f, z) - 0.42f), tip, 7.5f, 1f - Win(z, 1f, 1.35f)); }
                            else if (z < 1f) { p.Star(tip, 26f, 0.05f, 0.2f, Hue(j / 10f), z * 5f); }
                        }
                        if (pass == 0) { p.Done(); }
                    }
                }
            }, 46);
        }

        internal static void StardustPop(Node layer, float g, NCreature foeNode, Vector2 at)
        {
            VegetaKiScene.Run(layer, null, g, 0.45f, false, delegate (VegetaKiScene s, float e)
            {
                VegetaKiPen p = s.Front;
                float w = e * Spin;
                if (s.Once(0)) { VegetaKiScene.Shake(ShakeStrength.Medium); }
                s.Move(foeNode, new Vector2(VegetaKiScene.Knock(e, 24f), 0f));
                if (e < 0.26f) { p.Burst(at, 110f * Out(e / 0.05f) * (1f - 0.6f * Win(e, 0.07f, 0.24f)), e, null, 1f - Win(e, 0.12f, 0.25f), 8f, w + 0.3f); }
                p.Land(at, e, 1.25f, e, null, w);
                for (int k = 0; k < 5; k++) { p.Sparks(at, e, 0.40f, Hue(k / 5f), 8, 300f, 860f, 480f, 40 + k, 6.5f); }
            }, 47);
        }

        // ------------------------------------------------------------ Instant Transmission: the enemy's strike through the empty spot
        internal static void Swipe(VegetaKiPen p, Vector2 mid, float side, float g, float t)
        {
            p.G = g; p.Begin();
            if (t >= 0.38f && t < 0.60f)
            {
                Vector3[] q = new Vector3[9];
                for (int i = 0; i < 9; i++) { float k = i / 8f, an = Mathf.Pi + 1.9f - 3.3f * k; q[i] = new Vector3(mid.X + (140f + Mathf.Cos(an) * 126f) * side * g, mid.Y + (-20f + Mathf.Sin(an) * 140f) * g, 17f * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(k * Mathf.Pi)), 0.8f)); }
                float u = Win(t, 0.46f, 0.60f);
                p.Blade(q, t, Mathf.Max(Out(Win(t, 0.38f, 0.47f)), 0.05f), u * 0.85f, 1f - Win(u, 0.55f, 1f), 5f, 1f, new Vector3[] { new Vector3(1f, 0.20f, 0.10f), new Vector3(1f, 0.72f, 0.52f) }, new Vector3(0.72f, 0.03f, 0.03f));
            }
            p.End();
        }
    }

    // Instant Transmission as in the show: his own picture slips apart in thin upright strips, breaks into slivers and is gone; back
    // the same way. No glow, no colour of its own.
    internal sealed class VegetaKiTear
    {
        private readonly Node2D _root = new Node2D();
        private readonly MeshInstance2D _body = new MeshInstance2D(), _lines = new MeshInstance2D();
        private readonly ArrayMesh _bodyMesh = new ArrayMesh(), _lineMesh = new ArrayMesh();
        private readonly List<Vector2> _p = new List<Vector2>(), _uv = new List<Vector2>();
        private readonly List<Color> _c = new List<Color>();
        private readonly List<int> _i = new List<int>();

        internal Node2D Root { get { return _root; } }

        internal VegetaKiTear()
        {
            _root.Name = "VegetaKiTear";
            _body.Mesh = _bodyMesh; _lines.Mesh = _lineMesh;
            _root.AddChild(_body); _root.AddChild(_lines);
        }

        internal void Hide() { if (GodotObject.IsInstanceValid(_root)) { _root.Visible = false; } }

        private static float H(float a, float b) { return VegetaKiPen.Rnd(a, b); }
        private static float Win(float t, float a, float b) { return VegetaKiPen.Win(t, a, b); }

        // where he is in a picture of the move, as parts of its width and height
        internal static Rect2 Outline(Texture2D pic, bool focus)
        {
            string path = pic == null ? "" : pic.ResourcePath;
            Vector2 a, b;
            if (path.Contains("ssj4")) { a = focus ? new Vector2(67f, 47f) / 1024f : new Vector2(294f, 2f) / 2048f; b = focus ? new Vector2(957f, 1024f) / 1024f : new Vector2(1740f, 2048f) / 2048f; }
            else if (path.Contains("it_")) { a = (focus ? new Vector2(232f, 131f) : new Vector2(290f, 18f)) / 1024f; b = (focus ? new Vector2(820f, 1021f) : new Vector2(740f, 1021f)) / 1024f; }
            else { a = new Vector2(0.15f, 0.02f); b = new Vector2(0.85f, 1f); }
            return new Rect2(a, b - a);
        }

        // <corner>: the top left of the picture on the screen, <size>: its size there (width below 0: mirrored); b 0 = whole .. 1 = gone; <up>: which way the lines run
        internal void Show(Texture2D pic, Vector2 corner, Vector2 size, Rect2 box, float g, float b, float up, int seed)
        {
            if (!GodotObject.IsInstanceValid(_root) || !_root.IsInsideTree()) { return; }
            _root.Visible = b < 1f && pic != null;
            if (!_root.Visible) { return; }
            _root.GlobalTransform = Transform2D.Identity;
            _p.Clear(); _uv.Clear(); _c.Clear(); _i.Clear();
            float x0 = box.Position.X * Mathf.Abs(size.X) / g, x1 = box.End.X * Mathf.Abs(size.X) / g, y0 = box.Position.Y * size.Y / g, y1 = box.End.Y * size.Y / g, tall = y1 - y0, wide = Mathf.Abs(size.X) / g, high = size.Y / g;
            float slip = Win(b, 0f, 0.45f), slid = Mathf.Pow(slip, 1.3f), x = x0;
            float[] cut = new float[5];
            for (int i = 0; x < x1; i++)
            {
                float next = Mathf.Min(x + (3f + 7f * Mathf.Pow(H(i, seed), 1.6f)) * 1.25f + 1f, x1), d = 0.34f * H(i, seed + 1), sg = H(i, seed + 2) > 0.5f ? 1f : -1f;
                int n = 2 + (int)(H(i, seed + 3) * 2f);
                cut[0] = y0;
                for (int j = 0; j < n; j++) { cut[j + 1] = y0 + tall * (0.12f + 0.76f * H(i, seed + 20 + j)); }
                Array.Sort(cut, 1, n);
                cut[n + 1] = y1;
                float al = H(i, seed + 7) < 0.30f * slip ? 1f - 0.92f * Win(b, 0.10f, 0.30f) : 1f;   // strips already gone: the stage shows through
                for (int j = 0; j <= n; j++)
                {
                    float r0 = cut[j], r1 = cut[j + 1], e = Win(b, 0.34f + d * 0.9f, 0.70f + d * 0.9f);
                    if (r1 - r0 < 4f || e >= 1f) { continue; }
                    float other = H(i * 7 + j, seed + 4) > 0.25f ? sg : -sg;
                    float of = sg * (4f + 24f * H(i, seed + 5)) * slid + other * (30f + 150f * H(i * 7 + j, seed + 6)) * e * e;
                    Piece(corner, size.X < 0f ? -g : g, g, x, next, r0, r1, of, e, Mathf.Min(1f, e * 2.2f + slip * 0.35f), al * (1f - Win(e, 0.75f, 1f)), wide, high);
                }
                x = next;
            }
            _body.Texture = pic;
            Fill(_bodyMesh, true);
            _p.Clear(); _uv.Clear(); _c.Clear(); _i.Clear();
            Color pale = new Color(0.93f, 0.97f, 1f), none = new Color(0.93f, 0.97f, 1f, 0f);
            for (int j = 0; j < 13; j++)   // the pale lines that run through him
            {
                float z = Mathf.Sin(Win(b, 0.05f + 0.45f * H(j, seed + 31), 0.45f + 0.5f * H(j, seed + 31)) * Mathf.Pi);
                if (z <= 0.02f) { continue; }
                float px = x0 + (x1 - x0) * (0.04f + 0.92f * H(j, seed + 32)), ln = tall * (0.45f + 0.60f * H(j, seed + 33)), my = y0 + tall * (0.25f + 0.5f * H(j, seed + 34)) - up * (b - 0.5f) * 120f, k = (1.1f + 1.7f * Mathf.Pow(H(j, seed + 35), 2f)) * z;
                pale.A = 0.92f * z * 0.85f;
                Vector2 m = corner + new Vector2(px * (size.X < 0f ? -g : g), my * g), v = new Vector2(0f, ln * 0.5f * g), w = new Vector2((k - 0.35f) * g, 0f), o = new Vector2((k + 0.35f) * g, 0f);
                int q = _p.Count;
                _p.Add(m - v); _p.Add(m + w); _p.Add(m + v); _p.Add(m - w); _p.Add(m + o); _p.Add(m - o);
                for (int c = 0; c < 6; c++) { _c.Add(c < 4 ? pale : none); }
                Tri(q, q + 1, q + 2); Tri(q, q + 2, q + 3); Tri(q, q + 4, q + 1); Tri(q + 1, q + 4, q + 2); Tri(q, q + 3, q + 5); Tri(q + 3, q + 2, q + 5);
            }
            Fill(_lineMesh, false);
        }

        private void Tri(int a, int b, int c) { _i.Add(a); _i.Add(b); _i.Add(c); }

        // a piece of one strip, from x to next and r0 to r1 in the picture, moved down by <of>; the further it is gone the narrower and more pointed it gets
        private void Piece(Vector2 corner, float gx, float g, float x, float next, float r0, float r1, float of, float e, float point, float al, float wide, float high)
        {
            if (al <= 0.01f) { return; }
            int rows = point <= 0f ? 1 : 10, at = _p.Count;
            Color c = new Color(1f, 1f, 1f, al);
            for (int i = 0; i <= rows; i++)
            {
                float v = i * 2f / rows - 1f;
                v = Mathf.Sign(v) * (1f - Mathf.Pow(1f - Mathf.Abs(v), 1.7f));   // more steps where it comes to a point
                float half = (1f - 0.72f * e) * Mathf.Pow(Mathf.Clamp(1f - Mathf.Pow(Mathf.Abs(v), 2.4f) * point, 0f, 1f), 0.7f), m = (x + next) * 0.5f, w = (next - x) * 0.5f * half, y = r0 + (r1 - r0) * (v + 1f) * 0.5f;
                for (int k = -1; k <= 1; k += 2) { _p.Add(corner + new Vector2((m + k * w) * gx, (y + of) * g)); _uv.Add(new Vector2((m + k * w) / wide, y / high)); _c.Add(c); }
                if (i > 0) { int q = at + i * 2; Tri(q - 2, q - 1, q + 1); Tri(q - 2, q + 1, q); }
            }
        }

        private void Fill(ArrayMesh mesh, bool pic)
        {
            mesh.ClearSurfaces();
            if (_i.Count == 0) { return; }
            Godot.Collections.Array a = new Godot.Collections.Array();
            a.Resize((int)Mesh.ArrayType.Max);
            a[(int)Mesh.ArrayType.Vertex] = _p.ToArray(); a[(int)Mesh.ArrayType.Color] = _c.ToArray(); a[(int)Mesh.ArrayType.Index] = _i.ToArray();
            if (pic) { a[(int)Mesh.ArrayType.TexUV] = _uv.ToArray(); }
            mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, a);
        }
    }
}
