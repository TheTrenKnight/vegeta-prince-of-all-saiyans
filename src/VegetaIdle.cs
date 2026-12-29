using System;
using System.Collections.Generic;
using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;

namespace VegetaMod.VegetaCode.Characters
{
    public static class VegetaIdle
    {
        public sealed class Kind
        {
            public readonly float[] N, Blinks;                                      // the list in VegetaIdleData says which number is what
            public readonly string Lids, Lines;
            public Kind(float[] numbers, float[] blinks, string lids, string lines) { N = numbers; Blinks = blinks; Lids = lids; Lines = lines; }
        }

        // one sprite this looks after
        private sealed class Him
        {
            public Sprite2D Sprite;
            public ulong Id, Last;
            public Vector2 Rest, Size;
            public Texture2D Shown;
            public Kind Now;
            public ShaderMaterial Look;
            public float Clock, In, Ease;
            public bool Held, Foe;
            public VegetaIdleMoves.Part Part;
            public readonly VegetaIdleMoves.Pose Pose = new VegetaIdleMoves.Pose();
            public float Move = -1f, Pause;                                         // seconds into a move (below 0: none), seconds until the next one
            public Tween Old;                                                       // an enemy's old breathing; Vegeta's is in VegetaFxMotion.Idling
        }

        private const string Stem = "res://Vegeta/Images/";
        private static readonly Dictionary<ulong, Him> s_all = new Dictionary<ulong, Him>();
        private static readonly Dictionary<string, Texture2D> s_art = new Dictionary<string, Texture2D>(StringComparer.Ordinal);
        private static Shader s_shader;
        private static readonly Random s_chance = new Random();                     // only for how he looks, never for the game's own luck
        private const float Edge = 90f;                                             // how far a move may reach over the picture's edge

        // called with every start of Vegeta's breathing; keeps an eye on the sprite until it is gone
        internal static void Watch(Sprite2D s, Vector2 rest, Vector2 size) { Look(s, rest, size, false); }

        private static Him Look(Sprite2D s, Vector2 rest, Vector2 size, bool foe)
        {
            ulong id = s.GetInstanceId();
            Him h;
            if (s_all.TryGetValue(id, out h)) { h.Rest = rest; h.Size = size; h.Held = false; return h; }
            SceneTree tree = Engine.GetMainLoop() as SceneTree;
            if (tree == null) { return null; }
            h = new Him { Sprite = s, Id = id, Rest = rest, Size = size, Last = Time.GetTicksUsec(), Foe = foe };
            s_all[id] = h;
            Action each = null;
            each = delegate
            {
                bool there = false;
                try { there = Each(h); }
                catch (Exception ex) { VegetaLog.Caught(ex, "VegetaIdle"); }
                if (there) { return; }
                s_all.Remove(id);
                tree.ProcessFrame -= each;
            };
            tree.ProcessFrame += each;
            return h;
        }

        // an enemy of ours has come into the room; his picture may need a moment
        internal static void Enemy(Creature who)
        {
            SceneTree tree = Engine.GetMainLoop() as SceneTree;
            if (tree == null || who == null) { return; }
            ulong until = Time.GetTicksMsec() + 10000;
            Action wait = null;
            wait = delegate
            {
                bool done = true;
                try
                {
                    Sprite2D s = VegetaMod.VegetaCode.Monsters.Cell.VegetaCellStage.ModelSprite(who);
                    if (s != null && GodotObject.IsInstanceValid(s)) { if (!s_all.ContainsKey(s.GetInstanceId())) { Look(s, s.Position, s.Scale, true); } }
                    else { done = Time.GetTicksMsec() > until; }
                }
                catch (Exception ex) { VegetaLog.Caught(ex, "VegetaIdle"); }
                if (done) { tree.ProcessFrame -= wait; }
            };
            tree.ProcessFrame += wait;
        }

        // an enemy's old breathing (VegetaCellStage.Breathe): it goes on in his moves and waits while the picture breathes by itself
        internal static void OldBreath(Sprite2D s, Tween old, Vector2 rest, Vector2 size)
        {
            Him h = Look(s, rest, size, true);
            if (h != null) { h.Old = old; }
        }

        // the picture that breathes by itself, else null
        public static Kind KindOf(Texture2D picture)
        {
            string path = picture == null ? null : picture.ResourcePath;
            if (string.IsNullOrEmpty(path) || !path.StartsWith(Stem, StringComparison.Ordinal) || !path.EndsWith(".png", StringComparison.Ordinal)) { return null; }
            Kind kind;
            return VegetaIdleData.Kinds.TryGetValue(path.Substring(Stem.Length, path.Length - Stem.Length - 4), out kind) ? kind : null;
        }

        private static VegetaIdleMoves.Part PartOf(Texture2D picture)
        {
            string path = picture.ResourcePath;
            VegetaIdleMoves.Part part;
            return VegetaIdleMovesData.Parts.TryGetValue(path.Substring(Stem.Length, path.Length - Stem.Length - 4), out part) ? part : null;
        }

        private static float Between(float a, float b) { return a + (b - a) * (float)s_chance.NextDouble(); }

        // the move he is in, or the pause until the next one
        private static void Moves(Him h, float dt)
        {
            VegetaIdleMoves.Part p = h.Part;
            if (p == null) { return; }
            if (h.Move >= 0f)
            {
                h.Move += dt;
                if (h.Move >= p.Length) { h.Move = -1f; h.Pause = Between(p.Least, p.Most); }
            }
            else
            {
                h.Pause -= dt;
                if (h.Pause <= 0f) { h.Move = 0f; }
            }
            VegetaIdleMoves.Pose o = h.Pose;
            VegetaIdleMoves.At(p, h.Move, o);
            ShaderMaterial m = h.Look;
            m.SetShaderParameter("turn", o.Turn);
            m.SetShaderParameter("shift", o.Shift);
            if (p.Face.Length > 0) { m.SetShaderParameter("face", new Vector2(o.Face, o.Mouth)); }
            if (p.Kind == 4) { m.SetShaderParameter("surge", o.Surge); }
            if (p.Kind == 8) { m.SetShaderParameter("skull", o.Skull); m.SetShaderParameter("jaw", o.Jaw * h.In); }
            if (p.Kind == 9) { m.SetShaderParameter("whip", o.TailMoves); if (o.TailMoves) { m.SetShaderParameter("tail_now", o.Tail); } }
            if (p.Kind == 12) { m.SetShaderParameter("hop", o.Hop); }
            if (p.Kind == 13) { m.SetShaderParameter("laugh", o.Laugh); }
            if (p.Flow.Length > 0) { m.SetShaderParameter("wind", new Vector2(Mathf.Tau * h.Clock / 9f, h.In)); }
        }

        private static bool Each(Him h)
        {
            Sprite2D s = h.Sprite;
            if (!GodotObject.IsInstanceValid(s) || s.IsQueuedForDeletion()) { return false; }
            ulong now = Time.GetTicksUsec();
            float dt = Mathf.Clamp((now - h.Last) / 1000000f, 0f, 0.1f);
            h.Last = now;
            Texture2D picture = s.Texture;
            if (!ReferenceEquals(picture, h.Shown))
            {
                h.Shown = picture;
                Kind kind = KindOf(picture);
                if (kind != h.Now) { Change(h, kind); }
            }
            if (h.Now == null)
            {
                if (h.Look != null && ReferenceEquals(s.Material, h.Look)) { s.Material = null; }     // an effect put it back on a picture it is not for
                return true;
            }
            if (!s.IsVisibleInTree()) { return true; }
            if (s.Material == null) { s.Material = h.Look; }                                          // another effect's look stays until that effect is done with it
            float[] n = h.Now.N;
            h.Clock = (h.Clock + dt) % n[3];
            h.In = Mathf.Min(1f, h.In + dt / 0.5f);
            Quiet(h, dt);
            float t = h.Clock, w = Mathf.Tau / n[5] * t, third = n[4] / 3f;
            Vector4 b = n[0] == 2f ? new Vector4(Deep(t, n[4]), Deep(t - 0.12f, n[4]), Deep(t - 0.22f, n[4]), Deep(t - 0.30f, n[4]))
                : new Vector4(Breath(t, n[4]), Breath(t - 0.13f * third, n[4]), Breath(t - 0.26f * third, n[4]), Breath(t - 0.10f * third, n[4]));
            h.Look.SetShaderParameter("breath", b * h.In);
            h.Look.SetShaderParameter("sway", new Vector2(w, h.In));
            Moves(h, dt);
            float lid = h.Part == null ? -1f : h.Pose.Lid;
            h.Look.SetShaderParameter("shut", lid < 0f ? Lid(t, h.Now.Blinks) : lid);
            h.Look.SetShaderParameter("turned", new Vector2(s.FlipH ? -1f : 1f, s.FlipV ? -1f : 1f));
            return true;
        }

        private static void Change(Him h, Kind kind)
        {
            Sprite2D s = h.Sprite;
            bool mine = h.Look != null && ReferenceEquals(s.Material, h.Look);
            h.Now = kind;
            if (kind == null) { if (mine) { s.Material = null; } Resume(h); return; }
            h.Clock = 0f;
            h.In = 0f;
            if (h.Look == null)
            {
                if (s_shader == null) { s_shader = new Shader(); s_shader.Code = Code; }
                h.Look = new ShaderMaterial();
                h.Look.Shader = s_shader;
            }
            ShaderMaterial m = h.Look;
            float[] n = kind.N;
            m.SetShaderParameter("who", (int)n[0]);
            m.SetShaderParameter("size", new Vector2(n[1], n[2]));
            m.SetShaderParameter("body", new Vector3(n[6], n[7], n[8]));
            m.SetShaderParameter("side", new Vector2(n[9], n[10]));
            m.SetShaderParameter("legs", new Vector2(n[11], n[12]));
            m.SetShaderParameter("upper", new Vector2(n[13], n[14]));
            m.SetShaderParameter("head", new Vector2(n[15], n[16]));
            m.SetShaderParameter("hair", new Vector4(n[17], n[18], n[19], n[20]));
            m.SetShaderParameter("hair2", new Vector4(n[21], n[22], n[23], n[24]));
            m.SetShaderParameter("eyes", new Vector4(n[25], n[26], n[27] - n[25], n[28] - n[26]));
            m.SetShaderParameter("lids", Art(kind.Lids));
            m.SetShaderParameter("swing", new Vector2(kind.Lines.Length == 0 ? 0f : n[29], n[30]));
            if (kind.Lines.Length > 0) { m.SetShaderParameter("lines", Art(kind.Lines)); }
            m.SetShaderParameter("breath", Vector4.Zero);
            m.SetShaderParameter("sway", Vector2.Zero);
            m.SetShaderParameter("shut", 0f);
            Own(h, m);
            if (s.Material == null) { s.Material = m; }
        }

        // what this picture needs for its own move
        private static void Own(Him h, ShaderMaterial m)
        {
            VegetaIdleMoves.Part p = PartOf(h.Shown);
            h.Part = p;
            h.Move = -1f;
            int kind = p == null ? 0 : p.Kind;
            m.SetShaderParameter("kind", kind);
            m.SetShaderParameter("edge", p == null ? 0f : Edge);
            m.SetShaderParameter("drawn", h.Shown.GetSize());
            m.SetShaderParameter("face", Vector2.Zero);
            m.SetShaderParameter("surge", Vector4.Zero);
            m.SetShaderParameter("skull", Vector4.Zero);
            m.SetShaderParameter("jaw", Vector2.Zero);
            m.SetShaderParameter("hop", Vector3.Zero);
            m.SetShaderParameter("laugh", 0f);
            m.SetShaderParameter("whip", false);
            m.SetShaderParameter("wind", Vector2.Zero);
            m.SetShaderParameter("flows", p != null && p.Flow.Length > 0);
            if (p == null) { return; }
            h.Pause = Between(4f, 9f);
            m.SetShaderParameter("limbs", Art(p.Limbs));
            if (p.Face.Length > 0) { m.SetShaderParameter("faces", Art(p.Face)); m.SetShaderParameter("spot", new Vector4(p.Spot[0], p.Spot[1], p.Spot[2], p.Spot[3])); }
            if (p.Flow.Length > 0)
            {
                m.SetShaderParameter("flow", Art(p.Flow));
                float[] f = p.Flown;
                m.SetShaderParameter("flown", new Vector4[] { new Vector4(f[0], f[1], f[2], f[3]), new Vector4(f[4], f[5], f[6], f[7]) });
            }
            if (p.Cut.Length > 0) { m.SetShaderParameter("cut", Art(p.Cut)); m.SetShaderParameter("cut_box", new Vector4(p.CutBox[0], p.CutBox[1], p.CutBox[2], p.CutBox[3])); }
            if (p.Jaw.Length > 0) { m.SetShaderParameter("jaws", Art(p.Jaw)); m.SetShaderParameter("jaw_box", new Vector4(p.JawBox[0], p.JawBox[1], p.JawBox[2], p.JawBox[3])); }
            if (kind == 9) { Vector4[] line = VegetaIdleMoves.Line(p); m.SetShaderParameter("tail", line); m.SetShaderParameter("tail_now", line); }
        }

        // the old breathing waits while the picture breathes by itself
        private static void Quiet(Him h, float dt)
        {
            Tween old = h.Old;
            if (h.Foe ? old == null : !VegetaFxMotion.Idling.TryGetValue(h.Id, out old)) { h.Held = false; return; }
            if (!GodotObject.IsInstanceValid(old) || !old.IsValid()) { h.Held = false; return; }
            if (!h.Held) { old.Pause(); h.Held = true; h.Ease = 0.6f; }
            if (h.Foe) { if (h.Ease <= 0f) { return; } h.Ease -= dt; }                                // his moves shake and push him: only the first moment is ours
            float k = 1f - Mathf.Exp(-9f * dt);
            h.Sprite.Position = h.Sprite.Position.Lerp(h.Rest, k);
            h.Sprite.Scale = h.Sprite.Scale.Lerp(h.Size, k);
        }

        private static void Resume(Him h)
        {
            Tween old = h.Old;
            if (h.Held && (h.Foe || VegetaFxMotion.Idling.TryGetValue(h.Id, out old)) && old != null && GodotObject.IsInstanceValid(old) && old.IsValid()) { old.Play(); }
            h.Held = false;
        }

        private static float Soft(float a, float b, float x) { float t = Mathf.Clamp((x - a) / (b - a), 0f, 1f); return t * t * (3f - 2f * t); }

        // in, a short hold, out, a short rest
        private static float Breath(float t, float length)
        {
            float p = Mathf.PosMod(t, length) / length;
            return Soft(0f, 0.40f, p) - Soft(0.47f, 0.95f, p);
        }

        // Dodoria's
        private static float Deep(float t, float length)
        {
            float p = Mathf.PosMod(t, length) / length;
            return Soft(0f, 0.42f, p) - Soft(0.50f, 0.96f, p);
        }

        // 0 open, 1 half shut, 2 shut
        private static float Lid(float t, float[] blinks)
        {
            foreach (float at in blinks)
            {
                float u = t - at;
                if (u >= 0f && u < 0.19f) { return u >= 0.05f && u < 0.13f ? 2f : 1f; }
            }
            return 0f;
        }

        private static Texture2D Art(string png)
        {
            Texture2D art;
            if (s_art.TryGetValue(png, out art)) { return art; }
            Image picture = new Image();
            if (picture.LoadPngFromBuffer(Convert.FromBase64String(png)) == Error.Ok) { art = ImageTexture.CreateFromImage(picture); }
            else { GD.PrintErr("[Vegeta][Vfx] a picture of the idles could not be read"); }
            s_art[png] = art;
            return art;
        }

        private const string Code = @"shader_type canvas_item;
uniform int who;
uniform vec2 size = vec2(1024.0);
uniform vec3 body;
uniform vec2 side = vec2(0.0, 1.0);
uniform vec2 legs = vec2(0.0, 1.0);
uniform vec2 upper = vec2(0.0, 1.0);
uniform vec2 head = vec2(0.0, 1.0);
uniform vec4 hair = vec4(0.0, 0.0, 0.0, 1.0);
uniform vec4 hair2 = vec4(0.0, 1.0, 0.0, 0.0);
uniform vec4 eyes = vec4(0.0, 0.0, 1.0, 1.0);
uniform vec4 breath;
uniform vec2 sway;
uniform vec2 swing;
uniform float shut;
uniform sampler2D lids : source_color, filter_linear, repeat_disable;
uniform sampler2D lines : filter_linear, repeat_disable;
uniform int kind;                                       // VegetaIdleMoves.Part.Kind
uniform float edge;
uniform vec2 drawn = vec2(1024.0);
uniform vec2 turned = vec2(1.0);
uniform vec4 turn[4];
uniform vec2 shift[4];
uniform vec2 face;
uniform vec4 spot = vec4(0.0, 0.0, 1.0, 1.0);
uniform vec4 surge;
uniform vec4 skull;
uniform vec2 jaw;
uniform vec4 jaw_box = vec4(0.0, 0.0, 1.0, 1.0);
uniform vec3 hop;
uniform float laugh;
uniform bool whip;
uniform vec4 tail[48];
uniform vec4 tail_now[48];
uniform bool flows;
uniform vec2 wind;
uniform vec4 flown[2];
uniform vec4 cut_box = vec4(0.0, 0.0, 1.0, 1.0);
uniform sampler2D limbs : filter_linear, repeat_disable;
uniform sampler2D faces : source_color, filter_linear, repeat_disable;
uniform sampler2D flow : filter_linear, repeat_disable;
uniform sampler2D cut : source_color, filter_linear, repeat_disable;
uniform sampler2D jaws : filter_linear, repeat_disable;
varying vec4 tint;
void vertex() {
    tint = COLOR;
    vec2 out_by = (UV * 2.0 - 1.0) * edge / size;        // room around the picture, so that a wing or a hop is not cut off at its edge
    VERTEX += out_by * drawn * turned;
    UV += out_by;
}
vec2 bend(vec2 p) {
    vec2 d = vec2(0.0);
    float u = p.x - body.z, a = abs(u);
    if (who == 2) {
        float low = 1.0 - smoothstep(500.0, 700.0, p.y), ch = 1.0 - smoothstep(270.0, 450.0, p.y);
        float hd = (1.0 - smoothstep(205.0, 275.0, p.y)) * (1.0 - smoothstep(115.0, 175.0, a));
        float arm = smoothstep(185.0, 250.0, a) * smoothstep(250.0, 300.0, p.y) * (1.0 - smoothstep(500.0, 560.0, p.y));
        float pad = pow(clamp((a - 110.0) / 170.0, 0.0, 1.0), 1.3) * (1.0 - smoothstep(255.0, 330.0, p.y));
        float b1 = (p.y - 455.0) / 95.0, b2 = (p.y - 310.0) / 80.0;
        d.y = -(2.4 * low * breath.x + 5.0 * ch * mix(breath.y, breath.z, hd) + 3.6 * pad * breath.y + 3.0 * arm * breath.w);
        d.x = sign(u) * min(a / 150.0, 1.0) * (6.5 * breath.x * exp(-b1 * b1) + 2.6 * breath.y * exp(-b2 * b2)) * (1.0 - hd);
        if (laugh > 0.0) {
            float b3 = (p.y - 450.0) / 95.0;
            d.y -= laugh * (6.0 * (1.0 - smoothstep(520.0, 720.0, p.y)) + 3.0 * clamp((a - 110.0) / 170.0, 0.0, 1.0) * (1.0 - smoothstep(255.0, 330.0, p.y)) - 1.5 * hd);
            d.x += laugh * sign(u) * min(a / 150.0, 1.0) * 6.0 * exp(-b3 * b3);
        }
        return d;
    }
    float hd = 1.0 - smoothstep(head.x, head.y, p.y);
    d.y = -body.x * (2.6 * (1.0 - smoothstep(legs.x, legs.y, p.y)) * breath.x + 4.6 * (1.0 - smoothstep(upper.x, upper.y, p.y)) * mix(breath.x, breath.y, hd));
    float c = (p.y - side.x) / side.y;
    d.x = sign(u) * min(a / 120.0, 1.0) * 3.4 * body.x * body.y * breath.x * exp(-c * c);
    if (who == 1) {
        float k = (p.y - 290.0) / 62.0;
        d.y -= 3.2 * exp(-k * k) * pow(clamp((a - 95.0) / 175.0, 0.0, 1.0), 1.4) * smoothstep(238.0, 262.0, p.y) * breath.w;
    }
    vec2 q = p - hair.xy;
    float h = pow(clamp((length(q) - hair.z) / hair.w, 0.0, 1.0), 1.3) * (1.0 - smoothstep(hair2.x, hair2.y, p.y));
    float calm = 1.0 - hair2.w * 0.75 * (1.0 - smoothstep(28.0, 56.0, p.y));
    d.x += sway.y * h * hair2.z * calm * (5.2 * sin(sway.x - 0.9 * h - q.x * 0.006) + 1.6 * sin(2.0 * sway.x + 1.1 - q.x * 0.013));
    d.y += 6.6 * h * hair2.z * (breath.y - breath.z);
    if (swing.x > 0.0) {
        vec4 l = (textureLod(lines, (p + 0.5) / size, 0.0) * 255.0 - 128.0) / 127.0 * swing.x * sway.y;
        float w = swing.y < 0.0 ? (p.x > -swing.y ? sway.x * 2.0 : sway.x) : p.y < swing.y ? sway.x * 1.5 : sway.x;   // below 0: the Great Ape's tail, right of there, swings twice as fast
        d += l.xy * sin(w) + l.zw * cos(w);
    }
    return d;
}
// a sash or a coat's end in the wind: a wave runs along it
vec2 blown(vec2 p) {
    vec2 d = vec2(0.0);
    for (int i = 0; i < 2; i++) {
        vec4 f = textureLod(flow, vec2((p.x + 0.5) / size.x, (clamp((p.y + 0.5) / size.y, 0.003, 0.997) + float(i)) * 0.5), 0.0);
        vec2 n = (f.rg * 255.0 - 127.0) / 127.0;
        vec4 k = flown[i];
        float a = k.z * wind.x - TAU * k.y * f.b + 1.7 * float(i), g = 1.0 + 0.28 * sin(wind.x - 0.6) + 0.12 * sin(2.0 * wind.x + 1.0);
        d += n * (k.x * g * (0.78 * sin(a) + 0.30 * sin(2.0 * a + 0.8 - 1.5 * f.b)) - k.w * g);
    }
    return d * wind.y;
}
// Semi-Perfect Cell's tail: the nearest spot of the bent line, then the same spot beside the straight one
vec2 lashed(vec2 at) {
    float best = 1e9, where = 0.0;
    for (int i = 0; i < 47; i++) {
        vec2 a = tail_now[i].xy, b = tail_now[i + 1].xy - a;
        float s = clamp(dot(at - a, b) / dot(b, b), 0.0, 1.0);
        vec2 q = at - a - b * s;
        float d = dot(q, q);
        if (d < best) { best = d; where = float(i) + s; }
    }
    int i = min(int(where), 46);
    float s = where - float(i);
    vec4 a = mix(tail_now[i], tail_now[i + 1], s), b = mix(tail[i], tail[i + 1], s);
    vec2 ta = normalize(a.zw), tb = normalize(b.zw), v = at - a.xy;
    return b.xy + tb * dot(v, ta) + vec2(-tb.y, tb.x) * (v.y * ta.x - v.x * ta.y);
}
// where the spot shown at p comes from; first = the turns before it are left out (what lies in front holds still)
vec2 source(vec2 p, int first, bool lash) {
    vec2 at = p - bend(p);
    vec4 w = textureLod(limbs, (p + 0.5) / size, 0.0);
    if (kind == 12) { at.y += hop.x; at.y = hop.y - (hop.y - at.y) * (1.0 + hop.z); }
    if (lash && at.x > 560.0 && at.y > 200.0 && at.y < 1230.0) { at = lashed(at); }
    if (kind == 4) {
        vec2 q = p - surge.xy;
        float far = length(q) + 1.0, v = w.g * surge.z * sin(surge.w - far / 75.0);
        at += vec2(q.y, -q.x) / far * v;
    }
    if (flows) { at -= blown(p); }
    for (int i = first; i < 4; i++) {
        float k = w[i], a = turn[i].z * k, c = cos(a), s = sin(a);
        vec2 d = at - turn[i].xy;
        at = turn[i].xy + vec2(d.x * c + d.y * s, d.y * c - d.x * s) - d * turn[i].w * k + shift[i] * k;
    }
    return at;
}
// his picture there, with lids, smirk or open mouth
vec4 him_at(vec2 at, vec4 him) {
    vec2 q = at + 0.5;
    if (q.x < 0.0 || q.y < 0.0 || q.x > size.x || q.y > size.y) { return vec4(0.0); }
    if (face.x > 0.5) {
        vec2 f = (q - spot.xy) / spot.zw;
        if (f.x > 0.0 && f.x < 1.0 && f.y > 0.0 && f.y < 1.0) {
            vec4 one = textureLod(faces, vec2(f.x, (clamp(f.y, 0.02, 0.98) + floor(face.x + 0.5) - 1.0) * 0.25), 0.0);
            him.rgb = mix(him.rgb, one.rgb, one.a);
        }
    }
    if (face.y > 0.0) {
        vec2 f = (q - spot.xy) / spot.zw;
        if (f.x > 0.0 && f.x < 1.0 && f.y > 0.0 && f.y < 1.0) {
            vec2 dir = vec2(-0.2, 0.98), o = at - vec2(543.0, 336.6);
            float far = dot(o, dir), u = 10.5 * (1.0 - face.y);
            float from = far < 6.0 ? far : far < 19.0 - u ? 6.0 + (far - 6.0) * 13.0 / (13.0 - u) : far < 33.0 - u ? far + u : far + u * (1.0 - smoothstep(33.0 - u, 48.0, far));
            vec2 g = (q + dir * (from - far) * (1.0 - smoothstep(18.0, 34.0, abs(o.x * dir.y - o.y * dir.x))) - spot.xy) / spot.zw;
            him.rgb = mix(him.rgb, textureLod(faces, clamp(g, 0.01, 0.99), 0.0).rgb, textureLod(faces, f, 0.0).a);
        }
    }
    if (shut > 0.5) {
        vec2 e = (q - eyes.xy) / eyes.zw;
        if (e.x > 0.0 && e.x < 1.0 && e.y > 0.0 && e.y < 1.0) {
            vec4 lid = textureLod(lids, vec2(e.x, (clamp(e.y, 0.01, 0.99) + (shut > 1.5 ? 1.0 : 0.0)) * 0.5), 0.0);
            him.rgb = mix(him.rgb, lid.rgb, lid.a);
        }
    }
    return him;
}
// what lies behind (under) and how much of the spot belongs to the front (masks: red front, green hole behind)
void parts_at(vec2 at, out vec4 under, out vec4 masks) {
    vec2 c = (at + 0.5 - cut_box.xy) / cut_box.zw;
    under = vec4(0.0);
    masks = vec4(0.0);
    if (c.x <= 0.0 || c.x >= 1.0 || c.y <= 0.0 || c.y >= 1.0) { return; }
    if (kind == 9) { masks = textureLod(cut, c, 0.0); return; }
    float y = clamp(c.y, 0.002, 0.998) * 0.5;
    under = textureLod(cut, vec2(c.x, y), 0.0);
    masks = textureLod(cut, vec2(c.x, y + 0.5), 0.0);
}
void fragment() {
    vec2 p = UV * size - 0.5, at = source(p, 0, kind == 9 && whip);
    vec4 him = him_at(at, texture(TEXTURE, (at + 0.5) / size));
    if (kind >= 8 && kind <= 11) {
        vec4 under, masks;
        parts_at(at, under, masks);
        him = mix(vec4(him.rgb * him.a, him.a), vec4(under.rgb * under.a, under.a), masks.g);
        vec2 top = at;
        if (kind == 8) {
            float c = cos(skull.z), s = sin(skull.z);
            vec2 d = at - skull.xy;
            top = skull.xy + vec2(d.x * c + d.y * s, d.y * c - d.x * s);
            vec2 j = (top - jaw_box.xy) / jaw_box.zw;
            if (j.x > 0.0 && j.x < 1.0 && j.y > 0.0 && j.y < 1.0) {
                vec4 pull = (textureLod(jaws, j, 0.0) * 255.0 - 128.0) / 127.0;
                top += pull.xy * jaw.x + pull.zw * jaw.y;
            }
        }
        else { top = source(p, kind == 9 ? 0 : 2, false); }
        parts_at(top, under, masks);
        vec4 front = him_at(top, texture(TEXTURE, (top + 0.5) / size));
        front.a *= masks.r;
        him = him * (1.0 - front.a) + vec4(front.rgb * front.a, front.a);
        him.rgb /= max(him.a, 0.001);
    }
    COLOR = him * tint;
}";
    }
}
