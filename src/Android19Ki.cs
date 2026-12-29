using System;
using Godot;
using VegetaMod.VegetaCode.Characters;
using VegetaMod.VegetaCode.Presentation;

namespace VegetaMod.VegetaCode.Monsters.Androids
{
    internal static class Android19Ki
    {
        private static Vector3 Red { get { return new Vector3(1f, 0.10f, 0.05f); } }
        private static Vector3 Orange { get { return new Vector3(1f, 0.52f, 0.06f); } }

        private static float Rnd(float a, float b) { return VegetaKiStrokes.Rnd(a, b); }
        private static float Step(float a, float b, float x) { x = Mathf.Clamp((x - a) / (b - a), 0f, 1f); return x * x * (3f - 2f * x); }
        private static float Bell(float t, float at, float wide) { float x = (t - at) / wide; return Mathf.Exp(-x * x); }
        private static Vector2 Bend(Vector2 a, Vector2 c, Vector2 b, float u) { return a.Lerp(c, u).Lerp(c.Lerp(b, u), u); }

        private static Node2D Holder(Node layer, string name)
        {
            Node2D h = new Node2D(); h.Name = name; h.ZIndex = 30;
            layer.AddChild(h, false, Node.InternalMode.Disabled);
            return h;
        }

        private static void Run(Node2D holder, float seconds, Action<float> frame)
        {
            Tween tw = holder.CreateTween();
            tw.TweenMethod(Callable.From<float>(delegate (float t) { if (GodotObject.IsInstanceValid(holder) && holder.IsInsideTree()) { frame(t); } }), 0f, seconds, seconds);
            tw.TweenCallback(Callable.From(new Action(delegate { if (GodotObject.IsInstanceValid(holder)) { holder.QueueFree(); } })));
        }

        // the tail of one bit: along <path> from k - len to just past k
        private static void Drop(VegetaKiStrokes ki, Func<float, Vector2> path, float k, float len, float wide, float seed, Vector3 c)
        {
            float a = Mathf.Max(0f, k - len), b = Mathf.Min(1f, k + 0.035f);
            Vector3[] p = new Vector3[7];
            for (int i = 0; i < 7; i++)
            {
                Vector2 at = path(a + (b - a) * i / 6f);
                float w = i == 0 || i == 6 ? 0f : (i == 1 ? 0.30f : (i == 2 ? 0.55f : (i == 3 ? 0.80f : (i == 4 ? 1f : 0.95f))));
                p[i] = new Vector3(at.X, at.Y, w * wide);
            }
            ki.Add(p, 1, 0.75f, 1f, 0.42f, seed, new Vector4(c.X, c.Y, c.Z, 1f));
        }

        private static void Tint(Sprite2D ball, Vector3 c)
        {
            ShaderMaterial m = ball.Material as ShaderMaterial;
            if (m == null) { return; }
            m.SetShaderParameter("glow", c); m.SetShaderParameter("pale", c + (Vector3.One - c) * 0.62f);
        }

        // the palm gem: a ball of red ki in a red flare, a ring and sparks when it is full
        private sealed class Gem
        {
            private readonly Sprite2D _ball, _ring;
            private readonly VegetaKiStrokes _flare;
            private readonly VegetaKiMoves.Sparks _a, _b;

            internal Gem(Node parent, bool twice)
            {
                _ball = VegetaKiMoves.Ball(parent, new[] { new Vector3(1f, 0.09f, 0.06f), new Vector3(1f, 0.66f, 0.50f) });
                _flare = new VegetaKiStrokes(parent, false);
                _flare.FlareTint(Red);
                _ring = VegetaKiMoves.Ring(parent, new[] { new Vector3(1f, 0.18f, 0.10f), new Vector3(1f, 0.72f, 0.55f) });
                Vector3[] c = { new Vector3(1f, 0.2f, 0.1f), new Vector3(1f, 0.8f, 0.6f) };
                _a = new VegetaKiMoves.Sparks(parent, c, 16, 165f, 450f, 200f, 0.28f, 8, 5f);
                _b = twice ? new VegetaKiMoves.Sparks(parent, c, 14, 160f, 430f, 200f, 0.28f, 16, 5f) : null;
            }

            // <p>: how full, 0..1; <ringAt>, <again>: when the ring bursts out
            internal void Set(Vector2 at, float p, float fade, float t, float ringAt, float again)
            {
                bool on = p > 0f && fade > 0.01f;
                VegetaKiMoves.SetBall(_ball, at, on ? 8f + 19f * p : 0f, t, 0f, fade);
                _flare.Begin();
                if (on) { _flare.Flare(0f, 0f, 17f + 20f * p, 3f, fade * Mathf.Min(1f, 0.35f + 0.55f * p)); }
                _flare.Show(at, 1f, t, 1f);
                float u = t >= again ? t - again : t - ringAt;
                bool ring = u >= 0f && u < 0.30f;
                VegetaKiMoves.SetRing(_ring, at, Vector2.One * (20f + 98f * VegetaKiMoves.Out(u / 0.26f)), t, ring ? 1f - VegetaKiMoves.Win(u, 0.08f, 0.28f) : 0f, 1.1f);
                _a.Set(at, t - ringAt);
                if (_b != null) { _b.Set(at, t - again); }
            }
        }

        // ki torn out of <from> into <to>: a first burst of <first>, then <then> more every 0.3 s for <seconds>; with <gem> the palm gem takes it in until <hold>
        internal static void Drain(Node layer, Vector2 from, Func<Vector2> to, Func<bool> flowing, int first, int then, float seconds, bool gem, float hold)
        {
            int more = seconds > 0f ? Math.Max(1, (int)(seconds / 0.3f + 0.001f)) : 0, count = Math.Min(34, first + more * then);
            Node2D holder = Holder(layer, "A19Drain");
            VegetaKiStrokes ki = new VegetaKiStrokes(holder, false);
            float[] start = new float[count];
            bool[] stopped = new bool[count];
            Sprite2D[] ball = new Sprite2D[count];
            VegetaKiMoves.Sparks[] torn = new VegetaKiMoves.Sparks[count];
            Vector3[] spark = { Orange, new Vector3(1f, 0.90f, 0.62f) };
            float last = 0f;
            for (int i = 0; i < count; i++)
            {
                start[i] = i < first ? 0.03f * i : 0.30f + 0.30f * ((i - first) / then) + 0.03f * ((i - first) % then);
                last = Mathf.Max(last, start[i]);
                if (Radius(i) > 9.5f) { ball[i] = VegetaKiMoves.Ball(holder, spark); }
                if (i % 3 == 0) { torn[i] = new VegetaKiMoves.Sparks(holder, spark, 6, 120f, 300f, -200f, 0.16f, i + 4, 4.5f, 0.05f); }
            }
            Gem g = gem ? new Gem(holder, true) : null;
            Run(holder, Mathf.Max(last + 0.5f, gem ? hold + 0.3f : 0f), delegate (float t)
            {
                Vector2 b = to(), mid = (from + b) / 2f + new Vector2(0f, -200f);
                bool flow = flowing();
                float full = 0f;
                ki.Begin();
                for (int i = 0; i < count; i++)
                {
                    if (!flow && t < start[i]) { stopped[i] = true; }
                    if (torn[i] != null) { torn[i].Set(from, stopped[i] ? -1f : t - start[i]); }
                    float u = (t - start[i]) / 0.45f;
                    if (stopped[i] || u <= 0f || u >= 1f) { VegetaKiMoves.Hide(ball[i]); if (!stopped[i]) { full += 0.055f * VegetaKiMoves.Win(t, start[i] + 0.42f, start[i] + 0.48f); } continue; }
                    full += 0.055f * VegetaKiMoves.Win(t, start[i] + 0.42f, start[i] + 0.48f);
                    float k = Mathf.Pow(u, 1.25f), size = Radius(i) * (1f - 0.35f * k) * Mathf.Min(1f, u * 6f);
                    Vector3 c = Orange.Lerp(Red, Step(0.30f, 0.95f, k));
                    Vector2 a = from + new Vector2((Rnd(i, 5f) - 0.5f) * 46f, (Rnd(i, 6f) - 0.5f) * 110f), bend = mid + new Vector2((Rnd(i, 3f) - 0.5f) * 170f, (Rnd(i, 4f) - 0.35f) * 210f);
                    Func<float, Vector2> path = v => Bend(a, bend, b, v);
                    Drop(ki, path, k, 0.34f, size * 1.05f, i, c);
                    if (ball[i] != null) { VegetaKiMoves.SetBall(ball[i], path(k), size * 0.9f, t + i); Tint(ball[i], c); }
                }
                ki.Show(Vector2.Zero, 1f, t, 1f);
                if (g != null)
                {
                    float p = Mathf.Min(1f, full) * 0.75f + 0.35f * (Bell(t, 0.53f, 0.07f) + Bell(t, hold - 0.05f, 0.07f));
                    g.Set(b, t > 0.34f ? Mathf.Min(p, 1.1f) : 0f, 1f - VegetaKiMoves.Win(t, hold - 0.10f, hold), t, 0.48f, hold - 0.14f);
                }
            });
        }

        private static float Radius(int i) { return 7.5f + 7f * Mathf.Pow(Rnd(i, 7f), 1.5f); }

        // ki pulled in from all round the palm gem, which swells and bursts out in a ring
        internal static void Gather(Node layer, Func<Vector2> gemAt, float reach)
        {
            const int count = 32;
            Node2D holder = Holder(layer, "A19Gather");
            VegetaKiStrokes ki = new VegetaKiStrokes(holder, false);
            Sprite2D[] ball = new Sprite2D[count];
            for (int i = 0; i < count; i++) { if (7f + 8.5f * Mathf.Pow(Rnd(i, 7f), 1.5f) > 10.5f) { ball[i] = VegetaKiMoves.Ball(holder, VegetaKiMoves.Gold); } }
            Gem g = new Gem(holder, false);
            Vector3 amber = new Vector3(1f, 0.58f, 0.04f);
            Run(holder, 1.25f, delegate (float t)
            {
                Vector2 b = gemAt();
                ki.Begin();
                for (int i = 0; i < count; i++)
                {
                    float u = (t - 0.12f - 0.35f * Rnd(i, 1f)) / (0.30f + 0.14f * Rnd(i, 2f));
                    if (u <= 0f || u >= 1f) { VegetaKiMoves.Hide(ball[i]); continue; }
                    float k = u * u, far = reach * (0.62f + 0.75f * Rnd(i, 3f)), curl = (Rnd(i, 5f) > 0.5f ? 1f : -1f) * (0.45f + 0.6f * Rnd(i, 6f)), an = Mathf.Tau * ((i * 0.618f) % 1f);
                    float size = (7f + 8.5f * Mathf.Pow(Rnd(i, 7f), 1.5f)) * Mathf.Min(1f, u * 5f) * (1f - 0.35f * k);
                    Vector3 c = amber.Lerp(Red, Step(0.25f, 0.9f, k));
                    Func<float, Vector2> path = v => b + new Vector2(Mathf.Cos(an + curl * v), Mathf.Sin(an + curl * v) * 0.86f) * (far * (1f - v));
                    Drop(ki, path, k, 0.42f, size, i, c);
                    if (ball[i] != null) { VegetaKiMoves.SetBall(ball[i], path(k), size * 0.85f, t + i); Tint(ball[i], c); }
                }
                ki.Show(Vector2.Zero, 1f, t, 1f);
                g.Set(b, t > 0.40f ? 0.75f * VegetaKiMoves.Win(t, 0.42f, 0.80f) + 0.45f * Bell(t, 0.86f, 0.07f) : 0f, 1f - VegetaKiMoves.Win(t, 0.95f, 1.05f), t, 0.84f, 99f);
            });
        }

        // where a ball of the Ki Volley lands: the ki bursts, burns away from the inside and throws sparks
        internal static void Landing(Node layer, Vector2 at, int k)
        {
            Node2D holder = Holder(layer, "A19KiBurst");
            Sprite2D burst = VegetaKiMoves.Ball(holder, VegetaKiMoves.Gold);
            VegetaKiMoves.Sparks sparks = new VegetaKiMoves.Sparks(holder, VegetaKiMoves.Gold, 14, 240f, 580f, 500f, 0.28f, 41 + k);
            Run(holder, 0.36f, delegate (float t) { VegetaKiMoves.SetBurst(burst, at, 50f, t, 0.32f, t + k); sparks.Set(at, t); });
        }

        // ---------------- Power Surge: a bright gold aura that grows out of his own outline, licks of ki standing off his body and
        // sweeping up, flaring three times.
        private const string Outline = "res://Vegeta/Images/Vfx/android19_surge_outline.png";
        private const float High = 760f, Low = 60f, Wide = 520f, MaskW = 520f, MaskH = 520f, MaskLow = 60f, SurgeEnd = 1.22f;

        private const string AuraCode = "shader_type canvas_item; render_mode unshaded, blend_premul_alpha;\n"
            + "uniform sampler2D body : filter_linear, repeat_disable; uniform float t; uniform float up_to; uniform float flare; uniform vec4 box; uniform vec3 mask; // box: left, low, width, height; mask: width, height, low (screen units)\n"
            + VegetaKiMoves.Noise
            + "void fragment() {\n"
            + " float u = box.x + UV.x * box.z; float up = box.y + (1.0 - UV.y) * box.w; float grow = up_to * (1.0 + 0.30 * flare); float f = 0.0; float g = 0.0;\n"
            + " float n1 = noise(vec2(u * 0.030 + 40.0, up * 0.0085 - t * 4.6 + 30.0)); float n2 = noise(vec2(u * 0.075 + 90.0, up * 0.016 - t * 7.5 + 60.0));\n"
            + " float len = (46.0 + 150.0 * pow(clamp((n1 - 0.22) / 0.55, 0.0, 1.0), 1.5) + 46.0 * (n2 - 0.3)) * grow; float sway = (noise(vec2(u * 0.012 + 9.0, up * 0.011 - t * 3.2 + 70.0)) - 0.5) * 70.0;\n"
            + " for (int j = 0; j < 13; j++) {\n"
            + "  float s = float(j) / 12.0; float wider = 1.0 + (0.17 + 0.10 * (1.0 - s)) * sqrt(s) * grow; vec2 q = vec2((u + sway * s * s) / wider / mask.x + 0.5, 1.0 - (up - s * len + mask.z) / mask.y);\n"
            + "  vec4 b = texture(body, q); f = max(f, b.r * (1.0 - s * 0.80)); g = max(g, b.g * (1.0 - s * 0.80));\n"
            + " }\n"
            + " float ground = smoothstep(-26.0, 6.0, up); f = f * ground; g = g * smoothstep(-60.0, 6.0, up); float hot = smoothstep(0.16, 0.62, f + (n2 - 0.5) * 0.34); float white = smoothstep(0.44, 0.90, f + (n1 - 0.5) * 0.42 + 0.10 * flare);\n"
            + " vec3 c = mix(vec3(1.0, 0.66, 0.05), vec3(1.0, 0.90, 0.30), hot); c = mix(c, vec3(1.0, 1.0, 0.86), white); float on = min(1.0, up_to * 3.0);\n"
            + " float a = clamp(smoothstep(0.10, 0.17, f) * 1.05 * on, 0.0, 0.97); float light = clamp(1.4 * g + 2.5 * f, 0.0, 0.92) * (1.0 - a);\n"
            + " COLOR = vec4(c * a + vec3(1.0, 0.84, 0.28) * (light * (1.0 - a)), a + light * (1.0 - a));\n"
            + "}\n";

        private static Shader s_aura;

        internal static bool Surge(Sprite2D s, Func<Vector2> feet)
        {
            if (s == null || !s.IsInsideTree() || !ResourceLoader.Exists(Outline, "")) { return false; }
            if (s_aura == null || !GodotObject.IsInstanceValid(s_aura)) { s_aura = new Shader(); s_aura.Code = AuraCode; }
            ShaderMaterial m = new ShaderMaterial(); m.Shader = s_aura;
            m.SetShaderParameter("body", ResourceLoader.Load<Texture2D>(Outline, null, ResourceLoader.CacheMode.Reuse));
            m.SetShaderParameter("box", new Vector4(-Wide / 2f, -Low, Wide, High + Low)); m.SetShaderParameter("mask", new Vector3(MaskW, MaskH, MaskLow));
            Node2D holder = new Node2D(); holder.Name = "A19Surge"; holder.ShowBehindParent = true;
            s.AddChild(holder, false, Node.InternalMode.Disabled);
            Sprite2D wide = Light(holder, new Color(1f, 0.74f, 0.18f));
            Sprite2D aura = VegetaChargeOrb.Make("A19SurgeAura", m); aura.ZIndex = 0;
            holder.AddChild(aura);
            Sprite2D flash = Light(s, new Color(1f, 0.95f, 0.70f));
            Run(holder, SurgeEnd, delegate (float t)
            {
                if (!GodotObject.IsInstanceValid(s) || !s.IsInsideTree() || !GodotObject.IsInstanceValid(flash)) { return; }
                float k = Mathf.Abs(s.GlobalScale.Y) / 0.3516f, lv = Step(0f, 0.14f, t) * (1f - Step(0.86f, 1.20f, t)), fl = Bell(t, 0.15f, 0.085f) + Bell(t, 0.42f, 0.085f) + Bell(t, 0.69f, 0.085f), side = s.FlipH ? -k : k;
                Vector2 foot = feet(), mid = foot - new Vector2(0f, 178f * k);
                aura.Visible = lv > 0.01f;
                aura.GlobalTransform = new Transform2D(new Vector2(side * Wide / 4f, 0f), new Vector2(0f, k * (High + Low) / 4f), foot + new Vector2(0f, -k * (High - Low) / 2f));
                m.SetShaderParameter("t", t); m.SetShaderParameter("up_to", lv); m.SetShaderParameter("flare", fl);
                Spread(wide, mid, 430f * k, 0.30f * lv * (1f + 0.5f * fl)); Spread(flash, mid, 330f * k, 0.34f * Bell(t, 0.12f, 0.07f));
                float li = 0.75f * lv * (0.6f + 0.6f * fl);
                s.Modulate = new Color(1f + 0.35f * li, 1f + 0.25f * li, 1f - 0.15f * li, s.Modulate.A);
                if (t >= SurgeEnd - 0.001f) { flash.QueueFree(); }
            });
            return true;
        }

        // a soft light: 1 in the middle, falling away to nothing at the rim
        private static Sprite2D Light(Node parent, Color c)
        {
            Sprite2D g = new Sprite2D(); g.Texture = VegetaCombatPresentation.CreateRadialGlowTexture(128, c, c) as Texture2D; g.Material = VegetaCombatPresentation.CreateAdditiveMaterial() as Material; g.Visible = false;
            parent.AddChild(g);
            return g;
        }

        private static void Spread(Sprite2D g, Vector2 at, float radius, float strong)
        {
            g.Visible = strong > 0.005f;
            g.GlobalTransform = new Transform2D(0f, Vector2.One * (radius / 64f), 0f, at);
            g.Modulate = new Color(1f, 1f, 1f, Mathf.Clamp(strong, 0f, 1f));
        }
    }
}
