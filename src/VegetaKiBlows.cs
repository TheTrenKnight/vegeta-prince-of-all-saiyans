using System;
using Godot;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Vfx.Utilities;

namespace VegetaMod.VegetaCode.Presentation
{
    internal static class VegetaKiBlows
    {
        private static readonly Vector3[] Air = { new Vector3(0.80f, 0.86f, 0.92f), new Vector3(1f, 1f, 1f) };
        private static readonly Vector3[] Pillar = { new Vector3(1f, 0.6136f, 0.15f), new Vector3(1f, 0.95f, 0.70f) };
        private static readonly Vector3 PillarDeep = new Vector3(1f, 0.50f, 0.06f);

        private static float Win(float t, float a, float b) { return VegetaKiPen.Win(t, a, b); }
        private static float Out(float x) { return VegetaKiPen.Out(x); }
        private static float Held(float u, float at, float stop) { return u < at ? u : u < at + stop ? at : u - stop; }
        private static float Turned(float side, float r) { return side > 0f ? r : Mathf.Pi - r; }

        // ---- the air his fist tears open, behind him; <fist>: how high it is on the screen
        internal static void Wind(Node parent, Sprite2D model, float fist)
        {
            VegetaKiScene.Run(parent, model, 0f, 0.15f, true, delegate (VegetaKiScene s, float t)
            {
                if (s.Back == null) { return; }
                float p = t / 0.15f, show = 1f - Win(p, 0.45f, 1f);
                s.Back.Streaks(Air);
                for (int i = 0; i < 5; i++)
                {
                    float dy = i == 0 ? -34f : i == 1 ? -15f : i == 2 ? 4f : i == 3 ? 21f : 40f, l = i == 0 ? 120f : i == 1 ? 190f : i == 2 ? 230f : i == 3 ? 150f : 95f, w = i == 0 ? 1.7f : i == 1 ? 2.6f : i == 2 ? 3.2f : i == 3 ? 2f : 1.5f;
                    float x = s.Mid.X + s.Side * (80f + 190f * Out(p) + 18f * (i % 2)) * s.G, y = fist + dy * 0.7f * s.G;
                    s.Back.Streak(new Vector2(x - s.Side * l * (1f - 0.5f * p) * s.G, y), new Vector2(x, y), w * 1.5f, show);
                }
                s.Back.Done();
            });
        }

        // ---- an ordinary punch lands; <edge>: the rim of the blow in another colour (Dirty Fireworks' violet)
        internal static void Punch(Node parent, Vector2 foe, float side, float unit, Vector3? edge)
        {
            float r = Turned(side, 0.10f);
            VegetaKiScene.Run(parent, null, unit, 0.20f, false, delegate (VegetaKiScene s, float u)
            {
                s.Front.Lines(foe, u, 0.19f, 58.9f, r, 12, 51, 5f);
                s.Front.Slam(foe, 62f, u, 0.15f, r, 60f, 1.5f, edge);
            }, 33);
        }

        // ---- Powerful Overhand Strike: three swings down over the top, the last one hardest. They land .07, .28 and .49 s after the start, in step with his three punches.
        internal const float OverhandLead = 0.07f;

        internal static void Overhand(Node parent, Sprite2D model, NCreature foeNode, Vector2 foe, float floor)
        {
            VegetaKiScene.Run(parent, model, 0f, 1.29f, false, delegate (VegetaKiScene s, float t)
            {
                VegetaKiPen p = s.Front;
                float knock = 0f, flat = 0f, end = t - OverhandLead - 0.42f, x = s.Side * s.G;
                for (int i = 0; i < 3; i++)
                {
                    float u = t - OverhandLead - 0.21f * i;
                    knock += VegetaKiScene.Knock(u, i < 2 ? 14f : 34f);
                    if (u >= 0f) { flat = Mathf.Max(flat, 1f - Win(u, 0.02f, 0.12f)); }
                }
                s.Move(foeNode, new Vector2(s.Side * knock, 0f)); s.Squash(foeNode, (end < 0f ? 0.08f : 0.24f) * flat);
                Vector2 ground = new Vector2(foe.X, floor);
                p.Smoke(ground, end - 0.01f, 0.60f, 235f, 130f, 6f);
                for (int i = 0; i < 3; i++)
                {
                    bool last = i == 2;
                    float u = t - OverhandLead - 0.21f * i, v = last ? Held(u, 0.03f, 0.04f) : u, r = Turned(s.Side, 1.05f);
                    if (u >= -0.07f && u < 0.10f) { p.Sweep(foe + new Vector2(-92f * x, 22f * s.G), last ? 150f : 118f, -2.35f, 2.15f * Out(Win(u, -0.07f, 0f)), last ? 17f : 10f, 1f - Win(u, 0f, 0.10f), s.Side, new Vector3(1f, 0.985f, 0.94f), 0.92f); }
                    if (u < 0f) { continue; }
                    if (s.Once(i)) { VegetaKiScene.Shake(last ? ShakeStrength.Strong : ShakeStrength.Weak); }
                    Vector2 at = foe + new Vector2((i == 0 ? 4f : i == 1 ? -10f : -4f) * x, (i == 0 ? -26f : i == 1 ? -16f : -20f) * s.G);
                    if (last) { p.Air(foe + new Vector2(0f, 30f * s.G), v - 0.02f, 0.18f, 130f, Turned(s.Side, 1.35f), 60f); }
                    p.Lines(at, v, last ? 0.24f : 0.17f, last ? 92f : 58f, r, last ? 20 : 11, 60 + i, last ? 7.5f : 5f);
                    p.Slam(at, i == 0 ? 60f : last ? 98f : 62f, v, last ? 0.21f : 0.13f, r, 70f + i * 5f, last ? 1.9f : 1.5f);
                    p.Chips(ground, v, last ? 17 : 3 + i, 220f, last ? 800f : 420f + 40f * i, 80 + i, last ? 10.5f : 8f);
                }
            }, 33);
        }

        // ---- All Out Attack: one heavy blow, and his ki goes up through the enemy as a pillar
        internal static void AllOut(Node parent, Sprite2D model, NCreature foeNode, Vector2 foe, float floor)
        {
            VegetaKiScene.Run(parent, model, 0f, 0.82f, false, delegate (VegetaKiScene s, float u)
            {
                VegetaKiPen p = s.Front;
                float v = Held(u, 0.03f, 0.04f), w = v - 0.02f, t = u + 0.17f, r = Turned(s.Side, 0.05f), x = s.Side * s.G;
                Vector2 ground = new Vector2(foe.X, floor + 4f * s.G);
                s.Move(foeNode, new Vector2(s.Side * VegetaKiScene.Knock(v, 30f), 0f)); s.Squash(foeNode, 0.18f * (1f - Win(v, 0.05f, 0.20f)));
                if (s.Once(0)) { VegetaKiScene.Shake(ShakeStrength.Strong); }
                if (w >= 0f)
                {
                    float up = Out(w / 0.10f), fade = 1f - Mathf.Pow(Win(w, 0.24f, 0.42f), 1.3f), k = 1.12f - 0.75f * Win(w, 0.14f, 0.42f), high = 620f * up;
                    if (up > 0.02f && fade > 0f)
                    {
                        Flame(p, ground, s.G, new float[] { -30f, 0f, 9f, -62f, 0.1375f, 17f, -66f, 0.33f, 12f, -48f, 0.55f, 0f }, high, k, t, fade, 2f);
                        Flame(p, ground, s.G, new float[] { 30f, 0f, 9f, 62f, 0.155f, 17f, 66f, 0.372f, 12f, 48f, 0.62f, 0f }, high, k, t, fade, 4f);
                        Flame(p, ground, s.G, new float[] { 0f, -0.013f, 30f, 4f, 0.2f, 50f, -5f, 0.5f, 43f, 3f, 0.8f, 26f, 0f, 1f, 0f }, high, k, t, fade, 1f);
                    }
                    float e = Out(w / 0.30f), g = Win(w, 0.10f, 0.34f);
                    if (w < 0.34f) { p.Ring(ground, 56f + 190f * e, 14f + 36f * e, t, 1f - g * g, VegetaKiPen.Orange, 1.4f * (1f - 0.85f * Win(w, 0.06f, 0.34f))); }
                    p.Spray(ground - new Vector2(0f, 40f * s.G), w, 0.50f, VegetaKiPen.Orange, 30, 380f, 1050f, -Mathf.Pi / 2f, 0.42f, 620f, 91, 7.5f, 0.06f);
                }
                p.Lines(foe - new Vector2(10f * x, 6f * s.G), v, 0.22f, 88f, r, 18, 22, 7f);
                p.Slam(foe - new Vector2(14f * x, 6f * s.G), 92f, v, 0.19f, r, 24f, 1.9f);
                p.Chips(ground, v, 12, 260f, 760f, 25, 10f);
            }, 33);
        }

        // one tongue of the pillar; <q>: x, how far up (1 = the top), half width, point by point
        private static void Flame(VegetaKiPen p, Vector2 ground, float g, float[] q, float high, float wide, float t, float fade, float seed)
        {
            Vector3[] way = new Vector3[q.Length / 3];
            for (int i = 0; i < way.Length; i++) { way[i] = new Vector3(ground.X + q[i * 3] * g, ground.Y - q[i * 3 + 1] * high * g, q[i * 3 + 2] * wide); }
            p.Blade(way, t, 1f, 0f, fade, seed, 1f, Pillar, PillarDeep);
        }

        // ---- the Saibaman goes off at <at>; <lobes>: dx, dy, delay of the smaller bursts round the big one
        internal static void Saibaman(Node parent, Vector2 at, float floor, float unit, float side, float[][] lobes)
        {
            VegetaKiScene.Run(parent, null, unit, 0.90f, false, delegate (VegetaKiScene s, float u)
            {
                VegetaKiPen p = s.Front;
                float t = u + 0.30f, e = Out(u / 0.34f), g = Win(u, 0.12f, 0.36f);
                Vector2 ground = new Vector2(at.X, floor);
                if (s.Once(0)) { VegetaKiScene.Shake(ShakeStrength.Strong); }
                p.Smoke(ground, u - 0.04f, 0.80f, 300f, 210f, 9f);
                p.Smoke(at + new Vector2(0f, 20f * s.G), u - 0.10f, 0.78f, 190f, 230f, 12f);
                if (u < 0.36f) { p.Ring(ground, 80f + 250f * e, 20f + 44f * e, t, 1f - g * g, VegetaKiMoves.Fire, 1.5f * (1f - 0.85f * Win(u, 0.06f, 0.36f))); }
                foreach (float[] l in lobes) { p.Boom(at + new Vector2(l[0] * 1.05f * side, l[1]) * s.G, 62f, u - l[2], 0.42f, t + l[2] * 30f, VegetaKiMoves.Fire); }
                p.Boom(at - new Vector2(0f, 6f * s.G), 128f, u, 0.46f, t, VegetaKiMoves.Fire);
                p.Spray(at, u, 0.55f, VegetaKiMoves.Fire, 34, 360f, 1050f, -1.3f, 3f, 560f, 71, 9f, 0.06f);
                p.Chips(ground, u, 14, 260f, 780f, 27, 10f);
            }, 36);
        }
    }
}
