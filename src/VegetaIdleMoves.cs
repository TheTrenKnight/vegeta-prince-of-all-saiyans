using System;
using System.Collections.Generic;
using Godot;

namespace VegetaMod.VegetaCode.Characters
{
    // Only numbers here: VegetaIdle hands them to its shader.
    public static class VegetaIdleMoves
    {
        public sealed class Part
        {
            public int Kind;
            public float Length = 9f, Least, Most;
            public float[] Num, Spot, Flown, CutBox, JawBox, Tail;
            public string Limbs = "", Face = "", Flow = "", Cut = "", Jaw = "";
        }

        // everything the shader needs for one moment
        public sealed class Pose
        {
            public readonly Vector4[] Turn = new Vector4[4];                    // about x y, how far (radians), how much bigger; one per colour of the weight picture
            public readonly Vector2[] Shift = new Vector2[4];
            public float Lid = -1f, Face, Mouth, Laugh;                         // lids: -1 = his usual blinks
            public Vector4 Skull, Surge;                                        // the ape's head: about x y, how far | the wave in Super Saiyan 3's hair: middle x y, strength, where it is
            public Vector3 Hop;                                                 // up, his feet's line, how squashed
            public Vector2 Jaw;
            public bool TailMoves;
            public Vector4[] Tail;
            public void Rest()
            {
                for (int i = 0; i < 4; i++) { Turn[i] = Vector4.Zero; Shift[i] = Vector2.Zero; }
                Lid = -1f; Face = 0f; Mouth = 0f; Laugh = 0f; Skull = Vector4.Zero; Surge = Vector4.Zero; Hop = Vector3.Zero; Jaw = Vector2.Zero; TailMoves = false;
            }
        }

        private static readonly float[] Taps = { 3.25f, 3.67f, 4.09f, 5.25f, 5.67f, 6.09f };
        private static readonly float[] QuickTaps = { 1.6f, 1.95f, 2.3f, 2.65f, 3.0f, 5.3f, 5.65f, 6.0f };

        private static float S(float a, float b, float x) { float t = Mathf.Clamp((x - a) / (b - a), 0f, 1f); return t * t * (3f - 2f * t); }
        private static float Hold(float t, float a, float b, float c, float d) { return S(a, b, t) - S(c, d, t); }
        private static float Bump(float t, float a, float d) { float u = (t - a) / d; if (u <= 0f || u >= 1f) { return 0f; } float s = Mathf.Sin(Mathf.Pi * u); return s * s; }
        private static bool In(float t, float a, float b) { return t >= a && t < b; }
        private static float Tap(float t, float[] at, float up, float stay, float down)
        {
            float most = 0f;
            foreach (float a in at) { most = Mathf.Max(most, S(a, a + up, t) - S(a + stay, a + down, t)); }
            return most;
        }
        // shut, with half shut lids for a moment on both sides; pairs of from, to
        private static float Shut(float t, float edge, params float[] pairs)
        {
            float lid = 0f;
            for (int i = 0; i + 1 < pairs.Length; i += 2)
            {
                if (In(t, pairs[i], pairs[i + 1])) { return 2f; }
                if (In(t, pairs[i] - edge, pairs[i]) || In(t, pairs[i + 1], pairs[i + 1] + edge)) { lid = 1f; }
            }
            return lid;
        }
        private static float Blinks(float t, params float[] at)
        {
            foreach (float a in at) { float u = t - a; if (u >= 0f && u < 0.19f) { return u >= 0.05f && u < 0.13f ? 2f : 1f; } }
            return 0f;
        }
        private static Vector4 About(float x, float y, float degrees) { return new Vector4(x, y, Mathf.DegToRad(degrees), 0f); }

        // t = seconds into the move, below 0 = he only stands there
        public static void At(Part p, float t, Pose o)
        {
            o.Rest();
            float[] n = p.Num;
            bool on = t >= 0f;
            if (p.Kind == 8) { Ape(n, on ? t : 0f, on, o); return; }
            if (p.Kind == 9) { if (on) { Tail(p, n, t, o); } return; }
            if (!on) { return; }
            switch (p.Kind)
            {
                case 1: case 2: case 3: case 4:
                {
                    float k = S(2.4f, 2.85f, t) - S(6.8f, 7.35f, t);
                    o.Turn[0] = About(n[0], n[1], n[2] * k);
                    o.Shift[0] = new Vector2(0f, -1.5f * k);
                    o.Lid = In(t, 2.7f, 3.75f) ? 2f : In(t, 2.64f, 2.7f) || In(t, 3.75f, 3.82f) ? 1f : Blinks(t, 1.0f, 5.4f, 8.3f);
                    if (p.Face.Length > 0) { o.Face = Mathf.Round(4f * Hold(t, 3.32f, 3.52f, 6.86f, 7.06f)); }
                    if (p.Kind == 1) { o.Turn[1] = About(n[3], n[4], n[5] * Tap(t, Taps, 0.16f, 0.18f, 0.28f)); }
                    if (p.Kind == 3)
                    {
                        float up = 0f;                                          // start, up in, stays, back in, degrees
                        for (int i = 3; i + 4 < n.Length; i += 5) { up += n[i + 4] * (S(n[i], n[i] + n[i + 1], t) - S(n[i] + n[i + 1] + n[i + 2], n[i] + n[i + 1] + n[i + 2] + n[i + 3], t)); }
                        o.Turn[1] = About(n[0], n[1], -up);
                    }
                    if (p.Kind == 4) { o.Surge = new Vector4(n[3], n[4], 11f * Hold(t, 2.6f, 4.2f, 6.0f, 8.4f), Mathf.Tau * 0.62f * (t - 2.6f)); }
                    break;
                }
                case 5:                                                         // Super Saiyan 2: restless
                    o.Turn[0] = About(n[0], n[1], -4.5f * Hold(t, 3.55f, 3.70f, 4.35f, 4.8f) + 2f * Hold(t, 6.7f, 6.95f, 7.5f, 7.9f));
                    o.Turn[1] = About(n[3], n[4], n[5] * Tap(t, QuickTaps, 0.12f, 0.14f, 0.23f));
                    o.Lid = Shut(t, 0.04f, 3.60f, 3.72f, 3.84f, 3.96f, 7.0f, 7.12f);
                    if (In(t, 3.72f, 3.84f)) { o.Lid = 1f; }
                    break;
                case 6:                                                         // Blue: chin slowly up, eyes shut for long
                    o.Turn[0] = About(n[0], n[1], -4f * Hold(t, 1.7f, 3.4f, 5.9f, 7.9f));
                    o.Lid = In(t, 2.3f, 5.9f) ? 2f : In(t, 2.12f, 2.3f) || In(t, 5.9f, 6.12f) ? 1f : 0f;
                    break;
                case 7:                                                         // Destroyer: leans in with both claws, mouth open, calm
                {
                    float c = Hold(t, 3.1f, 3.44f, 8.1f, 8.44f), k = Hold(t, 2.95f, 3.85f, 8.0f, 8.85f);
                    o.Mouth = c < 0.16f ? 0f : c - (In(t, 3.44f, 8.1f) ? 0.07f * (1f - Mathf.Cos(Mathf.Tau * (t - 3.1f) / 2.25f)) : 0f);
                    o.Shift[0] = new Vector2(-10f, -5f) * k;
                    o.Turn[1] = new Vector4(n[0], n[1], 0f, 0.075f * k);
                    o.Turn[2] = new Vector4(n[2], n[3], 0f, 0.075f * k);
                    o.Lid = Shut(t, 0.04f, 1.1f, 1.22f, 4.3f, 4.42f, 6.5f, 6.62f, 6.8f, 6.92f);
                    break;
                }
                case 10:                                                        // Perfect Cell spreads his wings slowly, eyes shut
                {
                    float k = Hold(t, 2.4f, 3.7f, 5.4f, 6.8f);
                    o.Turn[0] = About(n[0], n[1], -3.4f * k);
                    o.Turn[1] = About(n[2], n[3], 1.6f * k);
                    o.Turn[2] = About(n[4], n[5], -2.6f * Hold(t, 2.8f, 3.9f, 5.6f, 7.0f));
                    o.Lid = In(t, 4f, 5.2f) ? 2f : Blinks(t, 1.2f, 7.6f);
                    break;
                }
                case 11:                                                        // Super Perfect Cell snaps them open, then flutters
                {
                    float k = 1.15f * Hold(t, 2.6f, 2.78f, 4.6f, 5.6f) + (t > 2.78f ? 0.22f * Mathf.Exp(-(t - 2.78f) * 3.2f) * Mathf.Sin((t - 2.78f) * 15f) : 0f) + 0.7f * Bump(t, 6.6f, 0.34f) + 0.7f * Bump(t, 6.98f, 0.34f);
                    o.Turn[0] = About(n[0], n[1], -3.8f * k);
                    o.Turn[1] = About(n[2], n[3], 1.8f * k);
                    o.Turn[2] = About(n[4], n[5], -3.2f * Hold(t, 2.62f, 2.85f, 4.4f, 5.3f));
                    o.Lid = Blinks(t, 1.6f, 6.0f);
                    break;
                }
                case 12:                                                        // Cell Junior: two hops, then he cackles
                    o.Hop = new Vector3(40f * (Bump(t, 2.3f, 0.42f) + Bump(t, 2.82f, 0.42f)), n[3], 0.05f * (Bump(t, 2.08f, 0.3f) + Bump(t, 2.66f, 0.24f) + Bump(t, 3.2f, 0.34f)));
                    o.Shift[0] = new Vector2(0f, 6f * Hold(t, 4.4f, 4.65f, 6.0f, 6.4f) * Mathf.Sin(Mathf.Tau * 4.2f * (t - 4.4f)));
                    o.Turn[1] = About(n[0], n[1], 4f * Hold(t, 4.4f, 4.62f, 5.2f, 5.4f) - 4f * Hold(t, 5.2f, 5.42f, 6.0f, 6.4f));
                    o.Lid = Blinks(t, 0.8f, 1.15f, 7.4f);
                    break;
                case 13:                                                        // Dodoria laughs, then stomps once
                {
                    float c = Hold(t, 2.2f, 2.5f, 4.0f, 4.7f);
                    o.Laugh = c * (0.5f - 0.5f * Mathf.Cos(Mathf.Tau * 3f * (t - 2.2f)));
                    o.Turn[0] = About(n[0], n[1], -3f * c + 4f * Hold(t, 5.2f, 5.6f, 6.5f, 7.1f));
                    o.Turn[1] = About(n[3], n[4], n[5] * Hold(t, 5.5f, 5.85f, 5.9f, 5.98f));
                    o.Shift[2] = new Vector2(0f, t > 5.98f && t < 6.8f ? -5f * Mathf.Exp(-(t - 5.98f) * 9f) * Mathf.Cos((t - 5.98f) * 26f) : 0f);
                    o.Lid = In(t, 2.6f, 3.9f) ? 2f : Blinks(t, 1.1f, 7.6f);
                    break;
                }
            }
        }

        // the Great Ape: two roars, his jaw bounces only while he roars; between them his mouth simply stays open
        private static void Ape(float[] n, float t, bool on, Pose o)
        {
            float a = Hold(t, 0.75f, 1.25f, 2.9f, 3.7f), b = Hold(t, 5.1f, 5.6f, 6.9f, 7.7f), k = a + b, rest = 0.2f * (1f - k);
            float shake = Hold(t, 1.1f, 1.3f, 2.7f, 2.9f) + Hold(t, 5.45f, 5.65f, 6.7f, 6.9f);
            o.Shift[0] = new Vector2(-0.5f * Mathf.Sin(Mathf.Tau * 8.3f * t) * k, 7f * k);
            o.Skull = About(n[0], n[1], -2.6f * Hold(t, 0.75f, 1.3f, 2.9f, 3.8f) - 3.2f * Hold(t, 5.1f, 5.65f, 6.9f, 7.8f));
            o.Jaw = new Vector2(rest / 0.2f * n[2], 0.045f * (1f + Mathf.Sin(Mathf.Tau * 6.1f * t)) * shake / 0.09f * n[3]);
            if (on) { o.Lid = Shut(t, 0.04f, 0.4f, 0.52f, 2.4f, 2.52f, 4.3f, 4.42f, 8.2f, 8.32f); }
        }

        // Semi-Perfect Cell lashes his tail: it keeps its length and its width, only its line bends, and the tip follows a little later
        private static float Lash(float t) { return 9f * Hold(t, 2.2f, 3.0f, 3.02f, 3.3f) - 13f * Hold(t, 3.02f, 3.36f, 3.6f, 4.6f) + 7f * Hold(t, 5.4f, 6.0f, 6.02f, 6.3f) - 10f * Hold(t, 6.02f, 6.34f, 6.6f, 7.7f); }

        // the tail's own line: x y and which way it runs
        public static Vector4[] Line(Part p)
        {
            int m = p.Tail.Length / 2;
            Vector4[] line = new Vector4[m];
            for (int i = 0; i < m; i++)
            {
                int a = Math.Max(0, i - 1), b = Math.Min(m - 1, i + 1);
                Vector2 d = new Vector2(p.Tail[2 * b] - p.Tail[2 * a], p.Tail[2 * b + 1] - p.Tail[2 * a + 1]).Normalized();
                line[i] = new Vector4(p.Tail[2 * i], p.Tail[2 * i + 1], d.X, d.Y);
            }
            return line;
        }

        private static void Tail(Part p, float[] n, float t, Pose o)
        {
            int m = p.Tail.Length / 2;
            Vector4[] line = Line(p);
            if (o.Tail == null || o.Tail.Length != m) { o.Tail = new Vector4[m]; }
            Vector2 off = Vector2.Zero, last = Vector2.Zero;
            for (int i = 0; i < m; i++)
            {
                float u = i / (m - 1f), a = Mathf.DegToRad(Lash(t - 0.16f * u)) * 1.9f * S(0.16f, 0.95f, u), c = Mathf.Cos(a), s = Mathf.Sin(a);
                Vector2 d = new Vector2(line[i].Z, line[i].W), e = new Vector2(d.X * c - d.Y * s, d.X * s + d.Y * c), change = e - d;
                if (i > 0) { off += (change + last) * 0.5f * new Vector2(line[i].X - line[i - 1].X, line[i].Y - line[i - 1].Y).Length(); }
                last = change;
                o.Tail[i] = new Vector4(line[i].X + off.X, line[i].Y + off.Y, e.X, e.Y);
            }
            o.TailMoves = true;
            o.Turn[0] = About(n[0], n[1], 3.5f * Hold(t, 2.9f, 3.25f, 4.0f, 4.8f) - 2.5f * Hold(t, 5.9f, 6.2f, 6.9f, 7.7f));
            o.Lid = Blinks(t, 0.9f, 4.7f, 7.9f);
        }
    }
}
