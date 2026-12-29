using System;
using System.Collections.Generic;
using Godot;
using MegaCrit.Sts2.Core.Bindings.MegaSpine;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;

namespace VegetaMod.VegetaCode.Presentation
{
    // The look of the scan by hand: a small scouter lens above every enemy (green glass, yellow signs, the red dot, the number and
    // what is left on the dark part) and a yellow ring with two triangles that closes in on its head.
    internal static class VegetaScanLens
    {
        internal const float U = 1.30f, High = 74f, Gap = 7f;
        private static readonly Color Yellow = Color.Color8(247, 222, 48), Dot = Color.Color8(224, 52, 28), Glass = Color.Color8(66, 158, 40), Dark = Color.Color8(6, 26, 12), Rim = Color.Color8(214, 222, 140), Line = Color.Color8(12, 24, 8);

        // normal readable digits out of seven strokes
        private static readonly string[] Seg = { "abcdef", "bc", "abged", "abgcd", "fgbc", "afgcd", "afgedc", "abc", "abcdefg", "abcdfg" };

        private static readonly float[][] Signs =
        {
            new float[] { 0, 0, 2, 8, 0, 6, 5, 2, 3, 0, 2, 2 }, new float[] { 0, 0, 2, 8 }, new float[] { 0, 0, 2, 8, 0, 0, 5, 2, 0, 6, 5, 2 }, new float[] { 0, 0, 2, 8, 3, 0, 2, 2 },
            new float[] { 0, 0, 5, 2, 3, 0, 2, 8, 0, 5.6f, 2, 2.4f }, new float[] { 0, 3, 5, 2, 0, 6, 5, 2 }, new float[] { 0, 0, 2, 4, 3, 0, 2, 8, 0, 6, 2, 2 }, new float[] { 0, 0, 2, 8, 0, 3, 5, 2 }
        };
        private static readonly int[] Rest = { 0, 1, 2, 3, 4, 5, 6, 2, 7, 0, 4, 3 };

        private static readonly Dictionary<string, Vector3[]> Heads = new Dictionary<string, Vector3[]>(StringComparer.Ordinal)
        {
        };

        // the game's enemies whose bone sits beside the head: how far to move the ring, in its own radius
        private static readonly Dictionary<string, Vector2> Nudges = new Dictionary<string, Vector2>(StringComparer.Ordinal)
        {
            { "GremlinMerc", new Vector2(0.3f, -1.7f) }, { "BygoneEffigy", new Vector2(0f, 0.45f) }, { "CorpseSlug", new Vector2(-1.0f, -1.2f) }, { "LivingFog", new Vector2(-1.0f, 0.3f) }
        };

        private static readonly Dictionary<string, Vector2> Flat = new Dictionary<string, Vector2>(StringComparer.Ordinal) { { "CorpseSlug", new Vector2(0.16f, 0.68f) } };

        /// <summary>The last Head() was off the enemy and had to be pushed back to its edge.</summary>
        internal static bool Stray;

        internal static float Step(char c, float h) { return c == ',' ? 0.30f * h : c == '1' ? 0.52f * h : 0.78f * h; }

        internal static float Wide(string s, float h) { float w = -0.2f * h; foreach (char c in s) { w += Step(c, h); } return w; }

        /// <summary>The head of <foe> on the screen, and its radius there.</summary>
        internal static Vector2 Head(Creature foe, Rect2 body, int form, out float radius)
        {
            Vector3[] rows;
            Stray = false;
            if (foe.Monster != null && Heads.TryGetValue(foe.Monster.GetType().Name, out rows))
            {
                Vector3 at = rows[Mathf.Clamp(form - 1, 0, rows.Length - 1)];
                radius = at.Z * body.Size.Y;
                return body.Position + new Vector2(at.X, at.Y) * body.Size;
            }
            radius = Mathf.Clamp(Math.Min(body.Size.X * 0.24f, body.Size.Y * 0.17f), 26f, 58f);
            Vector2 at2 = new Vector2(body.GetCenter().X, body.Position.Y + radius * 0.9f), found;
            if (Bone(foe, radius, out found) || Drawn(foe, ref radius, out found)) { at2 = found; }
            Vector2 off;
            if (foe.Monster != null && Nudges.TryGetValue(foe.Monster.GetType().Name, out off)) { at2 += off * radius; }
            if (foe.Monster != null && at2.X > body.End.X && Flat.TryGetValue(foe.Monster.GetType().Name, out off)) { return body.Position + off * body.Size; }
            float high = body.Position.Y - radius * 0.6f;
            Vector2 kept = new Vector2(Mathf.Clamp(at2.X, body.Position.X - radius * 0.5f, body.End.X + radius * 0.5f), Mathf.Clamp(at2.Y, high, Math.Max(high, body.End.Y - radius * 1.05f)));
            Stray = Math.Max(Math.Abs(at2.X - kept.X), Math.Abs(at2.Y - kept.Y)) > radius * 0.25f;
            return kept;
        }

        // The game's own enemies are skeletons.
        private static readonly string[] Along = { "head", "Head", "skull", "guy_head", "head_lower", "head1", "head_1" };
        private static readonly string[] Middle =
        {
            "face", "head_twist", "dude_head", "head_base", "head_shape", "eyeball", "eye_ball", "actual eye", "eye_const", "eye_root", "eye_holder", "eye_stuff", "eye", "eye1", "mouth_assembly",
            "mouth_base", "mouth_back_adjust_t", "jaw", "sphere", "orb", "lil_jewel", "capCog", "center1", "cheek_orienter", "body_upper1", "body_upper_2", "body_upper", "body", "cog"
        };

        private static bool Bone(Creature foe, float radius, out Vector2 at)
        {
            at = Vector2.Zero;
            try
            {
                NCreature node = NCombatRoom.Instance == null ? null : NCombatRoom.Instance.GetCreatureNode(foe);
                if (node == null || node.Visuals == null || !node.Visuals.HasSpineAnimation) { return false; }
                MegaSprite body = node.Visuals.SpineBody;
                MegaSkeleton bones = body == null ? null : body.GetSkeleton();
                if (bones == null) { return false; }
                for (int k = 0; k < Along.Length + Middle.Length; k++)
                {
                    string name = k < Along.Length ? Along[k] : Middle[k - Along.Length];
                    if (bones.FindBone(name) == null) { continue; }
                    Transform2D? there = body.GetGlobalBoneTransform(name);
                    if (!there.HasValue) { continue; }
                    at = there.Value.Origin;
                    Vector2 way = there.Value.X.LengthSquared() > 1e-6f ? there.Value.X.Normalized() : Vector2.Right;
                    if (k < Along.Length && way.X < 0.99f) { at += way * radius * 0.6f; }   // straight to the right: a bone without a length, already in the middle
                    return true;
                }
            }
            catch (Exception ex) { GD.PrintErr("[Vegeta] scan: no head bone: " + ex.Message); }
            return false;
        }

        // an enemy that is one flat picture (other mods' characters): the top of what is drawn. In parts of the picture: x, y, radius (of its height); read once for each picture
        private static readonly Dictionary<ulong, Vector3> s_tops = new Dictionary<ulong, Vector3>();

        private static bool Drawn(Creature foe, ref float radius, out Vector2 at)
        {
            at = Vector2.Zero;
            try
            {
                NCreature node = NCombatRoom.Instance == null ? null : NCombatRoom.Instance.GetCreatureNode(foe);
                if (node == null || node.Visuals == null) { return false; }
                Node2D shape = null; Texture2D picture = null; Rect2 place = new Rect2(); bool turned = false; float most = 0f;
                Queue<Node> todo = new Queue<Node>(); todo.Enqueue(node.Visuals);
                while (todo.Count > 0)
                {
                    Node n = todo.Dequeue();
                    foreach (Node child in n.GetChildren(false)) { CanvasItem c = child as CanvasItem; if (c != null && c.Visible) { todo.Enqueue(child); } }
                    Sprite2D one = n as Sprite2D; AnimatedSprite2D film = n as AnimatedSprite2D;
                    Texture2D now = one != null && one.Hframes * one.Vframes == 1 && !one.RegionEnabled ? one.Texture : film != null && film.SpriteFrames != null ? film.SpriteFrames.GetFrameTexture(film.Animation, film.Frame) : null;
                    if (now == null) { continue; }
                    Vector2 size = now.GetSize(); Rect2 r = one != null ? one.GetRect() : new Rect2(film.Offset - (film.Centered ? size * 0.5f : Vector2.Zero), size);
                    Vector2 scale = ((Node2D)n).GetGlobalTransform().Scale;
                    float area = r.Size.X * r.Size.Y * Math.Abs(scale.X * scale.Y);
                    if (area > most) { most = area; shape = (Node2D)n; picture = now; place = r; turned = one != null ? one.FlipH : film.FlipH; }
                }
                if (shape == null) { return false; }
                Vector3 top;
                if (!s_tops.TryGetValue(picture.GetInstanceId(), out top)) { if (s_tops.Count > 200) { s_tops.Clear(); } top = Top(picture); s_tops[picture.GetInstanceId()] = top; }
                if (top.Z <= 0f) { return false; }
                float x = turned ? 1f - top.X : top.X;
                at = shape.ToGlobal(place.Position + new Vector2(x, top.Y) * place.Size);
                radius = Mathf.Clamp(top.Z * place.Size.Y * Math.Abs(shape.GetGlobalTransform().Scale.Y), 26f, 62f);
                return true;
            }
            catch (Exception ex) { GD.PrintErr("[Vegeta] scan: no head in the picture: " + ex.Message); }
            return false;
        }

        private static Vector3 Top(Texture2D picture)
        {
            Image image = picture.GetImage();
            if (image == null || image.IsEmpty()) { return Vector3.Zero; }
            if (image.IsCompressed() && image.Decompress() != Error.Ok) { return Vector3.Zero; }
            int w = image.GetWidth(), h = image.GetHeight(), step = Math.Max(1, h / 160), first = -1, last = -1;
            List<int> count = new List<int>(); List<long> sum = new List<long>();
            for (int y = 0; y < h; y += step)
            {
                int n = 0; long at = 0;
                for (int x = 0; x < w; x += step) { if (image.GetPixel(x, y).A > 0.6f) { n++; at += x; } }
                count.Add(n); sum.Add(at);
                if (n > 1) { if (first < 0) { first = y; } last = y; }
            }
            if (first < 0) { return Vector3.Zero; }
            float tall = last - first, radius = tall * 0.095f; long all = 0; double mid = 0;
            for (int k = first / step; k < count.Count && k * step < first + tall * 0.16f; k++) { all += count[k]; mid += sum[k]; }
            return all == 0 ? Vector3.Zero : new Vector3((float)(mid / all) / w, (first + radius * 0.95f) / h, radius / h);
        }

        /// <summary>The ring stays off the intents (their numbers): a little lower, then a little smaller.</summary>
        internal static void Clear(ref Vector2 head, ref float radius, Rect2 intents)
        {
            if (intents.Size.X <= 0f || head.X + radius < intents.Position.X || head.X - radius > intents.End.X) { return; }
            float over = intents.End.Y + 9f - (head.Y - radius - 5.6f * U);
            if (over <= 0f || head.Y < intents.Position.Y) { return; }
            float less = Math.Min(over * 0.5f, radius * 0.28f), down = Math.Min(over - less, radius * 0.45f);
            radius -= less; head.Y += down;
        }

        private static void Box(CanvasItem pen, float x, float y, float w, float h, Color c) { pen.DrawRect(new Rect2(x, y, w, h), c); }

        private static void Digits(CanvasItem pen, float x, float y, string s, float h, Color c)
        {
            float w = 0.58f * h, t = 0.19f * h;
            foreach (char d in s)
            {
                if (d == ',') { Box(pen, x, y + h - t * 0.9f, t, t * 1.7f, c); }
                else if (d == '1') { Box(pen, x + 0.12f * h, y, t * 1.1f, h, c); Box(pen, x, y, t, t, c); }
                else if (d >= '0' && d <= '9')
                {
                    foreach (char g in Seg[d - '0'])
                    {
                        switch (g)
                        {
                            case 'a': Box(pen, x, y, w, t, c); break;
                            case 'd': Box(pen, x, y + h - t, w, t, c); break;
                            case 'g': Box(pen, x, y + (h - t) / 2f, w, t, c); break;
                            case 'f': Box(pen, x, y, t, h / 2f, c); break;
                            case 'b': Box(pen, x + w - t, y, t, h / 2f, c); break;
                            case 'e': Box(pen, x, y + h / 2f, t, h / 2f, c); break;
                            default: Box(pen, x + w - t, y + h / 2f, t, h / 2f, c); break;
                        }
                    }
                }
                x += Step(d, h);
            }
        }

        private static StyleBoxFlat s_frame;

        internal static void Lens(CanvasItem pen, Rect2 at, string number, float digits, Color colour, int who, float t, bool rolls, float heat = 0f, float crack = 0f, float mid = 43.5f)
        {
            if (s_frame == null || !GodotObject.IsInstanceValid(s_frame))
            {
                s_frame = new StyleBoxFlat { BgColor = Dark, BorderColor = Rim, AntiAliasing = true };
                s_frame.SetBorderWidthAll(Mathf.RoundToInt(2.5f * U)); s_frame.SetCornerRadiusAll(Mathf.RoundToInt(13f * U));
            }
            s_frame.BgColor = Dark.Lerp(HotDark, heat); s_frame.BorderColor = Rim.Lerp(HotRim, heat);
            Color signs = Yellow.Lerp(HotSign, heat);
            float x = at.Position.X, y = at.Position.Y, w = at.Size.X;
            pen.DrawStyleBox(s_frame, at.Grow(2.5f * U));
            // the green glass: comes to a point on the left, cut corners, both long edges a little arched
            float a = x + 7f * U, b = x + w - 6f * U, top = y + 5f * U, bot = y + 27f * U, cut = 16.74f * U, nine = 9f * U;
            List<Vector2> glass = new List<Vector2>();
            for (int i = 0; i <= 10; i++) { glass.Add(new Vector2(Mathf.Lerp(a + cut, b - nine, i / 10f), top + 3f * U * (1f - Mathf.Sin(Mathf.Pi * i / 10f)))); }
            glass.Add(new Vector2(b, top + nine)); glass.Add(new Vector2(b, bot - nine));
            for (int i = 0; i <= 10; i++) { glass.Add(new Vector2(Mathf.Lerp(b - 7f * U, a + nine, i / 10f), bot - 2.5f * U * Mathf.Sin(Mathf.Pi * i / 10f))); }
            glass.Add(new Vector2(a, top + (bot - top) * 0.55f));
            pen.DrawColoredPolygon(glass.ToArray(), Glass.Lerp(HotGlass, heat));
            Vector2 lamp = new Vector2(x + w - 20f * U, y + 16f * U);
            pen.DrawCircle(lamp, 6.9f * U, Line, true, -1f, true); pen.DrawCircle(lamp, 5.5f * U, heat > 0.5f && (int)(t * 12f) % 2 == 1 ? HotLamp : Dot, true, -1f, true);
            float gx = x + 27f * U, gu = 1.5f * U;
            int count = Math.Max(5, (int)((w / U - 60f) / 10.5f));
            for (int j = 0; j < count; j++)
            {
                int sign = rolls ? Mathf.Clamp((int)(VegetaKiPen.Rnd((int)(t * 14f), who * 9 + j) * 8f), 0, 7) : Rest[(who * 3 + j) % 12];
                float[] g = Signs[sign];
                for (int k = 0; k < g.Length; k += 4) { Box(pen, gx + g[k] * gu, y + 10f * U + g[k + 1] * gu, g[k + 2] * gu, g[k + 3] * gu, signs); }
                gx += (sign == 1 ? 3.2f : 6.3f) * gu;
            }
            Digits(pen, x + (w - Wide(number, digits)) * 0.5f, y + mid * U - digits * 0.5f, number, digits, colour.Lerp(HotInk, heat));
            if (crack <= 0f) { return; }
            Cells();
            Vector2 all = at.Size, seen = new Vector2(all.X * 0.62f, all.Y * 0.45f);
            for (int i = 0; i <= Nx; i++)
            {
                for (int j = 0; j <= Ny; j++)
                {
                    Vector2 p = s_net[i, j] * all;
                    if ((p - seen).Length() / (all.X * 0.62f) >= crack * 1.1f) { continue; }
                    if (i < Nx && j > 0 && j < Ny && VegetaKiPen.Rnd(i * 3 + 1, j * 5) < 0.72f) { pen.DrawLine(at.Position + p, at.Position + s_net[i + 1, j] * all, HotCrack, 1.5f * U, true); }
                    if (j < Ny && i > 0 && i < Nx && VegetaKiPen.Rnd(i * 3, j * 5 + 1) < 0.72f) { pen.DrawLine(at.Position + p, at.Position + s_net[i, j + 1] * all, HotCrack, 1.5f * U, true); }
                }
            }
        }

        private static readonly Color HotGlass = Color.Color8(206, 34, 20), HotDark = Color.Color8(44, 5, 5), HotRim = Color.Color8(255, 150, 112), HotSign = Color.Color8(255, 236, 150), HotInk = Color.Color8(255, 92, 76),
            HotLamp = Color.Color8(255, 244, 190), HotCrack = Color.Color8(255, 240, 220);
        internal static readonly Color Ink = Color.Color8(120, 255, 140);
        internal const float BurstEnd = 0.6f;
        private const int Nx = 7, Ny = 4;
        private static Vector2[,] s_net;                   // the corners of the shards, parts of the box
        private static List<Vector2[]> s_shards;

        private static void Cells()
        {
            if (s_shards != null) { return; }
            Vector2[,] net = new Vector2[Nx + 1, Ny + 1];
            for (int i = 0; i <= Nx; i++)
            {
                for (int j = 0; j <= Ny; j++)
                {
                    float dx = i == 0 || i == Nx ? 0f : (VegetaKiPen.Rnd(i, j + 3) - 0.5f) * 0.8f, dy = j == 0 || j == Ny ? 0f : (VegetaKiPen.Rnd(i + 9, j) - 0.5f) * 0.7f;
                    net[i, j] = new Vector2((i + dx) / Nx, (j + dy) / Ny);
                }
            }
            List<Vector2[]> three = new List<Vector2[]>();
            for (int i = 0; i < Nx; i++)
            {
                for (int j = 0; j < Ny; j++)
                {
                    Vector2 a = net[i, j], b = net[i + 1, j], c = net[i + 1, j + 1], d = net[i, j + 1];
                    if ((i + j) % 2 == 1) { three.Add(new[] { a, b, c }); three.Add(new[] { a, c, d }); } else { three.Add(new[] { a, b, d }); three.Add(new[] { b, c, d }); }
                }
            }
            s_net = net; s_shards = three;
        }

        /// <summary>The red lens flies apart, <b> seconds after it burst: shards with a bright edge, a spiky flash, sparks as streaks.</summary>
        internal static void Burst(CanvasItem pen, Rect2 at, float b)
        {
            if (b < 0f || b >= BurstEnd) { return; }
            Cells();
            Vector2 all = at.Size / U, mid = at.GetCenter();
            if (b < 0.12f)
            {
                float o = b / 0.12f;
                Vector2[] big = new Vector2[22], small = new Vector2[22];
                for (int i = 0; i < 22; i++)
                {
                    float a = Mathf.Tau * i / 22f + 0.15f, r = all.X * (i % 2 == 0 ? 0.78f : 0.26f) * (0.55f + 0.6f * o) * (1f - 0.55f * o) * (0.75f + 0.5f * VegetaKiPen.Rnd(i, 5));
                    Vector2 p = new Vector2(Mathf.Cos(a), Mathf.Sin(a) * 0.72f) * r * U;
                    big[i] = mid + p; small[i] = mid + p * 0.6f;
                }
                pen.DrawColoredPolygon(big, Color.Color8(255, 226, 170)); pen.DrawColoredPolygon(small, Color.Color8(255, 255, 246));
            }
            for (int i = 0; i < 20; i++)
            {
                float v = b / (0.16f + 0.16f * VegetaKiPen.Rnd(i, 42));
                if (v >= 1f) { continue; }
                pen.DrawLine(mid + Spark(i, Mathf.Max(0f, v - 0.25f), all), mid + Spark(i, v, all), Color.Color8(255, 190, 130), (3.2f - 2f * v) * U, true);
            }
            for (int i = 0; i < s_shards.Count; i++)
            {
                float life = 0.34f + 0.26f * VegetaKiPen.Rnd(i, 7);
                if (b >= life) { continue; }
                Vector2[] t = s_shards[i];
                Vector2 m = (t[0] + t[1] + t[2]) / 3f * all;
                float k = 1f - Mathf.Clamp((b - life * 0.55f) / (life * 0.45f), 0f, 1f), z = 0.55f + 0.45f * k, turn = b * (VegetaKiPen.Rnd(i, 3) - 0.5f) * 22f;
                Vector2 way = new Vector2((m.X - all.X * 0.5f) * 4.6f + (VegetaKiPen.Rnd(i, 1) - 0.5f) * 190f, (m.Y - all.Y * 0.5f) * 4.2f - 90f - 150f * VegetaKiPen.Rnd(i, 2));
                Vector2 o = at.Position + (m + way * b + new Vector2(0f, 430f * b * b)) * U;
                Vector2[] q = new Vector2[4];
                for (int j = 0; j < 3; j++) { q[j] = o + (t[j] * all - m).Rotated(turn) * z * U; }
                q[3] = q[0];
                pen.DrawColoredPolygon(new[] { q[0], q[1], q[2] }, m.Y < 30f ? HotGlass.Lerp(Color.Color8(255, 120, 90), 0.5f * VegetaKiPen.Rnd(i, 8)) : Color.Color8(86, 12, 10));
                pen.DrawPolyline(q, HotRim, 1.3f * U, true);
            }
        }

        private static Vector2 Spark(int i, float z, Vector2 all)
        {
            float a = Mathf.Tau * VegetaKiPen.Rnd(i, 41), far = (70f + 130f * VegetaKiPen.Rnd(i, 43)) * (1f - (1f - z) * (1f - z));
            return new Vector2(Mathf.Cos(a) * (all.X * 0.2f + far), Mathf.Sin(a) * (all.Y * 0.2f + far) + 50f * z * z) * U;
        }

        private static void Tri(CanvasItem pen, Vector2 at, float size, float way)
        {
            for (int k = 0; k < 2; k++)
            {
                float s = k == 0 ? size + 2.2f * U : size;
                Vector2[] p = new Vector2[3];
                for (int i = 0; i < 3; i++) { float d = way + (i == 0 ? 0f : i == 1 ? 2.35f : -2.35f); p[i] = at + new Vector2(Mathf.Cos(d), Mathf.Sin(d)) * s; }
                pen.DrawColoredPolygon(p, k == 0 ? Line : Yellow);
            }
        }

        /// <summary>The ring closes in on the head: from 1.7 times its size, 0.05 to 0.32 s, every next enemy 0.05 s later.</summary>
        internal static void Ring(CanvasItem pen, Vector2 head, float radius, int who, float t)
        {
            float x = Mathf.Clamp((t - 0.05f - 0.05f * who) / 0.27f, 0f, 1f), k = 1f - x * x * (3f - 2f * x);
            float w = (radius < 40f * U ? 7f : 8.5f) * U, r = (radius + 4f * U) * (1f + 0.7f * k);
            pen.DrawArc(head, r - w * 0.5f, 0f, Mathf.Tau, 72, Line, w + 3.2f * U, true);
            pen.DrawArc(head, r - w * 0.5f, 0f, Mathf.Tau, 72, Yellow, w, true);
            float a = -0.72f + 2.6f * k, b = -0.12f - 2.0f * k, far = r + w * 0.5f + 12f * U, size = radius * 0.2f + 2f * U;
            Tri(pen, head + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * far, size, 0f);
            Tri(pen, head + new Vector2(Mathf.Cos(b) * far + 3f * U, Mathf.Sin(b) * far), size, Mathf.Pi);
        }
    }
}
