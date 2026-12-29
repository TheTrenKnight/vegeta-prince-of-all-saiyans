using System;
using System.Collections.Generic;
using Godot;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Vfx.Utilities;
using VegetaMod.VegetaCode.Monsters.Cell;

namespace VegetaMod.VegetaCode.Presentation
{
    internal static class VegetaKiCellFx
    {
        internal static readonly Vector3[] Green = { new Vector3(0.08f, 0.80f, 0.20f), new Vector3(0.76f, 1f, 0.66f) };
        internal static readonly Vector3[] Violet = { new Vector3(0.62f, 0.16f, 1f), new Vector3(0.93f, 0.76f, 1f) };
        internal static readonly Vector3[] Blue = { new Vector3(0.12f, 0.56f, 1f), new Vector3(0.74f, 0.94f, 1f) };
        internal static readonly Vector3[] Sun = { new Vector3(1f, 0.84f, 0.26f), new Vector3(1f, 1f, 0.88f) };
        private static readonly Vector3[] Hot = { new Vector3(1f, 0.40f, 0.03f), new Vector3(1f, 0.88f, 0.42f) };
        private static readonly Vector3[] Stolen = { new Vector3(1f, 0.55f, 0.05f), new Vector3(1f, 0.92f, 0.62f) };
        private static readonly Vector3[] Spark = { new Vector3(0.40f, 0.95f, 0.18f), new Vector3(0.98f, 1f, 0.80f) };
        private static readonly Vector3[] Gold19 = { new Vector3(1f, 0.72f, 0.05f), new Vector3(1f, 0.98f, 0.70f) };
        private static readonly Vector3[] GreenAura = VegetaKiBuffs.Five(0.10f, 0.66f, 0.12f, 0.50f, 1f, 0.26f, 0.97f, 1f, 0.84f, 0.30f, 0.92f, 0.24f, 0.30f, 0.06f, 0.02f);
        private static readonly Vector3[] FireAura = VegetaKiBuffs.Five(0.95f, 0.22f, 0f, 1f, 0.62f, 0.08f, 1f, 1f, 0.80f, 1f, 0.44f, 0.06f, 0f, 0.2f, 0.1f);

        private const float Forever = 36000f, Normal = 0.273f;

        private static float Win(float t, float a, float b) { return VegetaKiPen.Win(t, a, b); }
        private static float Out(float x) { return VegetaKiPen.Out(x); }
        private static float Rnd(float a, float b) { return VegetaKiPen.Rnd(a, b); }
        private static float Bell(float t, float at, float wide) { float x = (t - at) / (t >= at ? wide : wide * 0.45f); return Mathf.Exp(-x * x); }
        private static float Turn(float t) { return t % 120f; }

        internal static float Unit(Sprite2D s) { return s == null ? 1f : Mathf.Max(0.05f, Mathf.Abs(s.GlobalScale.Y) / Normal); }

        // a place on his 2172 x 1448 picture, on the screen; a flinch that pushes the picture back does not count
        private static Vector2 On(Sprite2D s, float x, float y) { return s.ToGlobal(new Vector2(s.FlipH ? 1086f - x : x - 1086f, y - 724f) + VegetaCellSemiMoves.RestOffset(s)); }

        // an effect round someone: <low> is drawn right behind his own picture, the scene's front in front of everybody
        private static VegetaKiScene Around(Node layer, Sprite2D s, float seconds, Action<VegetaKiScene, VegetaKiPen, float> frame, Func<float> unit = null, int z = 30)
        {
            Node room = s == null || !GodotObject.IsInstanceValid(s) ? null : s.GetParent();
            if (layer == null || room == null || !s.IsInsideTree()) { return null; }
            VegetaKiPen low = new VegetaKiPen(room, "VegetaCellKiBack", s.ZIndex);
            room.MoveChild(low.Root, s.GetIndex());
            VegetaKiScene q = VegetaKiScene.Run(layer, s, unit == null ? Unit(s) : unit(), seconds, false, delegate (VegetaKiScene v, float t)
            {
                if (!v.HimThere || !low.Alive) { v.Stop(); return; }
                v.G = unit == null ? Unit(s) : unit();
                v.Front.G = v.G; low.G = v.G; low.Begin();
                frame(v, low, t);
                low.End();
            }, z);
            if (q == null) { low.Free(); return null; }
            q.After = low.Free;
            low.Him = s; q.Front.Him = s;
            return q;
        }

        // streaks of ki that climb round him: each starts at a time of its own within <spread> and lives <life>
        private static void Climb(VegetaKiPen p, Vector2 foot, float t, int n, float spread, float life, float wide, float high, float up, float len, float more, float w, float w2, Vector3[] c)
        {
            p.Streaks(c);
            for (int i = 0; i < n; i++)
            {
                float v = (t - spread * Rnd(i, 1)) / life;
                if (v <= 0f || v >= 1f) { continue; }
                Vector2 at = foot + new Vector2((Rnd(i, 2) - 0.5f) * wide, -high * Rnd(i, 3) - up * Out(v)) * p.G;
                p.Streak(at + new Vector2(0f, (len + more * Rnd(i, 4)) * p.G), at, w + w2 * Rnd(i, 5), Mathf.Sin(v * Mathf.Pi));
            }
            p.Done();
        }

        // ------------------------------------------------------------ Tail Drain: from the first bit of ki that leaves the player on
        private static ulong s_drain;

        internal static void Drain(Node layer, Sprite2D s, Vector2 from)
        {
            ulong now = Time.GetTicksMsec();
            bool first = now - s_drain > 400uL;   // several players: his aura and the ball in him only once
            s_drain = now;
            Around(layer, s, 1.12f, delegate (VegetaKiScene q, VegetaKiPen low, float t)
            {
                VegetaKiPen p = q.Front;
                float g = q.G;
                Vector2 foot = On(s, 1086f, 1390f), to = foot + new Vector2(q.Side * 6f, -192f) * g;
                float lv = Mathf.Min(1f, Win(t, 0.44f, 0.58f) * 1.1f) * (1f - Win(t, 0.78f, 1.08f));
                if (first)
                {
                    low.Flame(foot, t, lv, Bell(t, 0.60f, 0.12f), false, 1.30f, 1f, GreenAura);
                    s.Modulate = new Color(1f - 0.15f * lv, 1f + 0.35f * lv, 1f - 0.15f * lv, s.Modulate.A);
                }
                for (int i = 0; i < 17; i += 3) { p.Sparks(from, t - 0.032f * i, 0.16f, Stolen, 7, 140f, 340f, -200f, i + 4, 6f, 0.05f); }
                for (int i = 0; i < 17; i++)
                {
                    float u = (t - 0.032f * i) / 0.46f;
                    if (u <= 0f || u >= 1f) { continue; }
                    Vector2 a = from + new Vector2((Rnd(i, 5) - 0.5f) * 60f, (Rnd(i, 6) - 0.5f) * 150f) * g;
                    Vector2 c = (from + to) * 0.5f + new Vector2((Rnd(i, 3) - 0.5f) * 90f, -(60f + 230f * Rnd(i, 4)) * (i % 4 != 0 ? 1f : -0.45f)) * g;
                    Mote(p, a, c, to, u, 12f + 9f * Mathf.Pow(Rnd(i, 7), 1.5f), t, i);
                }
                if (!first) { return; }
                float all = 0f;
                for (int i = 0; i < 17; i++) { all += 0.09f * Win(t, 0.032f * i + 0.42f, 0.032f * i + 0.50f); }
                all = Mathf.Min(1f, all) * (1f - Win(t, 0.58f, 0.70f));
                if (all > 0.02f) { p.Ball(to, 16f + 26f * all, t, Green, 0f, Mathf.Min(1f, all * 1.6f)); }
                float e = t - 0.58f;
                if (e >= 0f && e < 0.32f)
                {
                    low.Ring(foot + new Vector2(0f, 2f * g), 60f + 210f * Out(e / 0.3f), 14f + 44f * Out(e / 0.3f), t, 1f - Win(e, 0.12f, 0.32f), Green, 1.3f * (1f - 0.7f * Win(e, 0.06f, 0.32f)));
                    p.Sparks(to, e, 0.32f, Green, 20, 260f, 700f, -100f, 8, 7f);
                }
                p.Flame(foot, t, lv * 0.8f, 0f, true, 1.30f, 1f, GreenAura);
            });
            if (first && s != null && s.GetTree() != null) { s.GetTree().CreateTimer(1.2, true, false, false).Timeout += delegate { if (GodotObject.IsInstanceValid(s)) { s.Modulate = new Color(1f, 1f, 1f, s.Modulate.A); } }; }
        }

        private static Vector2 Bend(Vector2 a, Vector2 c, Vector2 b, float u) { return a * ((1f - u) * (1f - u)) + c * (2f * u * (1f - u)) + b * (u * u); }

        // one bit of stolen ki: a small ball with a torn, curved tail, orange out of the player, green in him
        private static void Mote(VegetaKiPen p, Vector2 a, Vector2 c, Vector2 b, float u, float r, float t, int i)
        {
            float k = Mathf.Pow(u, 1.25f), w = r * (1f - 0.35f * k) * Mathf.Min(1f, u * 6f), s = VegetaKiPen.Soft(Win(k, 0.30f, 0.95f)), f = Mathf.Max(0f, k - 0.34f), l = Mathf.Min(1f, k + 0.035f);
            Vector3 g = Stolen[0].Lerp(new Vector3(0.12f, 0.86f, 0.20f), s);
            Vector3[] paint = { g, g * 0.38f + Vector3.One * 0.62f }, way = new Vector3[7];
            float[] fat = { 0f, 0.30f, 0.55f, 0.80f, 1f, 0.95f, 0f };
            for (int n = 0; n < 7; n++) { Vector2 v = Bend(a, c, b, f + (l - f) * n / 6f); way[n] = new Vector3(v.X, v.Y, w * 1.05f * fat[n]); }
            p.Blade(way, t, 1f, 0f, 1f, i, 0.75f, paint, g * new Vector3(0.86f, 0.55f, 0.70f), 0.42f);
            if (r > 9.5f) { p.Ball(Bend(a, c, b, k), w * 0.9f, t + i, paint); }
        }

        // ------------------------------------------------------------ Solar Flare
        private static VegetaKiScene s_brow;

        // the light gathers at his brow before it goes off
        internal static void FlareGather(Node layer, Sprite2D s)
        {
            s_brow = Around(layer, s, 0.75f, delegate (VegetaKiScene q, VegetaKiPen low, float t)
            {
                if (t < 0.22f) { return; }
                VegetaKiPen p = q.Front;
                float v = Win(t, 0.22f, 0.60f);
                Vector2 at = On(s, 925f, 520f);   // his brow, between his hands
                p.Streaks(Sun);
                for (int i = 0; i < 16; i++)
                {
                    float k = (v * 2.4f + i * 0.618f) % 1f;
                    Vector2 d = VegetaKiPen.Dir(i * 2.399f) * q.G;
                    p.Streak(at + d * (150f * Mathf.Pow(1f - Mathf.Max(k - 0.16f, 0f), 1.3f) + 22f), at + d * (150f * Mathf.Pow(1f - k, 1.3f) + 10f), 3.4f, Mathf.Sin(k * Mathf.Pi) * v);
                }
                p.Done();
                p.Ball(at, 8f + 22f * v, t, Sun);
            }, null, 40);
        }

        internal static void Flare(Node layer, Sprite2D s)
        {
            if (s_brow != null) { s_brow.Stop(); s_brow = null; }
            Around(layer, s, 0.95f, delegate (VegetaKiScene q, VegetaKiPen low, float u)
            {
                VegetaKiPen p = q.Front;
                float t = u + 0.60f, e = Out(u / 0.30f), f = 1f - Win(u, 0.20f, 0.40f), shake = 1f + 0.04f * Mathf.Sin(t * 40f);
                Vector2 at = On(s, 470f, 455f);
                p.Flash(at, 0.55f * Win(u, 0f, 0.08f) * (1f - Win(u, 0.35f, 0.85f)));
                p.Burst(at, 900f * e * shake * (1f - 0.35f * Win(u, 0.4f, 0.9f)), t * 0.45f, Sun, f * 0.85f, 3f);
                p.Burst(at, 560f * e * shake * (1f - 0.45f * Win(u, 0.4f, 0.9f)), 3f - t * 0.4f, Sun, f, 8f);
                if (u < 0.74f) { p.Ball(at, (34f + 190f * e) * (1f - 0.97f * Win(u, 0.38f, 0.74f)), t, Sun); }
                p.Flash(at, 0.94f * Win(u, 0.03f, 0.15f) * Mathf.Pow(1f - Win(u, 0.20f, 0.62f), 1.2f));
            }, null, 40);
        }

        // ------------------------------------------------------------ Self-Destruct
        private static VegetaKiScene s_swell;
        private static int s_stage;
        private static float s_since, s_time;

        // from the first swelling until the blast; the second turn calls it again with <stage> 2
        internal static void Swell(Node layer, Sprite2D s, Sprite2D fat, int stage)
        {
            if (s_swell != null && s_swell.Alive) { if (stage != s_stage) { s_stage = stage; s_since = s_time; } return; }
            s_stage = stage; s_since = 0f; s_time = 0f;
            s_swell = Around(layer, fat, Forever, delegate (VegetaKiScene q, VegetaKiPen low, float now)
            {
                if (!GodotObject.IsInstanceValid(s) || !s.IsInsideTree()) { q.Stop(); return; }
                s_time = now;
                VegetaKiPen p = q.Front;
                bool two = s_stage > 1;
                float g = q.G, v = now - s_since, t = Turn(now), w = 0.5f - 0.5f * Mathf.Cos(Mathf.Tau * v * (two ? 6f : 3f)), lv = (two ? 0.90f + 0.10f * w : 0.62f + 0.12f * w) * Win(now, 0f, 0.25f), wide = two ? 1.88f : 1.66f, high = two ? 0.94f + 0.04f * w : 0.80f;
                Vector2 foot = On(s, 1086f, 1390f), mid = foot - new Vector2(0f, 150f * g);
                if (now < 0.34f) { low.Burst(foot - new Vector2(0f, 182f * g), 420f * Out(now / 0.07f) * (1f - 0.6f * Win(now, 0.08f, 0.32f)), t, Hot, 1f - Win(now, 0.14f, 0.32f), 4f); }
                low.Flame(foot, t * (two ? 1.25f : 1f), lv, w * (two ? 1f : 0.4f), false, wide, high, FireAura);
                float speed = two ? 2.3f : 1.5f;
                p.Streaks(Hot);
                for (int i = 0; i < (two ? 34 : 16); i++)   // ki torn in from all round
                {
                    float k = t * speed + i * 0.618f, k1 = k % 1f, k0 = Mathf.Max(0f, k1 - 0.30f), an = i * 2.399f + Mathf.Floor(k) * 1.7f;
                    Vector2 d = new Vector2(Mathf.Cos(an), Mathf.Sin(an) * 0.8f) * g;
                    p.Streak(mid + d * (430f * Mathf.Pow(1f - k0, 1.2f) + 130f), mid + d * (430f * Mathf.Pow(1f - k1, 1.2f) + 130f), 3.5f + 3f * Rnd(i, 2), Mathf.Sin(k1 * Mathf.Pi) * Win(now, 0.1f, 0.4f));
                }
                p.Done();
                if (two)
                {
                    p.Crawl(mid, t, 6, 190f, 130f, 150f, 4.6f, Win(v, 0f, 0.2f), Hot, 5);
                    for (int i = 0; i < 3; i++) { if (v >= 0.3f * i && q.Once(i)) { VegetaKiScene.Shake(ShakeStrength.Weak); } }
                }
                p.Flame(foot, t, lv * 0.55f * (two ? 1f : 0.7f), 0f, true, wide, high, FireAura);
            }, delegate { return Unit(s); });
        }

        internal static void SwellEnd() { if (s_swell != null) { s_swell.Stop(); s_swell = null; } }

        internal static void Blast(Node layer, Sprite2D s)
        {
            SwellEnd();
            if (s == null || !s.IsInsideTree()) { return; }
            Vector2 foot = On(s, 1086f, 1390f);
            float g = Unit(s);
            VegetaKiScene.Run(layer, null, g, 1.0f, false, delegate (VegetaKiScene q, float u)
            {
                VegetaKiPen p = q.Front;
                Vector2 mid = foot - new Vector2(0f, 150f * g);
                if (q.Once(0)) { VegetaKiScene.Shake(ShakeStrength.Strong, ShakeDuration.Normal); }
                if (u >= 0.45f && q.Once(1)) { VegetaKiScene.Shake(ShakeStrength.Medium); }
                p.Chips(foot, u, 30, 480f, 1300f, 9, 14f);
                p.Smoke(foot, u - 0.02f, 0.95f, 760f, 380f, 3f);
                p.Ring(foot + new Vector2(0f, 4f * g), 120f + 1250f * Out(u / 0.7f), 30f + 210f * Out(u / 0.7f), u, 1f - Win(u, 0.28f, 0.72f), Hot, 1.9f * (1f - 0.75f * Win(u, 0.1f, 0.7f)));
                if (u < 0.85f) { p.Burst(mid, 1050f * Out(u / 0.09f) * (1f - 0.6f * Win(u, 0.14f, 0.75f)), u * 0.6f, Hot, 1f - Win(u, 0.35f, 0.80f), 5f); }
                for (int k = 0; k < 3; k++) { p.Sparks(mid, u - 0.02f * k, 0.9f, Hot, 16, 620f, 1900f, 700f, 20 + k, 11f, 0.07f); }
                if (u < 0.90f) { p.Ball(mid, (120f + 440f * Out(u / 0.24f)) * Mathf.Max(1f - Mathf.Pow(Win(u, 0.24f, 0.92f), 0.9f), 0.02f), u, Hot); }
                p.Gather(foot - new Vector2(0f, 185f * g), u, 0.50f, 0.26f, 0.34f, 34, 240f, 300f, 0.75f, 0.28f, 4f, 4f, Green, 41, 290f);   // his ki finds itself again
                p.Flash(mid, 1f - Win(u, 0.05f, 0.24f));
            }, 45);
        }

        // Super Perfect Cell stands there out of his own ki
        internal static void Reform(Node layer, Sprite2D s)
        {
            Around(layer, s, 0.95f, delegate (VegetaKiScene q, VegetaKiPen low, float u)
            {
                VegetaKiPen p = q.Front;
                float e = u - 0.08f, g = q.G, lv = Win(e, -0.06f, 0.10f) * (1f - Win(e, 0.45f, 0.85f)), t = u + 3f;
                Vector2 foot = On(s, 1086f, 1390f), mid = foot - new Vector2(0f, 182f * g);
                low.Flame(foot, t, lv, Bell(e, 0.12f, 0.14f), false, 1.14f, 1f, GreenAura);
                p.Lit(s, (1f - Win(e, 0.10f, 0.52f)) * Win(u, 0f, 0.10f), Green);
                if (e >= 0f && e < 0.4f)
                {
                    low.Ring(foot + new Vector2(0f, 2f * g), 60f + 280f * Out(e / 0.35f), 14f + 56f * Out(e / 0.35f), t, 1f - Win(e, 0.12f, 0.38f), Green, 1.4f * (1f - 0.7f * Win(e, 0.06f, 0.38f)));
                    p.Sparks(mid, e, 0.38f, Green, 22, 320f, 820f, -160f, 8, 7f);
                }
                p.Crawl(mid, t, 5, 90f, 170f, 120f, 3.6f, Win(e, 0f, 0.08f) * (1f - Win(e, 0.45f, 0.70f)), Green, 3);
                p.Flame(foot, t, lv * 0.7f, 0f, true, 1.14f, 1f, GreenAura);
            });
        }

        // ------------------------------------------------------------ Regeneration
        private static readonly Vector2[] CrossAt = { new Vector2(-90f, -80f), new Vector2(80f, -140f), new Vector2(-40f, 40f), new Vector2(110f, 20f), new Vector2(-120f, -200f), new Vector2(20f, -260f) };

        internal static void Heal(Node layer, Sprite2D s)
        {
            Around(layer, s, 1.20f, delegate (VegetaKiScene q, VegetaKiPen low, float t)
            {
                VegetaKiPen p = q.Front;
                float g = q.G, v = Mathf.Sin(Win(t, 0f, 1f) * Mathf.Pi), lv = Win(t, 0f, 0.18f) * (1f - Win(t, 0.80f, 1.12f));
                Vector2 foot = On(s, 1086f, 1390f), mid = foot - new Vector2(0f, 182f * g);
                low.Flame(foot, t, lv, 0.5f * v, false, 1.12f, 1f, GreenAura);
                Climb(p, foot, t, 26, 0.75f, 0.42f, 230f, 330f, 150f, 34f, 50f, 3f, 2.6f, Green);
                for (int i = 0; i < CrossAt.Length; i++)
                {
                    float w = (t - 0.05f * i) / 0.9f;
                    if (w <= 0f || w >= 1f) { continue; }
                    p.Cross(mid + (CrossAt[i] + new Vector2(0f, -120f * Out(w))) * g, 2f * (16f + 4f * (i % 3)) * 1.35f * (1f + 0.06f * Mathf.Sin(t * 18f + i)) * Mathf.Min(1f, Mathf.Sin(w * Mathf.Pi) * 1.5f), Green);
                }
                p.Flame(foot, t, lv * 0.75f, 0f, true, 1.12f, 1f, GreenAura);
            });
        }

        // ------------------------------------------------------------ Full Power Surge: the aura stays, weaker, for as long as <share> says (0: over)
        internal static void FullPower(Node layer, Sprite2D s, Func<float> share)
        {
            float gone = -1f, was = 1f;
            Around(layer, s, Forever, delegate (VegetaKiScene q, VegetaKiPen low, float now)
            {
                VegetaKiPen p = q.Front;
                float g = q.G, t = Turn(now), u = now - 0.28f, left = share();
                if (left <= 0f && gone < 0f) { gone = now; }
                if (left > 0f) { was += (Mathf.Clamp(left, 0.25f, 1f) - was) * 0.08f; }
                float end = gone < 0f ? 1f : 1f - Win(now, gone, gone + 0.4f);
                if (end <= 0f) { q.Stop(); return; }
                float lv = Win(now, 0.22f, 0.34f) * (1f - 0.42f * Win(now, 1.15f, 1.6f)) * (now < 1.6f ? 1f : was) * end;
                float f = now > 3f ? 0f : Bell(now, 0.32f, 0.22f) + 0.35f * Bell(now, 0.95f, 0.10f), wide = 1.62f - 0.42f * VegetaKiPen.Soft(Win(now, 1.18f, 1.36f));
                Vector2 foot = On(s, 1086f, 1390f), mid = foot - new Vector2(0f, 182f * g);
                if (u >= 0f && q.Once(0)) { VegetaKiScene.Shake(ShakeStrength.Medium, ShakeDuration.Normal); }
                low.Smoke(foot, u - 0.02f, 0.5f, 420f, 150f, 3f);
                if (u >= 0f && u < 0.46f) { float e = Out(u / 0.40f); low.Ring(foot + new Vector2(0f, 4f * g), 90f + 430f * e, 20f + 92f * e, t, 1f - Win(u, 0.16f, 0.45f), Green, 1.6f * (1f - 0.7f * Win(u, 0.08f, 0.45f))); }
                low.Flame(foot, t * 1.1f, lv, Mathf.Min(f, 1.2f), false, wide, 1f + 0.06f * Mathf.Min(f, 1f), GreenAura);
                if (u >= 0f && u < 0.22f) { p.Lit(s, 0.45f * (1f - Win(u, 0.02f, 0.22f)), Green); }
                if (now < 1.4f) { p.Crawl(mid - new Vector2(0f, 15f * g), t, 8, 120f, 140f, 125f, 4.6f, Win(now, 0.30f, 0.36f) * (1f - Win(now, 1.15f, 1.35f)), Spark, 2); }
                p.Chips(foot, u, 14, 240f, 700f, 5, 8f);
                p.Flame(foot, t, lv * 0.75f, 0f, true, wide, 1f, GreenAura);
                if (now < 0.5f) { p.Flash(mid, 0.35f * Win(now, 0.26f, 0.30f) * (1f - Win(now, 0.30f, 0.42f))); }
            });
        }

        // ------------------------------------------------------------ Android 18 absorbed: the change into Perfect Cell (<t> 2.30)
        internal static void Absorbed(Node layer, Sprite2D s)
        {
            Around(layer, s, 3.0f, delegate (VegetaKiScene q, VegetaKiPen low, float t)
            {
                if (t < 1.80f) { return; }
                VegetaKiPen p = q.Front;
                float u = t - 2.30f, g = q.G, k = u < 0f ? Mathf.Min(1f, Win(t, 1.95f, 2.30f) * 1.2f) : 0f, lv = Win(t, 1.88f, 2.16f) * (1f - Win(t, 2.62f, 2.95f));
                Vector2 foot = On(s, 1086f, 1390f), mid = foot - new Vector2(0f, 182f * g);
                low.Smoke(foot, u - 0.02f, 0.7f, 420f, 170f, 3f);
                if (u >= 0f && q.Once(0)) { VegetaKiScene.Shake(ShakeStrength.Medium, ShakeDuration.Normal); }
                if (u >= 0f && u < 0.42f) { float e = Out(u / 0.38f); low.Ring(foot + new Vector2(0f, 4f * g), 80f + 400f * e, 18f + 84f * e, t, 1f - Win(u, 0.16f, 0.42f), Green, 1.6f * (1f - 0.7f * Win(u, 0.08f, 0.42f))); }
                low.Flame(foot, t * 1.1f, lv, 0.4f * k + Bell(u, 0.02f, 0.16f), false, 1.24f, 1f + 0.06f * k, GreenAura);
                low.Gather(mid, t, 1.80f, 0.34f, 0.28f, 30, 210f, 220f, 0.8f, 0.28f, 4f, 3.6f, Green, 41, 170f);
                p.Lit(s, u < 0f ? Mathf.Pow(k, 1.6f) * 0.95f : 1f - Win(u, 0.03f, 0.30f), Green);
                p.Sparks(mid, u, 0.42f, Green, 26, 360f, 980f, -60f, 8, 8f);
                p.Crawl(mid - new Vector2(0f, 10f * g), t, 6, 105f, 135f, 115f, 4.2f, Win(t, 2.0f, 2.1f) * (1f - Win(t, 2.6f, 2.8f)), Green, 3);
                p.Flame(foot, t, lv * 0.7f, 0f, true, 1.24f, 1f, GreenAura);
                p.Flash(mid, 0.55f * Win(t, 2.24f, 2.30f) * (1f - Win(u, 0.02f, 0.16f)));
            });
        }

        // ------------------------------------------------------------ a Cell Jr. appears: a ball of Cell's ki comes down, swells and bursts, he stands there from 0.12 s on
        internal static void Junior(Node layer, Sprite2D s, int number)
        {
            float g = Mathf.Max(0.05f, Mathf.Abs(s.GlobalScale.Y) / 0.1845f);
            Vector2 foot = s.ToGlobal(new Vector2(0f, 550f) + VegetaCellSemiMoves.RestOffset(s));
            Around(layer, s, 0.78f, delegate (VegetaKiScene q, VegetaKiPen low, float u)
            {
                VegetaKiPen p = q.Front;
                float b = u - 0.15f, lv = Win(b, 0.08f, 0.16f) * (1f - Win(b, 0.25f, 0.60f)), t = u + number;
                Vector2 mid = foot - new Vector2(0f, 102f * g);
                p.Gather(mid, u, 0f, 0.10f, 0.16f, 18, 130f, 110f, 1f, 0.35f, 3.4f, 3f, Green, 41 + number * 5);
                if (b >= 0f && b < 0.34f)
                {
                    float e = Out(b / 0.3f);
                    low.Ring(foot + new Vector2(0f, 2f * g), 34f + 140f * e, 8f + 32f * e, t, 1f - Win(b, 0.10f, 0.33f), Green, 1.3f * (1f - 0.7f * Win(b, 0.05f, 0.33f)));
                    p.Sparks(mid, b, 0.32f, Green, 14, 220f, 560f, 60f, 8 + number, 6f);
                }
                low.Flame(foot, t, lv * 0.8f, 0f, false, 1.25f, 1f, GreenAura, 203f);
                if (b >= -0.03f) { p.Lit(s, 1f - Win(b, 0.03f, 0.26f), Green); }
                if (b < 0.10f) { p.Ball(mid, 92f * Out(Win(u, 0f, 0.13f)) * (1f - Mathf.Pow(Win(b, -0.02f, 0.10f), 1.5f)), t, Green); }
            }, delegate { return g; });
        }

        // ------------------------------------------------------------ he sets up a move that has no picture of its own
        internal static void Pulse(Node layer, Sprite2D s)
        {
            Around(layer, s, 0.65f, delegate (VegetaKiScene q, VegetaKiPen low, float t)
            {
                VegetaKiPen p = q.Front;
                float g = q.G, lv = Win(t, 0f, 0.10f) * (1f - Win(t, 0.30f, 0.62f));
                Vector2 foot = On(s, 1086f, 1390f);
                low.Flame(foot, t + 2f, lv, Bell(t, 0.12f, 0.14f), false, 1.14f, 1f, GreenAura);
                Climb(p, foot, t, 18, 0.22f, 0.34f, 220f, 300f, 130f, 40f, 45f, 3f, 2.4f, Green);
                if (t < 0.34f) { low.Ring(foot + new Vector2(0f, 2f * g), 60f + 230f * Out(t / 0.3f), 14f + 46f * Out(t / 0.3f), t, 1f - Win(t, 0.12f, 0.34f), Green, 1.2f * (1f - 0.7f * Win(t, 0.06f, 0.34f))); }
                p.Flame(foot, t + 2f, lv * 0.75f, 0f, true, 1.14f, 1f, GreenAura);
            });
        }

        // ------------------------------------------------------------ his beams: nothing over the beam, a few bits of ki where it hit once it is out
        internal static void Embers(Node layer, float g, Vector2 at, float when, Vector3[] c)
        {
            VegetaKiScene.Run(layer, null, g, when + 0.34f, false, delegate (VegetaKiScene q, float t) { q.Front.Sparks(at, t - when, 0.32f, c, 16, 200f, 560f, 420f, 7, 6.5f); }, 38);
        }

        // someone thrown back by blows at <hits>
        internal static void Flinch(Node layer, float g, NCreature who, float far, float side, params float[] hits)
        {
            if (who == null || hits.Length == 0) { return; }
            VegetaKiScene.Run(layer, null, g, hits[hits.Length - 1] + 0.36f, false, delegate (VegetaKiScene q, float t)
            {
                float x = 0f;
                for (int i = 0; i < hits.Length; i++) { x += VegetaKiScene.Knock(t - hits[i], far); if (t >= hits[i] && q.Once(i)) { VegetaKiScene.Shake(ShakeStrength.Weak); } }
                q.Move(who, new Vector2(x * side, 0f));
            }, 38);
        }

        // ------------------------------------------------------------ Big Bang Attack: the orb over his head for as long as he charges it (VegetaCellOrbHold)
        private static Vector2 Overhead(Sprite2D s, float r, float g) { return On(s, 1099f, 195f) - new Vector2(0f, 0.93f * r * g); }

        // <time>: called every frame, gives the seconds of the charge, below 0 = he has stopped; <after>: once, however it ends
        internal static VegetaKiScene OrbCharge(Node layer, Sprite2D s, Func<float, float> time, Action after)
        {
            VegetaKiScene q = Around(layer, s, Forever, delegate (VegetaKiScene v, VegetaKiPen low, float now)
            {
                float t = time(now);
                if (t < 0f) { v.Stop(); return; }
                bool seen = s.IsVisibleInTree();
                v.Front.Root.Visible = seen;
                float r = 58f * VegetaKiPen.Soft(Win(t, 0.35f, VegetaCellOrbHold.Grown)) + 10f * (1f - Mathf.Exp(-Mathf.Max(0f, t - VegetaCellOrbHold.Grown) / 12f));
                VegetaCellOrbHold.Reached = r;
                VegetaCellOrbHold.Middle = Overhead(s, r, v.G);
                VegetaCellOrbHold.Wide = r * v.G * 1.5f;
                if (!seen || t < 0.35f) { return; }
                VegetaKiPen p = v.Front;
                float g = v.G, w = Turn(now), al = Win(t, 0.35f, 0.60f);
                Vector2 at = Overhead(s, r, g);
                p.Streaks(Blue);
                for (int i = 0; i < 26; i++)                                  // ki from above and beside, never across his face
                {
                    float c = w / 0.62f + Rnd(i, 81), k = c % 1f, seed = Mathf.Floor(c) * 31f + i, far = r + 70f + 120f * Rnd(seed, 83), k0 = Mathf.Max(0f, k - 0.30f);
                    Vector2 d = VegetaKiPen.Dir(3.02f + 3.38f * Rnd(seed, 82)) * g;
                    p.Streak(at + d * Mathf.Lerp(far, r * 0.8f, Mathf.Pow(k0, 1.6f)), at + d * Mathf.Lerp(far, r * 0.8f, Mathf.Pow(k, 1.6f)), 3f + 2.6f * Rnd(seed, 84), al * Mathf.Pow(Mathf.Sin(k * Mathf.Pi), 0.6f));
                }
                p.Done();
                p.Ball(at, r * (1f + 0.025f * Mathf.Sin(w * 17f)), w, Blue);
            }, null, 39);
            if (q == null) { return null; }
            Action first = q.After;
            q.After = delegate { try { if (first != null) { first(); } } finally { after(); } };
            return q;
        }

        // he loses it: the orb bursts over his head
        internal static void OrbBreak(Node layer, Sprite2D s, float r)
        {
            if (r < 4f || s == null) { return; }
            Vector2 at = Overhead(s, r, Unit(s));
            Around(layer, s, 0.45f, delegate (VegetaKiScene q, VegetaKiPen low, float u)
            {
                q.Front.Boom(at, r * 1.7f, u, 0.40f, u, Blue);
                q.Front.Sparks(at, u, 0.40f, Blue, 20, 220f, 620f, 380f, 9, 6f);
            }, null, 39);
        }

        // ------------------------------------------------------------ Big Bang Impact: the orb he charged goes with him and comes down on the marked player at <hit>
        internal static void BigBang(Node layer, Sprite2D s, NCreature victim, float hit)
        {
            if (victim == null) { return; }
            Vector2 floor = VegetaKiScene.Floor(victim), body = victim.VfxSpawnPosition;
            float way = s != null && body.X < s.GlobalPosition.X ? -1f : 1f, charged = VegetaCellOrbHold.Reached > 20f ? VegetaCellOrbHold.Reached : 58f;
            List<Vector3> way_ = new List<Vector3>();
            Around(layer, s, hit + 1.0f, delegate (VegetaKiScene q, VegetaKiPen low, float t)
            {
                VegetaKiPen p = q.Front;
                float g = q.G, u = t - hit, r = Mathf.Lerp(charged, 70f, Win(t, 0.50f, hit));
                way_.Add(new Vector3(On(s, 1086f, 1390f).X, On(s, 1086f, 1390f).Y, t));
                Trail(low, way_, t, way, 1f - Win(t, hit, hit + 0.10f));
                if (u < 0f)
                {
                    Vector2 at = t < 0.55f ? On(s, 672f, 897f) + new Vector2(0.95f * way, 0.05f) * (r * g) : On(s, 658f, 1238f) + new Vector2(0.65f * way, 0.70f) * (r * g);
                    at.Y = Mathf.Min(at.Y, floor.Y - 0.8f * r * g);
                    if (t < 0.42f)                                            // from over his head into his two palms, then off with him
                    {
                        float e = VegetaKiPen.Soft(Win(t, 0.03f, 0.17f));
                        Vector2 held = Overhead(s, r, g).Lerp(On(s, 409f, 521f) + new Vector2(0.72f * way * r * g, 0f), e) - new Vector2(0f, 70f * g * Mathf.Sin(e * Mathf.Pi));
                        at = held.Lerp(at, VegetaKiPen.Soft(Win(t, 0.28f, 0.42f)));
                    }
                    p.Ball(at, r, t, Blue);
                    return;
                }
                Vector2 low1 = floor - new Vector2(0f, 85f * g);
                if (q.Once(0)) { VegetaKiScene.Shake(ShakeStrength.Strong, ShakeDuration.Normal); }
                q.Move(victim, new Vector2(way * VegetaKiScene.Knock(u, 34f), 0f));
                p.Smoke(floor, u - 0.02f, 0.95f, 430f, 230f, 3f);
                if (u < 0.46f) { p.Ring(floor + new Vector2(0f, 4f * g), 70f + 430f * Out(u / 0.42f), 16f + 92f * Out(u / 0.42f), t, 1f - Win(u, 0.18f, 0.46f), Blue, 1.6f * (1f - 0.7f * Win(u, 0.08f, 0.46f))); }
                p.Chips(floor, u, 22, 340f, 980f, 5, 10f);
                if (u < 0.42f) { p.Burst(low1, 380f * Out(u / 0.07f) * (1f - 0.75f * Win(u, 0.10f, 0.40f)), t, Blue, 1f - Win(u, 0.28f, 0.42f), 5f); }
                p.Sparks(low1, u, 0.5f, Blue, 30, 420f, 1250f, 620f, 7, 9f);
                if (u < 0.55f) { p.Ball(low1, (50f + 150f * Out(u / 0.12f)) * Mathf.Pow(1f - Win(u, 0.16f, 0.56f), 0.9f), t, Blue); }
                p.Flash(low1, 0.45f * (1f - Win(u, 0f, 0.09f)));
            }, null, 39);
        }

        // purple speed streaks behind him, along the way he came: <been> = where he stood (x, y) and when (z)
        private static void Trail(VegetaKiPen low, List<Vector3> been, float t, float way, float al)
        {
            if (t < 0.33f || al <= 0.02f) { return; }
            low.Streaks(new Vector3(0.62f, 0.36f, 1f), new Vector3(0.47f, 0.16f, 0.90f));
            for (int i = 0; i < 9; i++)
            {
                float to = t - 0.02f - 0.03f * Rnd(i, 73), from = to - 0.10f - 0.09f * Rnd(i, 72);
                Vector2 by = new Vector2(-way * (-40f + 420f * Rnd(i, 71)), -(230f + 620f * (i + 0.5f) / 9f)) * (Normal * low.G), a = Been(been, from), b = Been(been, to);
                if (a.DistanceTo(b) > 4f * low.G) { low.Streak(a + by, b + by, 2.4f + 2.6f * Rnd(i, 74), al); }
            }
            low.Done();
        }

        private static Vector2 Been(List<Vector3> been, float t)
        {
            for (int i = been.Count - 1; i > 0; i--)
            {
                Vector3 a = been[i - 1], b = been[i];
                if (t >= a.Z) { return new Vector2(a.X, a.Y).Lerp(new Vector2(b.X, b.Y), Mathf.Clamp((t - a.Z) / Mathf.Max(0.0001f, b.Z - a.Z), 0f, 1f)); }
            }
            return new Vector2(been[0].X, been[0].Y);
        }

        // ------------------------------------------------------------ Super Perfect Cell: his aura from head to toe and thin strokes of ki that rise round him, all the time
        internal static Node2D Standing(Node parent, Sprite2D s, string name)
        {
            VegetaKiScene q = Around(parent, s, Forever, delegate (VegetaKiScene v, VegetaKiPen low, float now)
            {
                bool seen = s.IsVisibleInTree() && !s.HasMeta(VegetaMod.VegetaCode.Monsters.Cell.VegetaCellHurt.Fallen);
                v.Front.Root.Visible = seen; low.Root.Visible = seen;
                if (!seen) { return; }
                VegetaKiPen p = v.Front;
                float t = Turn(now) + 3f, g = v.G;
                Vector2 foot = On(s, 1086f, 1390f), mid = foot - new Vector2(0f, 182f * g);
                low.Flame(foot, t, 0.70f, 0f, false, 1.12f, 1f, GreenAura);
                p.Streaks(Green);
                for (int i = 0; i < 34; i++)
                {
                    if (Rnd(i, 6) <= 0.25f) { continue; }
                    float c = t / 1.5f + Rnd(i, 1), k = c % 1f, seed = Mathf.Floor(c) * 7f + i;
                    Vector2 at = mid + new Vector2((Rnd(seed, 2) - 0.5f) * 203f, (Rnd(seed, 3) - 0.5f) * 326.4f - 190f * k) * g;
                    p.Streak(at + new Vector2(Mathf.Sin(k * 5f + i) * 5f, 26f + 46f * Rnd(seed, 4)) * g, at + new Vector2(Mathf.Sin(k * 5f + i + 0.6f) * 5f * g, 0f), 2.2f + 2.6f * Rnd(seed, 5), Mathf.Sin(k * Mathf.Pi));
                }
                p.Done();
                p.Flame(foot, t, 0.50f, 0f, true, 1.12f, 1f, GreenAura);
            }, null, 1);
            if (q == null) { return null; }
            q.Front.Root.Name = name;
            return q.Front.Root;
        }

        private static VegetaKiScene s_surge19;

        internal static bool Surge19(Node layer, Sprite2D s, NCreature him, Func<Vector2> feet, Func<bool> strong, Func<bool> beaten)
        {
            const float tall = 376.7f, ws = 1.192f;
            float gone = -1f, on = 1f;
            VegetaKiScene before = s_surge19;
            s_surge19 = Around(layer, s, Forever, delegate (VegetaKiScene q, VegetaKiPen low, float now)
            {
                if (gone < 0f && beaten()) { gone = now; }
                float end = gone < 0f ? 1f : 1f - Win(now, gone, gone + 0.4f);
                if (end <= 0f) { q.Stop(); return; }
                if (now > 2.5f) { on += ((strong() ? 1f : 0f) - on) * 0.08f; Stay19(q, low, now, feet(), on * end, ws, tall); return; }
                float t = now;
                VegetaKiPen p = q.Front;
                float g = q.G, u = t - 0.16f, lv = Win(t, 0.10f, 0.22f) * (1f - (1f - Weaker) * Win(t, 1.25f, 1.65f)) * end, f = Bell(t, 0.20f, 0.20f) + 0.45f * Bell(t, 0.62f, 0.10f) + 0.45f * Bell(t, 0.98f, 0.10f);
                float big = 1f + 0.05f * Out(Win(t, 0.18f, 0.40f)) * (1f - VegetaKiPen.Soft(Win(t, 1.2f, 1.5f)));
                q.Grow(him, big);
                q.Move(him, new Vector2(u >= 0f && u < 0.5f ? 3f * (1f - u / 0.5f) * ((int)(u / 0.034f) % 2 == 1 ? 1f : -1f) : 0f, 0f));
                Vector2 foot = feet() + new Vector2(q.Side * 7.4f * g, 0f), mid = foot - new Vector2(0f, tall * 0.5f * g);
                if (u >= 0f && q.Once(0)) { VegetaKiScene.Shake(ShakeStrength.Medium, ShakeDuration.Normal); }
                low.Smoke(foot, u - 0.02f, 0.5f, 420f, 150f, 3f);
                if (u >= 0f && u < 0.46f) { float e = Out(u / 0.40f); low.Ring(foot + new Vector2(0f, 2f * g), 90f + 430f * e, 20f + 92f * e, t, 1f - Win(u, 0.16f, 0.45f), Gold19, 1.6f * (1f - 0.7f * Win(u, 0.08f, 0.45f))); }
                low.Flame(foot, t * 1.1f, lv, Mathf.Min(f, 1.2f), false, ws, 1f + 0.05f * Mathf.Min(f, 1f), VegetaKiBuffs.GoldAura, tall);
                if (u >= 0f && u < 0.22f) { p.Lit(s, 0.45f * (1f - Win(u, 0.02f, 0.22f)), Gold19); }
                p.Crawl(mid - new Vector2(0f, 15f * g), t, 8, 120f, 140f, 125f, 4.6f, Win(t, 0.18f, 0.24f) * (1f - Win(t, 1.05f, 1.25f)), Gold19, 2);
                p.Chips(foot, u, 14, 240f, 700f, 5, 8f);
                p.Flame(foot, t, lv * 0.75f, 0f, true, ws, 1f, VegetaKiBuffs.GoldAura, tall);
                p.Flash(mid, 0.35f * Win(t, 0.13f, 0.18f) * (1f - Win(t, 0.18f, 0.30f)));
            }, delegate { return Mathf.Max(0.05f, Mathf.Abs(s.GlobalScale.Y) / 0.3516f); });
            if (before != null && before.Alive) { before.Stop(); }
            return s_surge19 != null;
        }

        private const float Weaker = 0.58f;   // Cell's after his flare

        // the aura alone, round whatever picture he shows; it no longer holds or moves him
        private static void Stay19(VegetaKiScene q, VegetaKiPen low, float now, Vector2 feet, float on, float ws, float tall)
        {
            float t = Turn(now);
            Vector2 foot = feet + new Vector2(q.Side * 7.4f * q.G, 0f);
            low.Flame(foot, t * 1.1f, Weaker * on, 0f, false, ws, 1f, VegetaKiBuffs.GoldAura, tall);
            q.Front.Flame(foot, t, Weaker * 0.75f * on, 0f, true, ws, 1f, VegetaKiBuffs.GoldAura, tall);
        }
    }
}
