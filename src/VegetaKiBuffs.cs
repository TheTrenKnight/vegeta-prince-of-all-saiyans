using System;
using Godot;
using VegetaMod.VegetaCode.Characters;

namespace VegetaMod.VegetaCode.Presentation
{
    internal static class VegetaKiBuffs
    {
        internal static readonly Vector3[] GoldAura = Five(1f, 0.60f, 0.04f, 1f, 0.88f, 0.28f, 1f, 1f, 0.86f, 1f, 0.74f, 0.16f, 0f, 0.12f, 0.20f);
        internal static readonly Vector3[] VioletAura = Five(0.42f, 0.05f, 0.85f, 0.80f, 0.28f, 1f, 1f, 0.86f, 1f, 0.58f, 0.14f, 1f, 0.12f, 0.20f, 0f);
        internal static readonly Vector3[] Violet = { new Vector3(0.70f, 0.22f, 1f), new Vector3(0.92f, 0.74f, 1f) };
        internal static readonly Vector3[] Pale = { new Vector3(0.45f, 0.80f, 1f), new Vector3(0.88f, 0.97f, 1f) };
        internal static readonly Vector3[] Blood = { new Vector3(1f, 0.10f, 0.08f), new Vector3(1f, 0.62f, 0.45f) };
        private const float Start = 0.05f;   // the poses show a moment after the card
        private const float KG = 0.176f / 0.085f;

        internal static Vector3[] Five(float a, float b, float c, float d, float e, float f, float g, float h, float i, float j, float k, float l, float m, float n, float o)
        {
            return new Vector3[] { new Vector3(a, b, c), new Vector3(d, e, f), new Vector3(g, h, i), new Vector3(j, k, l), new Vector3(m, n, o) };
        }

        private static float Win(float t, float a, float b) { return VegetaKiPen.Win(t, a, b); }
        private static float Out(float x) { return VegetaKiPen.Out(x); }
        private static float Soft(float x) { return VegetaKiPen.Soft(x); }
        private static float Rnd(float a, float b) { return VegetaKiPen.Rnd(a, b); }

        private static float Env(float u, float a, float b, float f)
        {
            return u < a || u > b + f ? 0f : u < a + f ? (u - a) / f : u > b ? 1f - (u - b) / f : 1f;
        }

        private static Color Tint(float r, float g, float b, float k) { return new Color(1f + (r - 1f) * k, 1f + (g - 1f) * k, 1f + (b - 1f) * k, 1f); }

        internal static void Play(Node parent, Sprite2D model, string kind)
        {
            Action<VegetaKiScene, float> move = null;
            if (kind == "ignorance") { move = Ignorance; }
            else if (kind == "spirit") { move = Spirit; }
            else if (kind == "beerus") { move = Beerus; }
            else if (kind == "senzu") { move = Senzu; }
            else if (kind == "pride") { Pride(parent, model); return; }
            if (move == null) { return; }
            VegetaKiScene run = VegetaKiScene.Run(parent, model, 0f, 1.35f, true, delegate (VegetaKiScene s, float t) { if (s.HimThere) { move(s, t + Start); } });
            if (run != null) { run.After = delegate { if (GodotObject.IsInstanceValid(model)) { model.SelfModulate = Colors.White; } }; }
        }

        // ---- Ignorance: a dome of ki swells round him, pulses twice, and streams off upwards
        private static void Ignorance(VegetaKiScene s, float t)
        {
            VegetaKiPen p = s.Front;
            if (t < 0.10f) { return; }
            Vector3[] c = VegetaKiMoves.Gold;
            float beat = Mathf.Sin(Mathf.Clamp(t - 0.45f, 0f, 1f) * Mathf.Pi * 4f), g = Out(Win(t, 0.10f, 0.45f)), pu = 1f + 0.06f * beat, o = Win(t, 0.86f, 1.02f), k = t < 0.95f ? Mathf.Max(0f, beat) : 0f;
            float rx = 128f * 0.62f * KG * (0.35f + 0.65f * g) * pu + 36f * o, ry = 128f * 0.78f * KG * (0.35f + 0.65f * g) * pu + 42f * o, on = Mathf.Min(1f, (t - 0.10f) / 0.08f) * (1f - o);
            Vector2 at = s.Foot - new Vector2(0f, 90f * KG * s.G);
            p.Shell(at, rx, ry, t, on, c, 0.55f * k);
            p.Ring(s.Foot, rx * 1.02f, rx * 0.24f, t, on * 0.9f, c);
            float u = t - 0.86f;
            if (u < 0f || u >= 0.36f) { return; }
            p.Streaks(c);
            for (int i = 0; i < 30; i++)
            {
                float an = i * 2.4f, q = 0.75f + 0.25f * Rnd(i, 1), v = u / (0.22f + 0.14f * Rnd(i, 2));
                if (v >= 1f) { continue; }
                Vector2 z = at + new Vector2(Mathf.Cos(an) * rx * q, Mathf.Sin(an) * ry * q - 190f * Out(v)) * s.G;
                p.Streak(z + new Vector2(0f, (22f + 38f * Rnd(i, 3)) * s.G), z, 1.8f + 2.2f * Rnd(i, 4), 1f - v);
            }
            p.Done();
        }

        // ---- Spiritual Body: his spirit steps out of him to both sides
        private static void Spirit(VegetaKiScene s, float t)
        {
            float e = Env(t, 0.10f, 0.70f, 0.15f), d = 24f * KG * Mathf.Clamp((t - 0.15f) / 0.5f, 0f, 1f), al = 1f - 0.38f * e + 0.05f * e * Mathf.Sin(t * 50f);
            for (int j = 0; j < 4; j++)
            {
                bool o = j > 1;
                float v = e * (o ? 0.42f : 0.62f);
                if (v <= 0.02f) { continue; }
                Vector2 at = s.Mid + new Vector2((j % 2 == 0 ? -1f : 1f) * d * (o ? 1.15f : 0.62f) * s.G, 0f);
                s.Back.Halo(s.Him, at, Vector2.One, 6f, 0.75f * v, Pale);
                s.Back.Body(s.Him, at, Vector2.One, v, Pale, 0f, 1f);
            }
            s.Him.SelfModulate = new Color(1f, 1f, 1f, al);
            s.Back.Halo(s.Him, s.Mid, Vector2.One, 8f, 1.1f * e, Pale);
            s.Front.Lit(s.Him, 0.42f * e * al, Pale);
            s.Front.Wisps(s.Him, t, e, Pale, 1f, 95f);
            if (t > 0.12f) { s.Front.Rise(s.Foot, t - 0.12f, 0.95f, Pale, 22, 120f, 360f, 70); }
        }

        // ---- Beerus's Wisdom: a god's violet ki over all of him, from under his boots to over his hair; it flares twice
        private static void Beerus(VegetaKiScene s, float t)
        {
            float e = Env(t, 0.08f, 0.80f, 0.2f), f = Mathf.Max(0f, Mathf.Sin(Mathf.Pi * Win(t, 0.10f, 0.45f))) + 0.7f * Mathf.Max(0f, Mathf.Sin(Mathf.Pi * Win(t, 0.48f, 0.80f)));
            Vector2 foot = s.Foot + new Vector2(0f, 26f * s.G);
            s.Back.Aura(foot, t, e, 0.9f * f, false, 1.24f, 1.06f, VioletAura);
            s.Back.Halo(s.Him, s.Mid, Vector2.One, 7f, 0.8f * e, Violet);
            s.Front.Lit(s.Him, 0.10f * e + 0.10f * f * e, Violet);
            s.Front.Aura(foot, t, e * 0.75f, 0f, true, 1.24f, 1.06f, VioletAura);
            if (t > 0.12f) { s.Front.Rise(s.Foot + new Vector2(0f, 8f * s.G), t - 0.12f, 1f, Violet, 30, 170f, 430f, 80); }
        }

        // ---- Senzu Bean: healing rings climb him
        private static void Senzu(VegetaKiScene s, float t)
        {
            float e = Env(t, 0.08f, 0.80f, 0.2f);
            Vector3[] c = VegetaKiPen.Green;
            s.Back.Halo(s.Him, s.Mid, Vector2.One, 8f, 0.95f * e, c);
            s.Him.SelfModulate = Tint(0.72f, 1.25f, 0.78f, 0.7f * e);
            s.Front.Wisps(s.Him, t, 0.75f * e, c, 3f, 60f);
            for (int i = 0; i < 4; i++)
            {
                float d = 0.10f + 0.16f * i, v = t - d;
                if (v < 0f || v >= 0.46f) { continue; }
                float k = v / 0.46f, r = 104f - 26f * k;
                s.Front.Ring(s.Foot - new Vector2(0f, (2f + 345f * Soft(k)) * s.G), r, r * 0.25f, t + d * 8f, Mathf.Min(1f, v / 0.05f) * (1f - Win(k, 0.62f, 1f)), c, 1.25f * (1f - 0.5f * k));
            }
            if (t > 0.12f) { s.Front.Rise(s.Foot, t - 0.12f, 1f, c, 30, 115f, 400f, 90); }
        }

        // ---- Wounded Pride: his anger breaks out along the ground and out of him in sharp bits
        private static void Pride(Node parent, Sprite2D model)
        {
            Vector2 shaken = Vector2.Zero;
            VegetaKiScene run = VegetaKiScene.Run(parent, model, 0f, 1.05f, true, delegate (VegetaKiScene s, float time)
            {
                if (!s.HimThere) { return; }
                float t = time + Start, f = Env(t, 0.05f, 0.12f, 0.12f), g = Env(t, 0.05f, 0.30f, 0.45f);
                // his offset is moved by a little and taken back (in his picture's own pixels)
                Vector2 want = t < 0.35f ? new Vector2(Mathf.Sin(t * 90f) * 2.5f * s.G / Mathf.Max(0.0001f, Mathf.Abs(model.GlobalScale.Y)), 0f) : Vector2.Zero;
                model.Offset += want - shaken; shaken = want;
                for (int i = 0; i < 2; i++)
                {
                    float d = 0.12f * i, v = t - 0.08f - d, e = Out(v / 0.45f), k = i == 0 ? 1f : 0.75f;
                    if (v >= 0f && v < 0.5f) { s.Back.Ring(s.Foot - new Vector2(0f, 6f * s.G), (56f + 215f * e) * k, (14f + 52f * e) * k, t + d * 9f, 1f - Win(v, 0.28f, 0.5f), Blood, 1.5f * (1f - 0.7f * Win(v, 0.12f, 0.5f))); }
                }
                s.Back.Halo(s.Him, s.Mid, Vector2.One, 8f, 1.25f * Mathf.Max(f, g * 0.8f), Blood);
                s.Him.SelfModulate = Tint(1.5f, 0.45f, 0.42f, f);
                s.Front.Lit(s.Him, 0.22f * f, Blood);
                s.Front.Wisps(s.Him, t, g, Blood, 5f, 80f);
                float u = t - 0.06f;
                s.Front.Streaks(Blood);
                for (int i = 0; i < 20; i++)
                {
                    float v = u - 0.03f * Rnd(i, 1), all = 0.26f + 0.16f * Rnd(i, 2);
                    if (v < 0f || v >= all) { continue; }
                    float an = -Mathf.Pi * (i + 0.5f) / 20f + (Rnd(i, 3) - 0.5f) * 0.2f, r = 175f + 240f * Out(v / all), l = (40f + 50f * Rnd(i, 4)) * (1f - v / all);
                    Vector2 way = VegetaKiPen.Dir(an), z = s.Foot + new Vector2(way.X * r * 0.85f, way.Y * r - 120f) * s.G;
                    s.Front.Streak(z - way * l * s.G, z, 2.4f + 2.6f * Rnd(i, 5), 1f - v / all);
                }
                s.Front.Done();
            });
            if (run != null) { run.After = delegate { if (GodotObject.IsInstanceValid(model)) { model.SelfModulate = Colors.White; model.Offset -= shaken; } }; }
        }

        // ---- the card trick: a ball of ki bursts into five cards of ki, they fan out, turn over and shoot down to the hand of cards
        internal static void Cards(Node parent, Sprite2D model, Vector2 hand, Vector2 sink, bool held)
        {
            Vector3[] c = VegetaKiMoves.Gold;
            VegetaKiScene.Run(parent, model, 0f, 1.30f, false, delegate (VegetaKiScene s, float t)
            {
                VegetaKiPen p = s.Front;
                if (t < 0.12f && !held) { p.Ball(hand, 30f * Out(Win(t, 0f, 0.10f)), t, c); }
                float u = t - 0.10f, k = KG * s.G;
                if (u >= 0f && u < 0.32f)
                {
                    p.Burst(hand, 62f * Out(u / 0.05f) * (1f - 0.8f * Win(u, 0.05f, 0.15f)), t, c, 1f - Win(u, 0.07f, 0.15f), 3f);
                    p.Sparks(hand, u, 0.30f, c, 16, 240f, 560f, 320f, 9, 5.5f);
                }
                for (int i = 0; i < 5; i++)
                {
                    float an = Mathf.DegToRad(-60f + 30f * i), tilt = an * 0.6f, over = i * 0.05f;
                    Vector2 spot = hand + new Vector2(Mathf.Sin(an) * 62f, -Mathf.Cos(an) * 62f - 14f) * k;
                    if (t >= 0.10f && t < 0.40f)
                    {
                        float q = (t - 0.10f) / 0.30f, e = 1f - Mathf.Pow(1f - q, 3f);
                        Vector2 at = hand.Lerp(spot, e);
                        if (t < 0.34f) { p.Streaks(c); p.Streak(hand.Lerp(spot, Mathf.Max(0f, e - 0.45f)), at, 5f, 0.8f * (1f - q)); p.Done(); }
                        p.Card(at, Mathf.Lerp(Mathf.Pi * 0.8f * (i % 2 == 0 ? 1f : -1f), tilt, e), (0.25f + 0.4f * e) * KG, Mathf.Min(1f, q * 3f), t, i, c, 1f);
                    }
                    else if (t >= 0.40f && t < 0.70f + over)
                    {
                        float turn = t < 0.70f ? Mathf.Abs(Mathf.Cos(Mathf.Pi * Win(t, 0.42f + i * 0.04f, 0.60f + i * 0.04f))) : 1f;
                        p.Card(spot + new Vector2(0f, 2.5f * k * Mathf.Sin(t * 14f + i)), tilt, 0.65f * KG, 1f, t, i, c, turn);
                    }
                    else
                    {
                        float q = (t - 0.70f - over) / 0.32f, e = q * q;
                        if (q < 0f || q > 1f) { continue; }
                        Vector2 at = spot.Lerp(sink, e);
                        p.Comet(spot, at, 17f * (1f - 0.3f * e), t + i, c, 15f, 0.95f);
                        p.Card(at, Mathf.Lerp(tilt, -0.6f, e), 0.65f * (1f - 0.6f * e) * KG, 1f - Win(q, 0.92f, 1f), t, i, c, 1f);
                    }
                }
            });
        }

        // ---- a form runs out: his aura in that form's own colour gutters like a flame without air, then the last of it slips off him
        internal static void PowerDown(Node parent, Sprite2D model, string form)
        {
            const float swap = 0.46f;
            Vector3[] aura = VegetaKiAura.Gold, c = VegetaKiMoves.Gold;
            Colours(form, ref aura, ref c);
            VegetaKiScene.Run(parent, model, 0f, 1.30f, true, delegate (VegetaKiScene s, float t)
            {
                if (!s.HimThere) { return; }
                Vector2 foot = s.Foot + new Vector2(0f, 24f * s.G);
                float light = Win(t, swap - 0.10f, swap) * (1f - Win(t, swap + 0.02f, swap + 0.30f));
                if (t < swap)
                {
                    float k = Win(t, 0f, swap), z = 1f - 0.55f * k, up = Mathf.Abs(Mathf.Sin(t * 31f + Mathf.Sin(t * 13f) * 2f)), lv = (1f - 0.45f * k) * (0.45f + 0.55f * up), wide = (0.95f * z + 0.05f) * 1.28f, high = 1.10f * (0.45f + 0.55f * z);
                    s.Back.Him = s.Front.Him = s.Him;
                    bool god = s.Back.GodFlame(VegetaGodKiAura.KindOf(form), foot, t, lv, 0.5f * up * (1f - k));
                    if (!god) { s.Back.Flame(foot, t, lv, 0.5f * up * (1f - k), false, wide, high * (0.80f + 0.20f * up), aura); }
                    s.Front.Lit(s.Him, light, c);
                    if (!god) { s.Front.Flame(foot, t, lv * 0.7f, 0f, true, wide, high, aura); }
                }
                else { s.Front.Lit(s.Him, light, c); }
                s.Back.Halo(s.Him, s.Mid, Vector2.One, 9f, 1.3f * light + (t < swap ? 0.25f : 0f), c);
                float u = t - swap + 0.04f;
                if (u < 0f || u >= 0.85f) { return; }
                s.Front.Wisps(s.Him, t, (1f - Win(u, 0.10f, 0.42f)) * Win(u, 0f, 0.06f), c, 2f, 110f);
                s.Front.Streaks(c);
                for (int i = 0; i < 34; i++)
                {
                    float v = u - 0.30f * Rnd(i, 1), all = 0.34f + 0.20f * Rnd(i, 2);
                    if (v < 0f || v >= all) { continue; }
                    float q = v / all;
                    Vector2 at = s.Foot + new Vector2((Rnd(i, 3) - 0.5f) * 190f + (Rnd(i, 4) - 0.5f) * 60f * q, -(40f + 280f * Rnd(i, 5) + 230f * Out(q))) * s.G;
                    s.Front.Streak(at + new Vector2(0f, (26f + 40f * Rnd(i, 6)) * (1f - 0.6f * q) * s.G), at, 1.6f + 2.2f * Rnd(i, 7), 1f - q);
                }
                s.Front.Done();
                float e = Out(u / 0.4f);
                s.Front.Ring(s.Foot - new Vector2(0f, 4f * s.G), 60f + 130f * e, 14f + 30f * e, t, 1f - Win(u, 0.14f, 0.40f), c, 1.2f * (1f - 0.7f * Win(u, 0.08f, 0.4f)));
            });
        }

        // the forms' own aura colours (VegetaAura.LookFor); the gold forms keep the gold set
        private static void Colours(string form, ref Vector3[] aura, ref Vector3[] c)
        {
            string main = null, edge = null;
            if (form == "_super_saiyan_4") { aura = VegetaKiAura.Fourth; main = "fff200"; edge = "ffc400"; }
            else if (form == "_super_saiyan_god") { aura = VegetaKiAura.God; main = "ff3a2a"; edge = "ff1a5a"; }
            else if (form == "_super_saiyan_blue") { aura = VegetaKiAura.Blue; main = "40f2ff"; edge = "00a6ff"; }
            else if (form == "_super_saiyan_blue_evolved") { aura = VegetaKiAura.Evolved; main = "5a6dff"; edge = "2e2fe0"; }
            else if (form == "_ultra_ego") { aura = VegetaKiAura.Ego; main = "d58cff"; edge = "a040ff"; }
            else if (form == "_ultra_ego_destroyer") { aura = VegetaKiAura.Destroyer; main = "b44dff"; edge = "7a12d6"; }
            if (main == null) { return; }
            Color cm = new Color(main), ce = new Color(edge);
            Vector3 m = new Vector3(cm.R, cm.G, cm.B), e = new Vector3(ce.R, ce.G, ce.B), one = Vector3.One;
            c = new Vector3[] { e * 0.45f + m * 0.55f, m * 0.45f + one * 0.55f };
        }
    }
}
