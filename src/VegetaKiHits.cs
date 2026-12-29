using System;
using System.Collections.Generic;
using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Vfx.Utilities;
using VegetaMod.VegetaCode.Characters;

namespace VegetaMod.VegetaCode.Presentation
{
    internal static class VegetaKiHits
    {
        private static float Win(float t, float a, float b) { return VegetaKiPen.Win(t, a, b); }
        private static float Out(float x) { return VegetaKiPen.Out(x); }
        private static float Soft(float x) { return VegetaKiPen.Soft(x); }
        private static float Rnd(float a, float b) { return VegetaKiPen.Rnd(a, b); }
        private static Vector2 Dir(float a) { return VegetaKiPen.Dir(a); }

        // ---- Ki Blast: .18 s from hand to enemy
        internal static void KiBlast(Node parent, Vector2 from, Vector2 to, float grow)
        {
            float way = (to - from).Angle();
            VegetaKiScene.Run(parent, null, 1f, 0.24f, false, delegate (VegetaKiScene s, float t)
            {
                float e = Win(t, 0f, 0.18f); e *= e;
                if (t < 0.18f) { s.Front.Shot(from, from.Lerp(to, e), 26f * (0.7f + 0.3f * Win(t, 0f, 0.06f)) * grow, t, VegetaKiPen.Orange, 8f); }
                s.Front.Muzzle(from, t, grow, t, VegetaKiPen.Orange, way);
            }, 26);
        }

        // ---- where a ki blast lands; <holder> stands on the spot
        internal static void Land(Node2D holder, float size, Vector3[] c)
        {
            VegetaKiScene.Run(holder, null, 1f, 0.40f, false, delegate (VegetaKiScene s, float t) { s.Front.Land(holder.GlobalPosition, t, size, t, c); }, 2);
        }

        // ---- Counter Blast: gathers for .15 s, then a ball to every enemy in .20 s
        internal static void CounterCharge(Node parent, Vector2 hand)
        {
            VegetaKiScene.Run(parent, null, 1f, 0.16f, false, delegate (VegetaKiScene s, float t)
            {
                if (t >= 0.15f) { return; }
                for (int i = 0; i < 14; i++)
                {
                    float late = 0.06f * Rnd(i, 1), p = Win(t, late, late + 0.09f), an = i * 0.45f + Rnd(i, 2) * 0.4f, r = 135f * (1f - p * p);
                    if (p > 0f && p < 1f) { s.Front.Comet(hand + Dir(an) * (r + 70f), hand + Dir(an) * r, 5.5f, t, VegetaKiPen.Violet, 12f, 1f, true); }
                }
                s.Front.Ball(hand, 38f * Out(Win(t, 0f, 0.14f)), t, VegetaKiPen.Violet);
            }, 27);
        }

        internal static void CounterMuzzle(Node parent, Vector2 hand, float side)
        {
            VegetaKiScene.Run(parent, null, 1f, 0.23f, false, delegate (VegetaKiScene s, float t) { s.Front.Muzzle(hand, t, 1.35f, t, VegetaKiPen.Violet, side < 0f ? Mathf.Pi : 0f); }, 27);
        }

        internal static void CounterBall(Node parent, Vector2 from, Vector2 to, Action landed)
        {
            VegetaKiScene.Run(parent, null, 1f, 0.60f, false, delegate (VegetaKiScene s, float t)
            {
                float e = Win(t, 0f, 0.20f); e *= e;
                if (t < 0.20f) { s.Front.Shot(from, from.Lerp(to, e), 38f, t, VegetaKiPen.Violet, 7.5f); return; }
                if (s.Once(0) && landed != null) { landed(); }
                s.Front.Land(to, t - 0.20f, 1.45f, t, VegetaKiPen.Violet);
            }, 26);
        }

        // ---- Big Bang Attack: only what was old round its ball: the flash at the hand, and the wave and sparks where it blows up (<fly> s later)
        internal static void BigBang(Node parent, Vector2 hand, Vector2 to, float floor, float size, float fly, Color? tint)
        {
            float side = to.X < hand.X ? -1f : 1f, way = (to - hand).Angle();
            Vector3[] c = VegetaKiPen.Cyan, r = VegetaKiMoves.Blue;
            if (tint.HasValue) { Vector3 g = new Vector3(tint.Value.R, tint.Value.G, tint.Value.B); c = r = new Vector3[] { g, g * 0.3f + new Vector3(0.7f, 0.7f, 0.7f) }; }
            VegetaKiScene.Run(parent, null, size, fly + 0.42f, false, delegate (VegetaKiScene s, float t)
            {
                float u = t - fly, e = Out(u / 0.40f), g = Win(u, 0.20f, 0.40f);
                if (u >= 0f) { s.Front.Ring(new Vector2(to.X, floor), 260f + 700f * e, 50f + 130f * e, t, 1f - g * g, r, 1.2f * (1f - 0.85f * Win(u, 0.05f, 0.40f))); }
            }, 25);
            VegetaKiScene.Run(parent, null, size, fly + 0.48f, false, delegate (VegetaKiScene s, float t)
            {
                s.Front.Muzzle(hand + new Vector2(20f * side * size, 0f), t, 2f, t, c, way);
                s.Front.Sparks(to, t - fly, 0.46f, c, 30, 520f, 1250f, 420f, 17, 10f, 0.07f);
            }, 28);
        }

        // ---- an enemy's ki punch; <holder> stands on his chest, <way> -1: thrown to the left
        internal static void Punch(Node2D holder, float size, Vector3[] c, float way)
        {
            VegetaKiScene.Run(holder, null, 1f, 0.34f, false, delegate (VegetaKiScene s, float u)
            {
                Vector2 v = holder.GlobalPosition;
                if (u < 0.13f) { s.Front.Arc(v + new Vector2(-190f * way, -6f), v + new Vector2(190f * way, 16f), Mathf.Min(1f, 0.35f + u / 0.09f), 17f * size, u, c, 16f, -14f * way, 1f - Win(u, 0.06f, 0.13f), false); }
                if (u < 0.26f) { float e = Out(u / 0.24f), g = Win(u, 0.08f, 0.24f); s.Front.Ring(v + new Vector2(20f * way, 0f), (24f + 34f * e) * size, (48f + 78f * e) * size, u, 1f - g * g, c, 1.3f * (1f - 0.85f * Win(u, 0.05f, 0.24f))); }
                s.Front.Boom(v, 46f * size, u, 0.30f, u, c);
                s.Front.Spray(v, u, 0.30f, c, 14, 280f, 680f, way < 0f ? Mathf.Pi : 0f, 1.1f, 420f, 31);
            }, 2);
        }

        internal static Func<Creature, Node2D> Junior(bool kick)
        {
            return delegate (Creature enemy)
            {
                Node2D holder = VegetaFxKi.HolderAtChest("VegetaKiJuniorHit", enemy);
                Vector3[] c = new Vector3[] { new Vector3(0.08f, 0.50f, 1f), new Vector3(0.66f, 0.92f, 1f) };
                try { if (kick) { JuniorKick(holder, c, -1f); } else { JuniorPunch(holder, c, -1f); } }
                catch (Exception ex) { VegetaLog.Caught(ex, "VegetaKiHits.Junior"); }   // the damage never waits for a picture
                return holder;
            };
        }

        // out of his fist, which is lower than the chest it hits
        private static void JuniorPunch(Node2D holder, Vector3[] c, float way)
        {
            const float size = 0.95f;
            VegetaKiScene.Run(holder, null, 1f, 0.34f, false, delegate (VegetaKiScene s, float u)
            {
                Vector2 v = holder.GlobalPosition;
                if (u < 0.13f) { s.Front.Arc(v + new Vector2(-165f * way, 65f), v + new Vector2(170f * way, -24f), Mathf.Min(1f, 0.35f + u / 0.09f), 17f * size, u, c, 16f, -10f * way, 1f - Win(u, 0.06f, 0.13f), false); }
                if (u < 0.26f) { float e = Out(u / 0.24f), g = Win(u, 0.08f, 0.24f); s.Front.Ring(v + new Vector2(20f * way, 0f), (24f + 34f * e) * size, (48f + 78f * e) * size, u, 1f - g * g, c, 1.3f * (1f - 0.85f * Win(u, 0.05f, 0.24f))); }
                s.Front.Boom(v, 46f * size, u, 0.30f, u, c);
                s.Front.Spray(v, u, 0.30f, c, 14, 280f, 680f, way < 0f ? Mathf.Pi : 0f, 1.1f, 420f, 31);
            }, 2);
        }

        // a crescent flies off his foot and bursts where it arrives, 0.05 s later
        private static void JuniorKick(Node2D holder, Vector3[] c, float way)
        {
            const float size = 1.08f, lands = 0.05f;
            VegetaKiScene.Run(holder, null, 1f, 0.40f, false, delegate (VegetaKiScene s, float t)
            {
                Vector2 chest = holder.GlobalPosition, v = chest + new Vector2(0f, -26f);
                if (t < 0.24f)
                {
                    float k = Out(Win(t, 0f, 0.10f)), a = 0.62f + 0.10f * k;
                    VegetaKiGogetaFx.Kick(s.Front, VegetaKiGogetaFx.Curve(chest + new Vector2(-279f * way, 28f), 128f + 142f * k, Mathf.Pi - a, Mathf.Pi + a, 9f + 10f * k, -way, 1f), t, Mathf.Min(1f, 0.5f + t / 0.06f), Win(t, 0.07f, 0.24f), c, 5f);
                }
                float u = t - lands;
                if (u < 0f) { return; }
                if (u < 0.26f) { float e = Out(u / 0.24f), g = Win(u, 0.08f, 0.24f); s.Front.Ring(v + new Vector2(22f * way, 0f), (20f + 30f * e) * size, (50f + 82f * e) * size, t, 1f - g * g, c, 1.2f * (1f - 0.85f * Win(u, 0.05f, 0.24f))); }
                s.Front.Boom(v, 46f * size, u, 0.32f, t, c);
                s.Front.Spray(v, u, 0.32f, c, 18, 320f, 780f, way < 0f ? 3.60f : -0.46f, 0.8f, 420f, 37);
            }, 2);
        }

        // ---- the co-op support ball: out of his hands at .30, with his mate at .72. <held>: the pose's own ball flies (<mark> shows it the way), else this draws it
        internal static void Support(Node parent, Sprite2D model, Vector2 hand, Vector2 palms, Vector2 to, float floor, float length, Vector3[] c, bool held, bool ape, Node2D mark)
        {
            VegetaKiScene.Run(parent, model, 0f, length, false, delegate (VegetaKiScene s, float t)
            {
                VegetaKiPen p = s.Front;
                float e = Soft(Win(t, 0.30f, 0.72f)), size = ape ? 44f : 34f, u = t - 0.72f;
                Vector2 from = hand.Lerp(palms, Win(t, 0.30f, 0.38f));
                float bow = -33f * 0.176f / 0.075f * (to.X < from.X ? -1f : 1f);
                Vector2 at = VegetaKiMoves.OnArc(from, to, bow * s.G, e);
                if (mark != null && GodotObject.IsInstanceValid(mark)) { mark.GlobalPosition = at; }
                if (t >= 0.05f && u < 0f)
                {
                    if (e > 0.03f) { p.Arc(from, to, e, size * 0.8f, t, c, 9f, bow, 1f, false); }
                    if (!held) { p.Ball(at, size * Out(Win(t, 0.05f, 0.28f)), t, c); }
                }
                if (u < 0f || u >= 0.75f) { return; }
                if (u < 0.3f) { p.Ball(to, 46f * (1f + 0.35f * Out(u / 0.12f)), t, c, Mathf.Max(0f, (u - 0.06f) / 0.22f) * 1.4f, 1f - Win(u, 0.2f, 0.3f)); }
                Vector2 foot = new Vector2(to.X, floor);
                for (int i = 0; i < 3; i++)
                {
                    float d = 0.14f * i, v = u - d, k = Out(v / 0.42f);
                    if (v < 0f || v >= 0.42f) { continue; }
                    p.Ring(foot - new Vector2(0f, (6f + 300f * k) * s.G), 118f - 34f * k, 30f - 8f * k, t + d * 7f, (1f - Win(v, 0.22f, 0.42f)) * Mathf.Min(1f, v / 0.04f), c, 1.25f * (1f - 0.6f * Win(v, 0.1f, 0.42f)));
                }
                p.Rise(foot, u, 0.75f, c, 26, 105f, 330f, 40);
            });
        }

        // ---- he runs up to the enemy and back: .13 s before the blow until .36 s after it
        private static float Close(float t, float hit) { return Out(Win(t, hit - 0.13f, hit)) * (1f - Soft(Win(t, hit + 0.36f, hit + 0.62f))); }

        private static float Way(VegetaKiScene s, Vector2 foe, float near) { return Mathf.Max(0f, (foe.X - s.Mid.X) * s.Side / s.G - near); }

        // ---- Disrupting Strike: rings that shut on the enemy, his ki torn out and dragged in
        internal static void Disrupt(Node parent, Sprite2D model, NCreature me, Vector2 foe)
        {
            float far = -1f;
            Vector3[] c = VegetaKiMoves.Purple;
            VegetaKiScene.Run(parent, model, 0f, 1.05f, false, delegate (VegetaKiScene s, float t)
            {
                VegetaKiPen p = s.Front;
                if (far < 0f) { far = Way(s, foe, 300f); }
                s.Move(me, new Vector2(far * s.Side * Close(t, 0.17f), 0f));
                float u = t - 0.17f;
                if (u < 0f) { return; }
                p.Boom(foe, 58f, u, 0.30f, t, c);
                for (int i = 0; i < 3; i++)
                {
                    float d = 0.13f * i, v = (u - 0.04f - d) / 0.30f;
                    if (v >= 0f && v < 1f) { p.Ring(foe, 185f - 135f * Soft(v), 150f - 108f * Soft(v), -t + d * 9f, Mathf.Min(1f, v / 0.18f) * (1f - Win(v, 0.85f, 1f)), c, 0.8f + 0.8f * v); }
                }
                for (int i = 0; i < 18; i++)
                {
                    float q = (u - 0.04f - 0.30f * Rnd(i, 1)) / 0.18f;
                    if (q <= 0f || q >= 1f) { continue; }
                    float r = 165f * (1f - q * q) + 18f;
                    Vector2 d = Dir(i * 2.4f) * new Vector2(1f, 0.8f) * s.G;
                    p.Comet(foe + d * (r + 80f), foe + d * r, 6f, t, c, 12f, 1f, true);
                }
                p.Boom(foe, 50f, u - 0.56f, 0.22f, t, c);
            });
        }

        // ---- Tamagami Number Two; when it kills, the ki of the kill comes to him in green
        internal static void Tamagami(Node parent, Sprite2D model, NCreature me, Vector2 foe, Creature target)
        {
            bool killed = false;
            float far = -1f;
            VegetaKiScene.Run(parent, model, 0f, 1.30f, false, delegate (VegetaKiScene s, float t)
            {
                VegetaKiPen p = s.Front;
                if (far < 0f) { far = Way(s, foe, 300f); }
                s.Move(me, new Vector2(far * s.Side * Close(t, 0.17f), 0f));
                float u = t - 0.17f;
                if (u >= 0f) { p.Land(foe, u, 1f, t, VegetaKiPen.Warm); p.Star(foe, 120f, u, 0.24f, VegetaKiPen.Warm, 0.3f); }
                if (t >= 0.4f && !killed) { killed = target != null && target.IsDead; }
                if (!killed) { return; }
                Vector2 to = new Vector2(s.Mid.X, s.Foot.Y - 180f * s.G);
                for (int i = 0; i < 6; i++)
                {
                    float q = (t - 0.42f - i * 0.05f) / 0.36f;
                    if (q > 0f && q < 1f) { p.Arc(foe, to, Soft(q), 10.5f, t + i, VegetaKiPen.Green, 26f, -(70f + 26f * (i % 3) * (i % 2 == 1 ? 1f : -1f))); }
                }
                float v = t - 0.74f, lv = Win(v, 0f, 0.10f) * (1f - Win(v, 0.22f, 0.42f));
                if (lv <= 0f) { return; }
                p.Ring(s.Foot, 60f + 110f * Out(v / 0.3f), 15f + 24f * Out(v / 0.3f), t, 1f - Win(v, 0.12f, 0.3f), VegetaKiPen.Green, 1.2f);
                p.Rise(s.Foot, v, 0.42f, VegetaKiPen.Green, 24, 95f, 340f, 60);
                p.Halo(s.Him, s.Mid, Vector2.One, 11.5f, lv * 1.1f, VegetaKiPen.Green);
            });
        }

        // the blow lands: everything stands still for a moment
        private static float Held(float u, float at, float stop) { return u < at ? u : u < at + stop ? at : u - stop; }

        // ---- Vicious Strike: guard, then one heavy blow at .31
        internal static void Vicious(Node parent, Sprite2D model, NCreature me, NCreature foeNode, Vector2 foe, float floor)
        {
            float far = -1f;
            VegetaKiScene.Run(parent, model, 0f, 1.10f, false, delegate (VegetaKiScene s, float t)
            {
                VegetaKiPen p = s.Front;
                if (far < 0f) { far = Way(s, foe, 255f); }
                float u = t - 0.31f, v = Held(u, 0.03f, 0.05f), r = s.Side > 0f ? 0.22f : Mathf.Pi - 0.22f, x = s.Side * s.G;
                s.Move(me, new Vector2(s.Side * (far * Close(t, 0.31f) + (u >= 0f ? 16f * Win(v, 0f, 0.05f) * (1f - Win(v, 0.1f, 0.3f)) : 0f)), 0f));
                if (u < 0f) { return; }
                s.Move(foeNode, new Vector2(s.Side * VegetaKiScene.Knock(v, 46f), 0f)); s.Squash(foeNode, 0.20f * (1f - Win(v, 0.05f, 0.22f)));
                if (s.Once(0)) { VegetaKiScene.Shake(ShakeStrength.Strong); }
                Vector2 ground = new Vector2(foe.X, floor);
                p.Smoke(ground, v - 0.01f, 0.62f, 250f, 150f, 2f);
                p.Air(foe + new Vector2(20f * x, 0f), v - 0.02f, 0.20f, 165f, r, 230f); p.Air(foe + new Vector2(20f * x, 0f), v - 0.06f, 0.18f, 115f, r, 170f);
                p.Lines(foe - new Vector2(0f, 6f * s.G), v, 0.26f, 100f, r, 22, 3, 8f);
                p.Slam(foe - new Vector2(14f * x, 6f * s.G), 104f, v, 0.22f, r, 11f, 2f);
                p.Chips(ground, v, 20, 260f, 820f, 5, 11f);
            });
        }

        private static readonly float[] ComboAt = { 0.21f, 0.29f, 0.37f };
        private static readonly float[][] ComboHit = { new float[] { -26f, -34f, -0.18f, 58f, 1.5f }, new float[] { 16f, 6f, 0.42f, 58f, 1.5f }, new float[] { -2f, -14f, 0.12f, 86f, 1.9f } };

        // ---- Combo Extender: left, right, and the last one hardest
        internal static void Combo(Node parent, Sprite2D model, NCreature me, NCreature foeNode, Vector2 foe, float floor)
        {
            float far = -1f;
            VegetaKiScene.Run(parent, model, 0f, 1.05f, false, delegate (VegetaKiScene s, float t)
            {
                VegetaKiPen p = s.Front;
                if (far < 0f) { far = Way(s, foe, 255f); }
                float knock = 0f, flat = 0f, push = 0f;
                for (int i = 0; i < 3; i++)
                {
                    float u = t - ComboAt[i];
                    if (i == 2 || t < ComboAt[2]) { knock += VegetaKiScene.Knock(u, i == 0 ? 12f : i == 1 ? 14f : 38f); }
                    if (u >= 0f) { flat = Mathf.Max(flat, 1f - Win(u, 0.02f, 0.10f)); }
                    if (t < ComboAt[2] + 0.05f) { push += 22f * (Out(Win(u, -0.035f, 0f)) - Win(u, 0f, 0.045f)); }
                }
                s.Move(me, new Vector2(s.Side * (far * Close(t, 0.17f) + push), 0f));
                if (t < ComboAt[0]) { return; }
                s.Move(foeNode, new Vector2(s.Side * knock, 0f)); s.Squash(foeNode, 0.13f * flat);
                Vector2 ground = new Vector2(foe.X, floor);
                p.Smoke(ground, t - ComboAt[2], 0.55f, 190f, 110f, 4f);
                for (int i = 0; i < 3; i++)
                {
                    float u = t - ComboAt[i];
                    if (u < 0f) { continue; }
                    float[] h = ComboHit[i];
                    bool last = i == 2;
                    float r = s.Side > 0f ? h[2] : Mathf.Pi - h[2];
                    Vector2 at = foe + new Vector2(h[0] * s.Side, h[1]) * s.G;
                    if (s.Once(i)) { VegetaKiScene.Shake(last ? ShakeStrength.Medium : ShakeStrength.Weak); }
                    if (last) { p.Air(at + new Vector2(20f * s.Side * s.G, 0f), u - 0.02f, 0.19f, 120f, r, 170f); }
                    p.Lines(at, u, last ? 0.22f : 0.17f, h[3] * 0.95f, r, last ? 18 : 12, 20 + i, last ? 7f : 5f);
                    p.Slam(at, h[3], u, last ? 0.19f : 0.13f, r, 30f + i * 5f, h[4]);
                    p.Chips(ground, u, last ? 13 : 4 + i, 220f, last ? 720f : 480f + 40f * i, 40 + i, 8.5f);
                }
            });
        }

        // ---- Interrogation: he runs in, one hard punch to the body at .17, coils, then an uppercut under the chin at .50
        internal static void Interrogation(Node parent, Sprite2D model, NCreature me, NCreature foeNode, Vector2 foe, float floor)
        {
            const float first = 0.17f, second = 0.50f;
            float far = -1f;
            VegetaKiScene.Run(parent, model, 0f, 1.25f, false, delegate (VegetaKiScene s, float t)
            {
                VegetaKiPen p = s.Front;
                if (far < 0f) { far = Way(s, foe, 0f); }
                float g = Held(t - first, 0.03f, 0.045f), u = t - second, v = Held(u, 0.03f, 0.045f), hop = 0f;
                float k = Out(Win(t, 0.05f, first)) * (1f - Soft(Win(t, second + 0.36f, second + 0.62f))), near = 236f - 106f * Soft(Win(t, second - 0.16f, second - 0.01f));
                float lift = u >= 0f ? 26f * (Out(Win(v, 0f, 0.07f)) - Soft(Win(v, 0.12f, 0.34f))) : 0f, push = g >= 0f && u < 0f ? 14f * Win(g, 0f, 0.05f) * (1f - Win(g, 0.08f, 0.2f)) : 0f;
                s.Move(me, new Vector2(s.Side * (Mathf.Max(0f, far - near) * k + push), -lift));
                if (g < 0f) { return; }
                if (u >= 0f) { float q = Mathf.Min(1f, v / 0.40f); hop = 4f * q * (1f - q); }
                s.Move(foeNode, new Vector2(s.Side * (u < 0f ? VegetaKiScene.Knock(g, 24f) : 22f * hop), -44f * hop));
                s.Squash(foeNode, u < 0f ? 0.17f * (1f - Win(g, 0.05f, 0.30f)) : -0.10f * (1f - Win(v, 0.05f, 0.3f)));
                Vector2 ground = new Vector2(foe.X, floor);
                float x = s.Side * s.G;
                if (u < 0f)
                {
                    float r0 = s.Side > 0f ? 0.05f : Mathf.Pi - 0.05f;
                    if (s.Once(0)) { VegetaKiScene.Shake(ShakeStrength.Weak); }
                    p.Lines(foe - new Vector2(0f, 4f * s.G), g, 0.18f, 64f, r0, 14, 5, 5.5f); p.Slam(foe - new Vector2(22f * x, 4f * s.G), 66f, g, 0.15f, r0, 23f, 1.6f);
                    return;
                }
                if (s.Once(1)) { VegetaKiScene.Shake(ShakeStrength.Strong); }
                float r = s.Side > 0f ? -1.22f : -Mathf.Pi + 1.22f;
                Vector2 at = foe - new Vector2(16f * x, 26f * s.G);
                p.Smoke(ground, v - 0.01f, 0.55f, 210f, 120f, 2f);
                p.Air(at + new Vector2(10f * x, -20f * s.G), v - 0.02f, 0.20f, 120f, r, 200f); p.Lines(at, v, 0.26f, 92f, r, 20, 13, 7.5f); p.Slam(at, 92f, v, 0.21f, r, 17f, 2f);
                p.Chips(ground, v, 15, 300f, 820f, 15, 10f);
            });
        }

        // ---- High Speed Impact: his afterimage runs through every one of them
        internal static void Speed(Node parent, Sprite2D model, List<Vector2> foes)
        {
            int n = Math.Min(foes.Count, 6);
            Vector2 home = Vector2.Zero, foot = Vector2.Zero;
            Vector3[] c = VegetaKiMoves.Gold;
            VegetaKiScene.Run(parent, model, 0f, 0.85f + 0.04f * n, false, delegate (VegetaKiScene s, float t)
            {
                VegetaKiPen p = s.Front;
                if (s.Once(0)) { home = s.Mid; foot = s.Foot; }
                for (int i = 0; i < n; i++)
                {
                    float late = 0.04f * i, st = (t - 0.06f - late) / 0.18f, v = t - 0.24f - late, e = Mathf.Min(1f, Out(st));
                    Vector2 stop = new Vector2(foes[i].X - 124f * s.Side * s.G, home.Y + foes[i].Y - (foot.Y - 180f * s.G)), way = stop - home;
                    if (st >= 0f && st < 1.9f)
                    {
                        for (int j = 0; j < 7; j++)
                        {
                            float q = e - j * 0.10f, al = (0.62f - 0.07f * j) * (1f - Win(st, 1f, 1.9f));
                            if (q <= 0f) { continue; }
                            Vector2 at = home + way * q;
                            if (j == 0) { p.Halo(s.Him, at, Vector2.One, 10f, 0.5f * al, c); }
                            p.Body(s.Him, at, Vector2.One, al, c, 0.25f + 0.09f * j);
                        }
                        p.Streaks(c);
                        for (int j = 0; j < 22; j++)
                        {
                            float q = e - 0.05f - 0.35f * Rnd(j, 1);
                            if (q <= 0f) { continue; }
                            Vector2 at = home + way * q + new Vector2(0f, (Rnd(j, 2) - 0.5f) * 300f * s.G);
                            float l = (90f + 190f * Rnd(j, 3)) * Win(st, 0f, 0.4f) * s.G;
                            p.Streak(at - way.Normalized() * l, at, 1.6f + 2.6f * Rnd(j, 4), (1f - Win(st, 0.9f, 1.8f)) * (0.5f + 0.5f * Rnd(j, 5)));
                        }
                        p.Done();
                    }
                    if (v >= 0f) { p.Land(foes[i], v, 1.05f, t, c); p.Star(foes[i], 170f, v, 0.26f, c, 0.1f); }
                }
            });
        }

        // ---- Great Ape Destruction: five rings of ki along the ground, nothing on their front
        internal static void ApeWaves(Node parent, Sprite2D model, Vector2 feet, List<Vector2> foes, float floor)
        {
            float far = feet.X;
            foreach (Vector2 q in foes) { if (Mathf.Abs(q.X - feet.X) > Mathf.Abs(far - feet.X)) { far = q.X; } }
            float dir = far >= feet.X ? 1f : -1f;
            VegetaKiScene.Run(parent, model, 0f, 1.30f, false, delegate (VegetaKiScene s, float t)
            {
                const float kg = 2.0706f;
                float reach = Mathf.Abs(far - feet.X) / s.G + 120f * kg, y0 = feet.Y - 4f * kg * s.G;
                for (int i = 0; i < 5; i++)
                {
                    float w = (t - 0.10f - i * 0.12f) / 0.45f;
                    if (w < 0f || w > 1f) { continue; }
                    float big = (0.5f + 0.6f * w) * kg * 64f;
                    s.Front.Ring(new Vector2(feet.X + dir * (60f * kg + reach * w) * s.G, y0 + (floor - y0) * w * 0.6f), 1.4f * 1.05f * big, 0.32f * 1.25f * big, t + i, Mathf.Min(1f, w / 0.08f) * (1f - Win(w, 0.75f, 1f)), VegetaKiMoves.Fire, 1.7f * (1f - 0.5f * Win(w, 0.6f, 1f)));
                    if (w > 0.3f && s.Once(i)) { VegetaKiScene.Shake(i == 4 ? ShakeStrength.Medium : ShakeStrength.Weak); }
                }
                if (t >= 0.44f) { foreach (Vector2 q in foes) { s.Front.Land(q, t - 0.44f, 1.3f, t, VegetaKiMoves.Fire); } }
            });
        }
    }
}
