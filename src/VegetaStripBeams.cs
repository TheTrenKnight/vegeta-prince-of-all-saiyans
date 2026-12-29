using System;
using System.Collections.Generic;
using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Vfx.Utilities;
using VegetaMod.VegetaCode.Characters;
using VegetaMod.VegetaCode.Cards;
using VegetaMod.VegetaCode.Monsters.Cell;

namespace VegetaMod.VegetaCode.Presentation
{
    // Every beam in Limit Ultra Kamehameha's style.
    // - VegetaFxBeam.GalickShader -> GalickShader: Galick Gun / Father-Son Galick Gun (purple), Final Shine Attack (green), anything
    //   else on that path (blue); every form and the Great Ape (from his mouth), same 0.26 / 0.34 / 0.3 s timing, the same muzzle orb
    //   (VegetaKiArt.BeamOrb).
    // - VegetaFinalFlashLook.UpdateCone -> UpdateCone: Final Flash (gold) and God Final Flash (pale lemon + blue bolts riding the
    //   beam) drawn as strips instead of the jagged cone, same widths (90 -> 760 px) and times.
    // - VegetaCellBeamEffects.ShaderBeam -> CellBeam: Cell's Kamehamehas, Special Beam Cannon (gold + a spiral), Finger Beam, in his
    //   phase's colour (violet, or gold for Full Power); replaces the shader beam + the picture beam laid over it.
    // - VegetaCellBeamEffects.Beam -> SolarBeam: the Solar Kamehameha's beam (blue strips, 120 -> 580 px tall) with the same pose,
    //   body copy, floor gouge, dust, chunks, bursts and shake as before.
    public static class VegetaStripBeams
    {
        private const string Dir = "res://Vegeta/Images/Charui/";
        public const string Blue = Dir + "vegeta_gogeta_luk_beam.png";
        public const string Purple = Dir + "vegeta_beam_purple.png";
        public const string Green = Dir + "vegeta_beam_green.png";
        public const string Gold = Dir + "vegeta_beam_gold.png";
        public const string Lemon = Dir + "vegeta_beam_lemon.png";
        private const float SegTex = 260f;          // one strip, in the slice's pixels
        private const float SliceW = 800f, SliceH = 1400f;
        private const float SliceR = 625f;          // the slice's visible half-height in its own pixels
        private const float StripW = 47.6f;         // one strip on screen (260 x 0.176 x 1.04, as Limit Ultra at Gogeta's size)

        private static Texture2D s_glow;
        private static readonly Random s_rng = new Random(306);

        public static Texture2D Slice(string path)
        {
            return ResourceLoader.Exists(path, "") ? ResourceLoader.Load<Texture2D>(path, null, ResourceLoader.CacheMode.Reuse) : null;
        }

        private static Texture2D Glow()
        {
            if (s_glow != null && GodotObject.IsInstanceValid(s_glow)) { return s_glow; }
            Gradient g = new Gradient();
            g.SetColor(0, new Color(1, 1, 1, 1)); g.SetOffset(0, 0f);
            g.SetColor(1, new Color(1, 1, 1, 0)); g.SetOffset(1, 1f);
            g.AddPoint(0.45f, new Color(1, 1, 1, 0.55f));
            GradientTexture2D t = new GradientTexture2D();
            t.Gradient = g; t.Fill = GradientTexture2D.FillEnum.Radial; t.FillFrom = new Vector2(0.5f, 0.5f); t.FillTo = new Vector2(1f, 0.5f);
            t.Width = 128; t.Height = 128;
            s_glow = t;
            return s_glow;
        }

        private static float Win(float t, float a, float b) { return Mathf.Clamp((t - a) / (b - a), 0f, 1f); }
        private static float EaseIn(float x) { x = Mathf.Clamp(x, 0f, 1f); return x * x; }
        private static float Hash2(float a, float b) { float v = Mathf.Sin(a * 12.9898f + b * 78.233f) * 43758.5453f; return v - Mathf.Floor(v); }

        // lays <segs> along from + dir * x for x in [0, blen]; half-height r0 at the muzzle growing to r1 at <total> (pow 1.2)
        private static void Lay(List<Sprite2D> segs, float t, Vector2 from, Vector2 dir, float blen, float total, float r0, float r1, float grownBy, float alpha)
        {
            float scroll = t * 2600f; scroll -= Mathf.Floor(scroll / SliceW) * SliceW;
            bool flip = ((int)(t * 10f)) % 2 == 0;
            float pulse = 1f + 0.05f * Mathf.Sin(t * 22f);
            float ang = dir.Angle();
            for (int i = 0; i < segs.Count; i++)
            {
                Sprite2D s = segs[i];
                if (!GodotObject.IsInstanceValid(s)) { continue; }
                float x0 = i * StripW;
                if (alpha <= 0f || x0 > blen) { s.Visible = false; continue; }
                s.Visible = true;
                float r = (r0 + (r1 - r0) * Mathf.Pow(Mathf.Clamp(x0 / Math.Max(total, 1f), 0f, 1f), 1.2f) * grownBy) * pulse;
                float rx = SliceW - scroll + i * SegTex; rx -= Mathf.Floor(rx / SliceW) * SliceW;
                s.RegionRect = new Rect2(rx, 0, SegTex, SliceH);
                s.GlobalTransform = new Transform2D(ang, new Vector2(StripW / SegTex * 1.04f, r / SliceR * (flip ? -1f : 1f)), 0f, from + dir * (x0 + StripW / 2f));
                float a = x0 + StripW < blen ? 1f : Mathf.Clamp((blen - x0) / StripW, 0f, 1f);
                s.Modulate = new Color(1, 1, 1, a * alpha);
            }
        }

        private static List<Sprite2D> MakeStrips(Node parent, Texture2D slice, int count, int z)
        {
            List<Sprite2D> segs = new List<Sprite2D>();
            for (int i = 0; i < count; i++)
            {
                Sprite2D s = new Sprite2D(); s.Texture = slice; s.RegionEnabled = true; s.TextureRepeat = CanvasItem.TextureRepeatEnum.Enabled;
                s.Visible = false; s.ZIndex = z;
                parent.AddChild(s); segs.Add(s);
            }
            return segs;
        }

        // a holder at the world origin, unscaled, so children can be placed by GlobalTransform whatever the parent is
        private static Node2D Holder(Node parent, string name, int z)
        {
            Node2D h = new Node2D(); h.Name = name; h.ZIndex = z;
            parent.AddChildSafely(h);
            h.GlobalScale = Vector2.One; h.GlobalRotation = 0f; h.GlobalPosition = Vector2.Zero;
            return h;
        }

        // one complete beam: after <delay> its head travels <total> px in <grow> s (ease-in), holds, fades
        public static void Run(Node parent, Vector2 from, Vector2 dir, float total, Texture2D slice, float r0, float r1, float delay, float grow, float hold, float fade, int z, Color glow, bool spiral)
        {
            Node2D h = Holder(parent, "VegetaStripBeamFx", z);
            List<Sprite2D> segs = MakeStrips(h, slice, (int)(total / StripW) + 2, 0);
            Sprite2D head = new Sprite2D(); head.Texture = Glow(); head.Material = VegetaFxKit.Additive(); head.Visible = false; h.AddChild(head);
            Line2D sp = null, sp2 = null;
            if (spiral)
            {
                sp = new Line2D(); sp.Width = 6f; sp.DefaultColor = new Color(glow.R, glow.G, glow.B, 0); sp.Material = VegetaFxKit.Additive(); h.AddChild(sp);
                sp2 = new Line2D(); sp2.Width = 2.4f; sp2.DefaultColor = new Color(1, 1, 1, 0); sp2.Material = VegetaFxKit.Additive(); h.AddChild(sp2);
            }
            float end = delay + grow + hold + fade;
            Tween tw = h.CreateTween();
            tw.TweenMethod(Callable.From<float>(delegate (float t)
            {
                if (!GodotObject.IsInstanceValid(h)) { return; }
                float fly = EaseIn(Win(t, delay, delay + grow));
                float alpha = t < delay ? 0f : 1f - Win(t, delay + grow + hold, end);
                float blen = total * fly;
                Lay(segs, t, from, dir, blen, total, r0, r1, fly, alpha);
                float rh = r0 + (r1 - r0) * fly;
                if (GodotObject.IsInstanceValid(head))
                {
                    head.Visible = t >= delay && fly < 1f;
                    head.GlobalPosition = from + dir * blen; head.GlobalScale = new Vector2(1.4f, 2f) * (Math.Min(rh, 280f) / 60f);
                    head.Modulate = new Color(1, 1, 1, 0.85f);
                }
                if (sp != null && GodotObject.IsInstanceValid(sp))
                {
                    int n = 90;
                    Vector2[] pts = VegetaShapePool.Take(n + 1);
                    Vector2 nrm = new Vector2(-dir.Y, dir.X);
                    for (int i = 0; i <= n; i++) { float u = (float)i / n * blen; pts[i] = from + dir * u + nrm * Mathf.Sin(u * 0.045f - t * 40f) * (r0 * 2.4f); }
                    sp.Points = pts; sp2.Points = pts;
                    sp.DefaultColor = new Color(glow.R, glow.G, glow.B, 0.9f * alpha); sp2.DefaultColor = new Color(1, 1, 1, 0.8f * alpha);
                }
            }), 0f, end, end);
            tw.TweenCallback(Callable.From(new Action(h.QueueFreeSafely)));
        }

        // how far to reach so the beam runs off the visible screen (plus <past> px)
        private static float Reach(Node parent, Vector2 from, Vector2 dir, float atLeast, float past)
        {
            float reach = atLeast;
            try
            {
                Rect2 vr = parent.GetViewport().GetVisibleRect();
                float edge = dir.X >= 0f ? vr.End.X : vr.Position.X;
                float dx = Math.Abs(dir.X) < 0.2f ? 0.2f : Math.Abs(dir.X);
                reach = Math.Max(reach, Math.Abs(edge - from.X) / dx + past);
            }
            catch (Exception __caught1) { VegetaMod.VegetaCode.Characters.VegetaLog.Caught(__caught1, "VegetaStripBeams"); }
            return reach;
        }

        // Vegeta's Galick Gun, Final Shine, Final Flash and God Final Flash, the Great Ape's mouth beam, Vegito's two Kamehamehas.
        // Colours = VegetaKiBall's.
        public const string Orange = "orange", Turquoise = "turquoise";
        internal const string DodoriaPink = "dodoria pink", DodoriaOrange = "dodoria orange";
        internal const float Ball = 34f;             // the ball in his palms, in game px
        private const string BeamCode =
            "shader_type canvas_item; render_mode unshaded, blend_premul_alpha;\n"
            + "uniform vec3 glow; uniform vec3 pale; uniform vec4 box; // x from, y from, width, height in px, 0,0 = his palms\n"
            + "uniform float t; uniform float blen; uniform float total; uniform float r1; uniform float orb; uniform float fade;\n"
            + "uniform float burn = 0.0; uniform float warm = 0.0; // Dodoria's Maximum Buster: how far it has gone over from a solid beam to dying light, and from white to orange\n"
            + "uniform float hand = 0.0; // how far the glow steps back on the side of his hands, 0..1\n"
            + VegetaKiMoves.Corner
            + "float noise(vec2 p) { vec2 i = floor(p); vec2 f = p - i; f = f * f * (3.0 - 2.0 * f);\n"
            + " return mix(mix(hc(i), hc(i + vec2(1.0, 0.0)), f.x), mix(hc(i + vec2(0.0, 1.0)), hc(i + vec2(1.0, 1.0)), f.x), f.y); }\n"
            // streaks that stream off the edge, leaning forward along the flight; q = place along the beam, o = distance from the edge in glow lengths, d = the same in px
            + "float streaks(float q, float o, float d, float sd, float f, float s, float lo, float hi, float sharp, float lean) {\n"
            + " if (o >= hi) { return 0.0; }\n"
            + " float p = q - d * lean; float k = clamp((noise(vec2(p * f + s, sd + s)) - 0.25) / 0.6, 0.0, 1.0); float len = lo + (hi - lo) * k * k;\n"
            + " return pow(clamp(1.0 - o / len, 0.0, 1.0), 1.3) * smoothstep(sharp, sharp + 0.35, noise(vec2(p * f * 2.7 + s * 3.0, sd + 80.0)));\n"
            + "}\n"
            + "void fragment() {\n"
            + " float X = box.x + UV.x * box.z; float Y = box.y + UV.y * box.w; float av = abs(Y); float sd = Y < 0.0 ? 37.0 : 0.0; float q = X - t * 2600.0;\n"
            + " float far = orb + (r1 - orb) * (blen < total ? smoothstep(0.0, orb * 6.0, blen) : 1.0); float e = (far - orb) / total; float cn = 1.0 / sqrt(1.0 + e * e);\n"
            + " float r = (orb / cn + e * X) * (1.0 + 0.02 * sin(t * 22.0) * smoothstep(0.0, orb * 4.0, X));\n"
            + " r = max(r * (1.0 + 0.1 * (noise(vec2(q * 0.007, sd + t * 3.0)) - 0.5) * smoothstep(0.0, orb * 7.0, X)), 1.0);\n"
            + " float unit = mix(orb, min(16.0 + 0.30 * r, 95.0), smoothstep(-orb, orb * 4.0, X)); float head = blen < total ? max(blen - r, 0.0) : 1000000.0;\n"
            + " float ball = length(vec2(X, Y)) - orb; float d = X > -av * e ? (av - r) * cn : ball;\n"   // outside the beam and its ball, px
            + " if (blen < total) { if (X > head) { d = length(vec2(X - head, av)) - r; } d = min(d, ball); }\n"
            + " float ob = d / unit;\n"
            + " float o = max(ob, 0.0);\n"
            + " float disc = 1.0 - smoothstep(-0.05, 0.045, ob);\n"
            + " float st = 0.0; float so = max(ob, 0.0); float dd = max(d, 0.0);\n"
            + " if (X > 0.0 && X < head) {\n"
            + "  st = max(streaks(q, so, dd, sd, 0.010, 2.0, 0.35, 2.9, 0.34, 2.6), streaks(q, so, dd, sd, 0.026, 6.0, 0.20, 1.5, 0.30, 2.2) * 0.9);\n"
            + "  st = max(st, streaks(q, so, dd, sd, 0.060, 9.0, 0.12, 0.7, 0.24, 1.9) * 0.9) * smoothstep(orb * 0.3, orb * 3.0, X) * (1.0 - smoothstep(head - r * 2.0, head, X));\n"
            + " }\n"
            + " float wide = pow(clamp(1.0 - (o + 1.0) / (3.9 * (1.0 + 0.05 * sin(t * 23.0))), 0.0, 1.0), 1.8);\n"
            + " vec3 c = glow * (exp(-o * 2.2) + wide * 0.85) + pale * exp(-o * 9.0) * 0.45 + (glow * 0.60 + pale * 0.40) * st * 1.05;\n"
            + " float v = clamp(av / r, 0.0, 1.2); float tint = smoothstep(0.55, 1.0, v) * 0.50;\n"
            + " tint = min(tint + smoothstep(0.52, 0.80, noise(vec2(q * 0.005, v * 9.0 + sd + 5.0))) * smoothstep(0.45, 0.95, v) * 0.40, 0.85);\n"
            + " tint *= 1.0 - 0.8 * smoothstep(0.80, 1.0, sin(X * 0.012 - t * 31.0));\n"                                          // white pulses shooting out
            + " tint *= smoothstep(orb * 0.6, orb * 2.2, X);\n"
            + " c = c * (1.0 - disc) + disc * (1.0 - (1.0 - pale) * tint);\n"
            + " float al = clamp(disc + max(exp(-o * 3.2) * 0.80, st * 0.5) * (1.0 - disc), 0.0, 1.0);\n"
            + " float rim = smoothstep(0.0, 50.0, UV.y * box.w) * smoothstep(0.0, 50.0, (1.0 - UV.y) * box.w) * smoothstep(0.0, orb, X - box.x);\n"
            + " rim *= 1.0 - hand * smoothstep(0.05, 0.75, -X / max(length(vec2(X, Y)), 0.001)) * (1.0 - disc);\n"
            + " if (burn + warm > 0.0) { float hw = orb + (r1 - orb) * clamp(X / total, 0.0, 1.0); float hot = exp(-pow(av / (0.55 * hw), 2.0)); float dim = 1.0 - smoothstep(0.0, 1.0, clamp((av / hw - 0.45) / 0.60, 0.0, 1.0));\n"
            + "  c *= mix(vec3(1.0), mix(vec3(1.0, 0.50, 0.05), vec3(1.0, 0.88, 0.42), hot), warm) * (1.0 - burn * (1.0 - dim * (0.45 + 0.55 * hot))); COLOR = vec4(c * (1.0 - burn + burn * fade), al * (1.0 - burn)) * rim; }\n"
            + " else { COLOR = vec4(c, al) * rim * fade; }\n"
            + "}\n";
        private static Shader s_beam;

        private static Vector3[] ColoursOf(string path)
        {
            switch (path)
            {
                case Purple: return VegetaKiBall.Purple;
                case Gold: return VegetaKiBall.Gold;
                case Lemon: return VegetaKiBall.Lemon;
                case Green: return VegetaKiBall.Green;
                case Orange: return VegetaKiBall.Orange;
                case Turquoise: return VegetaKiBall.Turquoise;
                case DodoriaPink: return new Vector3[] { new Vector3(1f, 0.14f, 0.56f), new Vector3(1f, 0.78f, 0.90f) };
                case DodoriaOrange: return new Vector3[] { new Vector3(1f, 0.52f, 0.03f), new Vector3(1f, 0.93f, 0.52f) };
                default: return VegetaKiBall.Blue;
            }
        }

        // draws the beam from <from> along <dir>, <blen> of <total> px long, out of a ball of radius <orb>, straight on to the half-height r1 at <total>; called every step, makes its one sprite on the first call
        public static void Smooth(Node2D holder, string path, float t, Vector2 from, Vector2 dir, float blen, float total, float r1, float fade, float orb = Ball, float hand = 0f, float burn = 0f, float warm = 0f)
        {
            Sprite2D s = holder.GetNodeOrNull<Sprite2D>("VegetaSmoothBeam");
            float left = -orb * 4.2f, high = 2f * (r1 * 1.08f + 290f), wide = total - left;      // room for the widest glow
            if (s == null)
            {
                if (s_beam == null || !GodotObject.IsInstanceValid(s_beam)) { s_beam = new Shader(); s_beam.Code = BeamCode; }
                Vector3[] c = ColoursOf(path);
                ShaderMaterial m = new ShaderMaterial(); m.Shader = s_beam;
                m.SetShaderParameter("glow", c[0]); m.SetShaderParameter("pale", c[1]);
                s = new Sprite2D(); s.Name = "VegetaSmoothBeam"; s.Texture = Glow(); s.Material = m;
                holder.AddChild(s);
            }
            ShaderMaterial mat = (ShaderMaterial)s.Material;
            mat.SetShaderParameter("r1", r1); mat.SetShaderParameter("orb", orb); mat.SetShaderParameter("total", total); mat.SetShaderParameter("hand", hand);
            if (burn + warm > 0f) { mat.SetShaderParameter("burn", burn); mat.SetShaderParameter("warm", warm); }
            mat.SetShaderParameter("box", new Vector4(left, -high * 0.5f, wide, high));
            mat.SetShaderParameter("t", t); mat.SetShaderParameter("blen", blen); mat.SetShaderParameter("fade", Mathf.Clamp(fade, 0f, 1f));
            Vector2 size = s.Texture.GetSize();
            s.GlobalTransform = new Transform2D(dir.Angle(), new Vector2(wide / size.X, high / size.Y), 0f, from + dir * (left + wide * 0.5f));
        }

        // how much the glow steps back on the side of his hands (Vegito, Gogeta, Cell)
        public const float Hands = 0.72f;

        // the ball he charged becomes the beam: <t> seconds after the shot.
        private const float Forward = 0.06f;
        private static void Leave(Node2D h, string path, float t, Vector2 was, float wasR, Vector2 from, Vector2 dir, float total, float grow, float r1, float fade, float orb)
        {
            float go = was.DistanceTo(from) > 4f ? Forward : 0f;
            float with = go > 0f ? Smoother(Win(t, 0f, go)) : 1f, radius = Mathf.Lerp(wasR, orb, Smoother(Win(t, 0f, go + 0.06f)));
            float blen = t < go ? 1f : Math.Max(total * EaseIn(Win(t, go, grow)), 1f);
            Smooth(h, path, t, was.Lerp(from, with), dir, blen, total, r1, fade, radius, Hands * with);
        }
        private static float Smoother(float x) { return x * x * (3f - 2f * x); }

        // one complete smooth beam (same clock as Run): after <delay> its head travels <total> px in <grow> s, holds, fades.
        internal static void RunSmooth(Node parent, string path, Vector2 from, Vector2 dir, float total, float r0, float r1, float delay, float grow, float hold, float fade, int z, float orb, bool spiral)
        {
            Node2D h = Holder(parent, "VegetaSmoothBeamFx", z);
            Line2D sp = null, sp2 = null;
            if (spiral)
            {
                sp = new Line2D(); sp.Width = 6f; sp.DefaultColor = new Color(1f, 0.84f, 0.27f, 0f); sp.ZIndex = 1; h.AddChild(sp);
                sp2 = new Line2D(); sp2.Width = 2.6f; sp2.DefaultColor = new Color(1f, 1f, 0.94f, 0f); sp2.ZIndex = 1; h.AddChild(sp2);
            }
            float end = delay + grow + hold + fade;
            Tween tw = h.CreateTween();
            tw.TweenMethod(Callable.From<float>(delegate (float t)
            {
                if (!GodotObject.IsInstanceValid(h)) { return; }
                h.Visible = t >= delay;
                if (!h.Visible) { return; }
                float alpha = 1f - Win(t, delay + grow + hold, end), blen = Math.Max(total * EaseIn(Win(t, delay, delay + grow)), 1f);
                Smooth(h, path, t, from, dir, blen, total, r1, alpha, orb, Hands);
                if (sp == null || !GodotObject.IsInstanceValid(sp) || !GodotObject.IsInstanceValid(sp2)) { return; }
                int n = 90;
                Vector2[] pts = VegetaShapePool.Take(n + 1);
                Vector2 nrm = new Vector2(-dir.Y, dir.X);
                for (int i = 0; i <= n; i++) { float u = (float)i / n * blen; pts[i] = from + dir * u + nrm * Mathf.Sin(u * 0.045f - t * 40f) * (r0 * 2.1f * Math.Min(1f, u / 60f)); }
                sp.Points = pts; sp2.Points = pts;
                sp.DefaultColor = new Color(1f, 0.84f, 0.27f, 0.9f * alpha); sp2.DefaultColor = new Color(1f, 1f, 0.94f, 0.95f * alpha);
            }), 0f, end, end);
            tw.TweenCallback(Callable.From(new Action(h.QueueFreeSafely)));
        }

        // the ball a fired beam leaves from
        internal const float GalickBall = 46f, FlashBall = 42f;

        public static void SmoothFinalFlash(Node2D cone, float t, Vector2 from, Vector2 dir, float blen, float total, float fade, bool god)
        {
            foreach (Node n in cone.GetChildren()) { if (n.Name != "VegetaSmooth" && n is CanvasItem) { ((CanvasItem)n).Visible = false; } }
            Node2D h = cone.GetNodeOrNull<Node2D>("VegetaSmooth");
            if (h == null) { h = new Node2D(); h.Name = "VegetaSmooth"; cone.AddChild(h); }
            Smooth(h, god ? Lemon : Gold, t, from, dir, blen, total, 440f, fade, FlashBall, Hands);
            if (god) { Bolts(h, t, from, dir, Math.Max(blen, 1f), FlashBall, 440f, fade); }
        }

        public static void SmoothGalick(Node2D anchor, Vector2 from, Vector2 to, Color beam, Sprite2D model)
        {
            Vector2 was; float wasR;
            if (!VegetaChargeOrb.Take(model, out was, out wasR)) { was = from; wasR = GalickBall * 0.3f; }   // no ball in his hands before: it swells in front of his palms
            string path = beam.G > 0.6f && beam.G > beam.B ? Green : (beam.B > 0.8f && beam.R > 0.45f ? Purple : Blue);
            Vector2 d = to - from;
            Vector2 dir = d.LengthSquared() < 1f ? Vector2.Right : d.Normalized();
            float total = Reach(anchor, from, dir, d.Length() * 1.1f, 300f);
            Node2D h = Holder(anchor, "VegetaSmoothBeamFx", 24);
            Tween tw = h.CreateTween();
            tw.TweenMethod(Callable.From<float>(delegate (float t)
            {
                if (GodotObject.IsInstanceValid(h)) { Leave(h, path, t, was, wasR, from, dir, total, 0.26f, 380f, 1f - Win(t, 0.6f, 0.9f), GalickBall); }
            }), 0f, 0.9f, 0.9f);
            tw.TweenCallback(Callable.From(new Action(h.QueueFreeSafely)));
        }

        // ------------------------------------------------------------ Galick Gun / Final Shine / Great Ape (forward of
        // VegetaFxBeam.GalickShader: 900 px thick, grows 0.26 s, holds 0.34 s, fades 0.3 s, muzzle orb 2.6)
        public static bool GalickShader(Node2D anchor, Vector2 from, Vector2 to, Color beam, Color core)
        {
            try
            {
                string path = beam.G > 0.6f && beam.G > beam.B ? Green : (beam.B > 0.8f && beam.R > 0.45f ? Purple : Blue);
                Texture2D slice = Slice(path);
                if (slice == null || anchor == null) { return VegetaFxBeam.Beam(anchor, from, to, beam, core, 900f, 0.26f, 0.34f, 0.3f, false, 2.6f); }
                Vector2 d = to - from;
                Vector2 dir = d.LengthSquared() < 1f ? Vector2.Right : d.Normalized();
                float total = Reach(anchor, from, dir, d.Length() * 1.1f, 300f);
                Run(anchor, from, dir, total, slice, 100f, 380f, 0f, 0.26f, 0.34f, 0.3f, 24, beam, false);
                // the same hand orb as before
                Node2D orb = new Node2D(); orb.Name = "VegetaStripBeamOrb"; orb.ZIndex = 25;
                anchor.AddChild(orb);
                orb.GlobalScale = Vector2.One; orb.GlobalPosition = from; orb.GlobalRotation = dir.Angle();
                VegetaKiArt.BeamOrb(orb, beam, core, 900f, 2.6f, 0.26f, 0.34f, 0.3f);
                SceneTree tree = anchor.GetTree();
                if (tree != null) { tree.CreateTimer(1.2, true, false, false).Timeout += delegate { if (GodotObject.IsInstanceValid(orb)) { orb.QueueFree(); } }; }
                return true;
            }
            catch (Exception ex)
            {
                GD.PrintErr("[Vegeta][Vfx] strip beam (Galick) failed: " + ex.Message);
                return VegetaFxBeam.Beam(anchor, from, to, beam, core, 900f, 0.26f, 0.34f, 0.3f, false, 2.6f);
            }
        }

        // ------------------------------------------------------------ Final Flash / God Final Flash (forward of
        // VegetaFinalFlashLook.UpdateCone, called every step of the beam with the cone's start / end width and its alpha)
        public static void UpdateCone(Node2D cone, RandomNumberGenerator rng, Vector2 from, Vector2 to, float startGame, float endGame, float alpha, bool god)
        {
            try
            {
                foreach (Node n in cone.GetChildren())
                {
                    if (n.Name != "VegetaStrips" && n is CanvasItem) { ((CanvasItem)n).Visible = false; }
                }
                Node2D holder = cone.GetNodeOrNull<Node2D>("VegetaStrips");
                Texture2D slice = Slice(god ? Lemon : Gold);
                if (slice == null) { return; }
                if (holder == null)
                {
                    holder = new Node2D(); holder.Name = "VegetaStrips";
                    cone.AddChild(holder);
                }
                Vector2 d = to - from;
                float length = d.Length();
                if (length < 1f) { holder.Visible = false; return; }
                holder.Visible = true;
                Vector2 dir = d / length;
                List<Sprite2D> segs = new List<Sprite2D>();
                int need = (int)(length / StripW) + 2;
                int have = 0;
                foreach (Node n in holder.GetChildren()) { Sprite2D s = n as Sprite2D; if (s != null) { segs.Add(s); have++; } }
                if (have < need) { segs.AddRange(MakeStrips(holder, slice, need - have, 0)); }
                float t = Time.GetTicksMsec() / 1000f;
                // the cone's full widths (start -> end) as the beam's half-heights, a little fuller
                Lay(segs, t, from, dir, length, length, startGame * 0.58f, endGame * 0.58f, 1f, alpha);
                if (god) { Bolts(holder, t, from, dir, length, startGame * 0.58f, endGame * 0.58f, alpha); }
            }
            catch (Exception ex)
            {
                GD.PrintErr("[Vegeta][Vfx] strip beam (Final Flash) failed: " + ex.Message);
            }
        }

        // God Final Flash: blue lightning bolts racing along the beam (halo + white core), re-rolled 15 times a second
        private static void Bolts(Node2D holder, float t, Vector2 from, Vector2 dir, float length, float r0, float r1, float alpha)
        {
            Node2D box = holder.GetNodeOrNull<Node2D>("Bolts");
            if (box == null)
            {
                box = new Node2D(); box.Name = "Bolts"; holder.AddChild(box);
                for (int i = 0; i < 6; i++)
                {
                    Line2D a = new Line2D(); a.Width = 10f; a.Material = VegetaFxKit.Additive(); box.AddChild(a);
                    Line2D b = new Line2D(); b.Width = 4f; b.Material = VegetaFxKit.Additive(); box.AddChild(b);
                }
            }
            box.MoveToFront();
            float step = Mathf.Floor(t * 15f);
            Vector2 nrm = new Vector2(-dir.Y, dir.X);
            for (int i = 0; i < 6; i++)
            {
                Line2D a = (Line2D)box.GetChild(i * 2), b = (Line2D)box.GetChild(i * 2 + 1);
                float u0 = (t * 1.8f + Hash2(i, 2f)); u0 -= Mathf.Floor(u0); u0 *= length;
                float rr = r0 + (r1 - r0) * Mathf.Pow(Mathf.Clamp(u0 / Math.Max(length, 1f), 0f, 1f), 1.2f);
                Vector2 p0 = from + dir * u0 + nrm * (Hash2(i, step) - 0.5f) * 1.4f * rr;
                Vector2 p1 = p0 + dir * 280f + nrm * (Hash2(i + 3, step) - 0.5f) * 80f;
                Vector2[] pts = VegetaShapePool.Take(8);
                for (int k = 0; k < 8; k++) { float j = k == 0 || k == 7 ? 0f : (Hash2(k, step + i) - 0.5f) * 44f; pts[k] = holder.ToLocal(p0.Lerp(p1, k / 7f) + nrm * j); }
                bool on = Hash2(i, step + 7f) > 0.25f && length > 120f;
                a.Points = pts; b.Points = pts;
                a.DefaultColor = new Color(0.45f, 0.75f, 1f, on ? 0.95f * alpha : 0f);
                b.DefaultColor = new Color(1, 1, 1, on ? 0.9f * alpha : 0f);
            }
        }

        // ------------------------------------------------------------ the Solar Kamehameha (forward of VegetaCellBeamEffects.Beam; its
        // old body with the stretched picture swapped for blue strips: grow 0.7 s, hold 1.5 s, fade 0.35 s)
        internal static readonly Vector2 HandsAt = new Vector2(-353f, -71f);
        private const float Grow = 0.7f, Hold = 1.5f, Fade = 0.35f;
        private static readonly Color Ki = new Color(0.45f, 0.95f, 1.2f);

        public static void SolarBeam(Node layer, Sprite2D s, Texture2D fire, Texture2D beamArt, float ground, List<Vector2> hits)
        {
            BigBeam(layer, s, fire, beamArt, ground, hits, Grow, Hold, Fade, 120f, 580f);
        }

        // the Solar Kamehameha's beam with its own timing and size
        public static void BigBeam(Node layer, Sprite2D s, Texture2D fire, Texture2D beamArt, float ground, List<Vector2> hits, float Grow, float Hold, float Fade, float r0, float r1)
        {
            if (!GodotObject.IsInstanceValid(s)) { return; }
            try
            {
                VegetaCellBeamEffects.Pose(s, fire, Grow + Hold + Fade);
            }
            catch (Exception ex) { GD.PrintErr("[Vegeta][Cell] Solar pose skipped: " + ex.Message); }
            float orb = r1 > 500f ? 72f : 62f;
            Vector2 palms = s.ToGlobal(new Vector2(s.FlipH ? -HandsAt.X : HandsAt.X, HandsAt.Y) + s.Offset), hands = palms + Vector2.Left * (orb * 0.62f);
            float length = hands.X + 400f;

            // the gouge in the floor
            Polygon2D gouge = new Polygon2D();
            Vector2[] pts = new Vector2[24];
            for (int i = 0; i < pts.Length; i++) { float a = (float)Math.PI * 2f * i / pts.Length; pts[i] = new Vector2(-0.5f + 0.5f * (float)Math.Cos(a), 26f * (float)Math.Sin(a)); }
            gouge.Polygon = pts; gouge.Color = new Color(0.08f, 0.06f, 0.07f, 0.85f); gouge.ZIndex = 18;
            layer.AddChildSafely(gouge);
            gouge.GlobalPosition = new Vector2(hands.X, ground); gouge.Scale = new Vector2(0.001f, 1f);

            RunSmooth(layer, Blue, hands, Vector2.Left, length + 300f, r0, r1, 0f, Grow, Hold, Fade, 24, orb, false);
            Tween bt = gouge.CreateTween();
            bt.TweenProperty(gouge, "scale:x", length, Grow).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
            bt.TweenInterval(Hold);
            bt.SetParallel(true);
            bt.Chain().TweenProperty(gouge, "modulate:a", 0f, Fade + 0.5f);
            bt.Chain().TweenCallback(Callable.From(new Action(gouge.QueueFreeSafely)));

            for (int i = 0; i < 12; i++)
            {
                float frac = (i + 0.5f) / 12f;
                Dust(layer, new Vector2(hands.X - length * frac * 0.9f, ground), Grow * frac);
            }
            for (int i = 0; i < 44; i++)
            {
                float frac = (float)s_rng.NextDouble();
                float x = hands.X - length * frac * 0.92f + (float)(s_rng.NextDouble() * 40.0 - 20.0);
                Chunk(layer, new Vector2(x, ground), Grow * frac + (float)(s_rng.NextDouble() * Hold * 0.6));
            }
            foreach (Vector2 h in hits)
            {
                VegetaMod.VegetaCode.Presentation.VegetaKiCellFx.Embers(layer, 1f, h, Grow + Hold + Fade, VegetaMod.VegetaCode.Presentation.VegetaKiCellFx.Blue);
            }
            NGame game = NGame.Instance;
            if (game != null) { game.ScreenShake(ShakeStrength.Strong, ShakeDuration.Normal, 180f); }
        }

        // ------------------------------------------------------------ Perfect Cell's Kamehameha.
        public const float KameLead = 0.5f;
        public static float CellKamehameha(Creature boss, IEnumerable<Creature> targets)
        {
            float due = KameLead + 0.55f * 0.75f;
            try
            {
                NCombatRoom room = NCombatRoom.Instance;
                Node layer = room == null ? null : room.CombatVfxContainer;
                Sprite2D s = VegetaCellStage.ModelSprite(boss);
                NCreature node = room == null ? null : room.GetCreatureNode(boss);
                Texture2D charge = Slice("res://Vegeta/Images/Cell/cell_kame_charge.png"), fire = Slice("res://Vegeta/Images/Cell/cell_kame_fire.png");
                if (layer == null || s == null || node == null || charge == null || fire == null) { return 0.36f; }
                VegetaCellBeamEffects.Pose(s, charge, KameLead + 0.02f);
                VegetaCellBeamEffects.ChargeBall(layer, s, charge, 176f, 206f, KameLead * 0.9f, KameLead + 0.02f);
                List<Vector2> hits = new List<Vector2>();
                if (targets != null)
                {
                    foreach (Creature c in targets) { NCreature n = room.GetCreatureNode(c); if (n != null) { hits.Add(n.VfxSpawnPosition); } }
                }
                float ground = node.GlobalPosition.Y - 8f;
                SceneTree tree = s.GetTree();
                if (tree == null) { return 0.36f; }
                tree.CreateTimer(KameLead, false, false, false).Timeout += delegate
                {
                    try { BigBeam(layer, s, fire, null, ground, hits, 0.55f, 0.9f, 0.3f, 100f, 480f); }
                    catch (Exception ex) { GD.PrintErr("[Vegeta][Cell] Kamehameha beam failed: " + ex.Message); }
                };
            }
            catch (Exception ex)
            {
                GD.PrintErr("[Vegeta][Cell] Kamehameha fx failed: " + ex.Message);
            }
            return due;
        }

        private static Sprite2D GlowAt(Node layer, Vector2 at, Color col, float radius, int z)
        {
            Sprite2D g = new Sprite2D();
            g.Texture = VegetaFxKit.KiGlow();
            g.Centered = true;
            g.Material = VegetaFxKit.Additive();
            g.Modulate = new Color(col.R, col.G, col.B, 0f);
            float k = radius * 2f / Math.Max(1, g.Texture.GetWidth());
            g.Scale = new Vector2(k, k);
            g.ZIndex = z;
            layer.AddChildSafely(g);
            g.GlobalPosition = at;
            return g;
        }

        private static void Dust(Node layer, Vector2 at, float delay)
        {
            Sprite2D d = new Sprite2D();
            d.Texture = VegetaFxKit.KiGlow(); d.Centered = true; d.ZIndex = 19;
            d.Modulate = new Color(0.82f, 0.75f, 0.62f, 0f);
            float k = 80f / Math.Max(1, d.Texture.GetWidth());
            d.Scale = new Vector2(k, k);
            layer.AddChildSafely(d);
            d.GlobalPosition = at;
            Vector2 s0 = d.Scale;
            Tween t = d.CreateTween();
            t.TweenInterval(delay);
            t.SetParallel(true);
            t.Chain().TweenProperty(d, "modulate:a", 0.55f, 0.12);
            t.TweenProperty(d, "scale", new Vector2(s0.X * 3.2f, s0.Y * 2.2f), 1.3).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.Out);
            t.TweenProperty(d, "position:y", d.Position.Y - 40f, 1.3);
            t.Chain().TweenProperty(d, "modulate:a", 0f, 0.5);
            t.Chain().TweenCallback(Callable.From(new Action(d.QueueFreeSafely)));
        }

        private static void Chunk(Node layer, Vector2 at, float delay)
        {
            bool stone = s_rng.NextDouble() < 0.55;
            Color col = stone ? new Color(0.62f + (float)s_rng.NextDouble() * 0.15f, 0.64f + (float)s_rng.NextDouble() * 0.15f, 0.72f + (float)s_rng.NextDouble() * 0.15f)
                              : new Color(0.48f + (float)s_rng.NextDouble() * 0.15f, 0.36f + (float)s_rng.NextDouble() * 0.1f, 0.22f + (float)s_rng.NextDouble() * 0.08f);
            float size = 10f + (float)s_rng.NextDouble() * 22f;
            Polygon2D p = new Polygon2D();
            Vector2[] pts = new Vector2[5];
            for (int i = 0; i < 5; i++) { float r = size * (0.6f + 0.4f * (float)s_rng.NextDouble()); float a = i * 1.2566f + (float)s_rng.NextDouble() * 0.4f; pts[i] = new Vector2((float)Math.Cos(a) * r, (float)Math.Sin(a) * r); }
            p.Polygon = pts; p.Color = col; p.ZIndex = 28; p.Visible = false;
            layer.AddChildSafely(p);
            p.GlobalPosition = at;
            Vector2 start = p.Position;
            float vx = (float)(s_rng.NextDouble() * 360.0 - 240.0), vy = -(float)(700.0 + s_rng.NextDouble() * 900.0), spin = (float)(s_rng.NextDouble() * 16.0 - 8.0);
            float life = 1.1f, gravity = 2400f;
            Tween t = p.CreateTween();
            t.TweenInterval(delay);
            t.TweenCallback(Callable.From(new Action(delegate { if (GodotObject.IsInstanceValid(p)) { p.Visible = true; } })));
            t.TweenMethod(Callable.From<float>(delegate (float age)
            {
                if (!GodotObject.IsInstanceValid(p)) { return; }
                p.Position = start + new Vector2(vx * age, vy * age + 0.5f * gravity * age * age);
                p.Rotation = spin * age;
                p.Modulate = new Color(1f, 1f, 1f, Mathf.Clamp((life - age) / 0.35f, 0f, 1f));
            }), 0f, life, life);
            t.TweenCallback(Callable.From(new Action(p.QueueFreeSafely)));
        }
    }
}
