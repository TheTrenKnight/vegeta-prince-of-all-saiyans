using System;
using System.Collections.Generic;
using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;

namespace VegetaMod.VegetaCode.Presentation
{
    internal sealed class VegetaScouterScan
    {
        internal const float Crack = 1.0f;                 // ITS OVER 9000!: when the lens goes, on the readout's clock
        private const float From = 0.12f, Settled = 0.50f, Over = 0.60f;
        private const float PerK = 1.4362f;

        internal const string Code = "shader_type canvas_item; render_mode unshaded, blend_add;\n"
            + "uniform sampler2D screen : hint_screen_texture, repeat_disable, filter_linear;\n"
            + "uniform vec2 size; uniform float dir; uniform float org; uniform float tx; uniform float hw; uniform float top; uniform float flr;\n"
            + "uniform float t; uniform float ly; uniform float red; uniform float body; uniform float fan; uniform float bar; uniform float sheet; uniform float beat; uniform float amber = 0.0;\n"
            + "float bell(float x) { return exp(-x * x); }\n"
            + "float luma(vec2 at) { return dot(textureLod(screen, at, 0.0).rgb, vec3(0.3, 0.59, 0.11)); }\n"
            + "void fragment() {\n"
            + " float x = mix(1.0 - UV.x, UV.x, step(0.0, dir)) * size.x; float y = UV.y * size.y + org;\n"
            + " float dy = abs(y - ly); float done = step(ly, y); float side = hw - abs(x - tx);\n"
            + " float box = clamp(side / 16.0, 0.0, 1.0) * clamp((flr + 12.0 - y) / 10.0, 0.0, 1.0) * done * body;\n"
            + " vec2 e = vec2(SCREEN_PIXEL_SIZE.x / SCREEN_PIXEL_SIZE.y, 1.0) * 0.001335; float a = 1.27; float b = 0.65;\n"
            + " float gx = luma(SCREEN_UV + e * vec2(a, b)) + luma(SCREEN_UV + e * vec2(a, -b)) - luma(SCREEN_UV + e * vec2(-a, b)) - luma(SCREEN_UV + e * vec2(-a, -b));\n"
            + " float gy = luma(SCREEN_UV + e * vec2(b, a)) + luma(SCREEN_UV + e * vec2(-b, a)) - luma(SCREEN_UV + e * vec2(b, -a)) - luma(SCREEN_UV + e * vec2(-b, -a));\n"
            + " float edge = clamp((length(vec2(gx, gy)) * 0.197 - 0.022) * 11.0, 0.0, 1.0);\n"
            + " float lit = clamp(0.95 * edge * box * clamp((y - top + 22.0) / 30.0, 0.0, 1.0) * (1.0 + beat * sin(t * 80.0)) * (0.6 + 0.4 * exp(-dy / 40.0) + 0.2 * red), 0.0, 1.0);\n"
            + " float lines = (0.20 * exp(-dy / 60.0) + red * 0.20 * exp(-dy / 260.0)) * box * sheet * (0.62 + 0.38 * step(0.0, sin(y * 1.1424)));\n"
            + " float xa = max(tx - hw, 12.0) - 6.0; float xb = tx + hw - 6.0; float xf = x - 6.0;\n"
            + " float ya = ly * clamp(xf / xa, 0.0, 1.0); float yb = ly * clamp(xf / xb, 0.0, 1.0); float inx = step(0.0, xf) * step(xf, xb);\n"
            + " float within = clamp(y - min(ya, yb) + 0.5, 0.0, 1.0) * clamp(max(ya, yb) - y + 0.5, 0.0, 1.0);\n"
            + " float da = abs(y - ya) / sqrt(1.0 + ly * ly / (xa * xa)); float db = abs(y - yb) / sqrt(1.0 + ly * ly / (xb * xb));\n"
            + " float rays = max(clamp(1.25 - da, 0.0, 1.0) * step(xf, xa), clamp(1.25 - db, 0.0, 1.0));\n"
            + " float cone = max(0.18 * within, 0.47 * rays) * inx * (clamp(x / (xa + 6.0), 0.0, 1.0) * 0.7 + 0.3) * fan;\n"
            + " float ends = clamp(side / 30.0, 0.0, 1.0) * bar; float halo = (0.55 + 0.3 * red) * bell(dy / (7.0 + 5.0 * red)) * ends; float line = bell(dy / (1.8 + red)) * ends;\n"
            + " vec3 tint = mix(vec3(0.35, 1.0, 0.45), vec3(1.0, 0.30, 0.25), red); tint = mix(tint, vec3(1.0, 0.86, 0.34), amber); vec3 pale = mix(vec3(0.86, 1.0, 0.88), vec3(1.0, 0.90, 0.84), red);\n"
            + " vec3 keep = (1.0 - tint * lit) * (1.0 - tint * lines) * (1.0 - tint * cone) * (1.0 - tint * halo) * (1.0 - pale * line);\n"
            + " vec3 under = clamp(textureLod(screen, SCREEN_UV, 0.0).rgb, 0.0, 1.0);\n"
            + " COLOR = vec4((1.0 - under) * (1.0 - keep), 1.0);\n"
            + "}\n";

        private sealed class Target
        {
            internal ColorRect Rect;
            internal ShaderMaterial Mat;
            internal float Head, Floor, Sky;               // its head line, its floor, the top of the screen
            internal Creature Who;
            internal bool Over;
            internal float RedAt = 99f;                    // the scan after the fly-in: when its number passes 9,000
        }

        private static Shader s_shader;
        private readonly BackBufferCopy _copy = new BackBufferCopy();
        private readonly List<Target> _targets = new List<Target>();
        private readonly bool _over;
        internal bool Hunt;
        internal static bool Aside;                        // set while VegetaRescan makes its scan: the scouter can hang over an enemy
        internal const float HuntEnd = 0.95f;              // when his scouter goes, on the same clock

        // <lens> in <root>'s space; <skyY>: the top of the screen there; <k>: the readout's scale; <over>: ITS OVER 9000!
        internal VegetaScouterScan(Node2D root, Vector2 lens, float skyY, float k, bool over, IEnumerable<Creature> enemies)
        {
            _over = over;
            _copy.CopyMode = BackBufferCopy.CopyModeEnum.Viewport; _copy.Visible = false; root.AddChild(_copy);
            if (enemies == null) { return; }
            foreach (Creature foe in enemies)
            {
                Rect2 box;
                if (foe == null || !foe.IsAlive || !BoxOf(foe, out box)) { continue; }
                Add(root, lens, skyY, k / PerK, root.ToLocal(box.Position), root.ToLocal(box.End), foe);
            }
        }

        // an enemy's place on the screen: its hitbox, else its picture
        internal static bool BoxOf(Creature foe, out Rect2 box)
        {
            box = new Rect2();
            NCreature node = NCombatRoom.Instance == null ? null : NCombatRoom.Instance.GetCreatureNode(foe);
            if (node == null || !GodotObject.IsInstanceValid(node)) { return false; }
            if (node.Hitbox != null && node.Hitbox.Size.X > 4f && node.Hitbox.Size.Y > 4f) { box = node.Hitbox.GetGlobalRect(); return true; }
            Sprite2D m = node.Visuals == null ? null : node.Visuals.GetNodeOrNull<Sprite2D>(new NodePath("StaticModel"));
            if (m == null || m.Texture == null) { return false; }
            Rect2 r = m.GetRect();
            Vector2 a = m.ToGlobal(r.Position), b = m.ToGlobal(r.End);
            box = new Rect2(new Vector2(Math.Min(a.X, b.X), Math.Min(a.Y, b.Y)), new Vector2(Math.Abs(b.X - a.X), Math.Abs(b.Y - a.Y)));
            return true;
        }

        private void Add(Node2D root, Vector2 lens, float skyY, float unit, Vector2 p0, Vector2 p1, Creature foe)
        {
            if (s_shader == null || !GodotObject.IsInstanceValid(s_shader)) { s_shader = new Shader(); s_shader.Code = Code; }
            float mid = (p0.X + p1.X) * 0.5f, dir = mid < lens.X ? -1f : 1f, apart = Math.Abs(p1.X - p0.X) * 0.5f + 26f * unit;
            Target g = new Target { Who = foe, Over = Aside && Math.Abs(mid - lens.X) < apart };
            if (g.Over) { lens.X = mid - dir * apart; }
            g.Head = (Math.Min(p0.Y, p1.Y) - lens.Y) / unit - 8f; g.Floor = (Math.Max(p0.Y, p1.Y) - lens.Y) / unit; g.Sky = Math.Min((skyY - lens.Y) / unit, g.Head - 40f);
            float tx = Math.Abs(mid - lens.X) / unit, hw = Math.Abs(p1.X - p0.X) * 0.5f / unit + 14f;
            Vector2 size = new Vector2(tx + hw + 4f, g.Floor + 14f - g.Sky);
            ShaderMaterial m = new ShaderMaterial(); m.Shader = s_shader; g.Mat = m;
            m.SetShaderParameter("size", size); m.SetShaderParameter("dir", dir); m.SetShaderParameter("org", g.Sky); m.SetShaderParameter("tx", tx); m.SetShaderParameter("hw", hw);
            m.SetShaderParameter("top", g.Head); m.SetShaderParameter("flr", g.Floor);
            ColorRect r = new ColorRect(); g.Rect = r; r.Material = m; r.MouseFilter = Control.MouseFilterEnum.Ignore; r.Visible = false;
            r.Size = size * unit; r.Position = lens + new Vector2(dir > 0f ? 0f : -size.X, g.Sky) * unit;
            root.AddChild(r);
            _targets.Add(g);
        }

        internal static float Win(float x, float a, float b) { return Mathf.Clamp((x - a) / (b - a), 0f, 1f); }

        private void ShowHunt(float t)
        {
            bool on = t >= From && t < HuntEnd + 0.30f;
            if (GodotObject.IsInstanceValid(_copy)) { _copy.Visible = on; }
            float u = Math.Max(t - Settled, 0f), fast = Math.Max(u - 0.10f, 0f), body = 1f - Win(t, HuntEnd, HuntEnd + 0.28f), fan = 1f - Win(t, HuntEnd - 0.08f, HuntEnd);
            foreach (Target g in _targets)
            {
                if (!GodotObject.IsInstanceValid(g.Rect)) { continue; }
                g.Rect.Visible = on;
                if (!on) { continue; }
                float p = Win(t, From, Settled), y = g.Floor + 2f + (g.Head + 16f - g.Floor - 2f) * p * (0.35f + 0.65f * p) - 86.5f * u - 3748f * fast * fast;
                ShaderMaterial m = g.Mat;
                m.SetShaderParameter("t", t); m.SetShaderParameter("ly", y); m.SetShaderParameter("red", 1f); m.SetShaderParameter("body", body);
                m.SetShaderParameter("fan", fan); m.SetShaderParameter("bar", fan); m.SetShaderParameter("sheet", 1f); m.SetShaderParameter("beat", u > 0f ? 0.3f : 0f);
            }
        }

        internal void TurnsRed(Creature foe, float at) { foreach (Target g in _targets) { if (g.Who == foe) { g.RedAt = at; } } }

        internal void ShowLanding(float t, bool lead, float mine)
        {
            const float up = VegetaLandingScan.Up;
            bool on = t >= From && t < up + 0.62f && (lead || mine > 0f);
            if (GodotObject.IsInstanceValid(_copy)) { _copy.Visible = on; }
            float p = Win(t, From, up), body = lead ? 1f - Win(t, up + 0.38f, up + 0.60f) : 0f, bar = 1f - Win(t, up + 0.02f, up + 0.18f), fan = bar * mine;
            foreach (Target g in _targets)
            {
                if (!GodotObject.IsInstanceValid(g.Rect)) { continue; }
                g.Rect.Visible = on && VegetaRescan.Here(g.Who);
                if (!g.Rect.Visible) { continue; }
                ShaderMaterial m = g.Mat;
                float red = VegetaLandingScan.Heat(t, g.RedAt), y = g.Floor + 2f + (g.Head + 16f - g.Floor - 2f) * p * (0.6f + 0.4f * p) - 90f * Math.Max(t - up, 0f);
                m.SetShaderParameter("t", t); m.SetShaderParameter("ly", y); m.SetShaderParameter("red", red); m.SetShaderParameter("body", body); m.SetShaderParameter("fan", fan);
                m.SetShaderParameter("bar", lead ? bar : 0f); m.SetShaderParameter("sheet", 1f - Win(t, up, up + 0.25f)); m.SetShaderParameter("beat", 0.3f * red);
            }
        }

        internal void ShowRescan(float q, float t, Func<Creature, Vector2> colour)
        {
            bool on = q >= 0f && q < 1.5f;
            if (GodotObject.IsInstanceValid(_copy)) { _copy.Visible = on; }
            float p = Mathf.Clamp(q, 0f, 1f), end = Win(q, 1.15f, 1.5f), fan = 1f - Win(q, 1f, 1.12f);
            p = p * p * (3f - 2f * p); end = end * end * (3f - 2f * end);
            foreach (Target g in _targets)
            {
                if (!GodotObject.IsInstanceValid(g.Rect)) { continue; }
                g.Rect.Visible = on && VegetaRescan.Here(g.Who);
                if (!g.Rect.Visible) { continue; }
                ShaderMaterial m = g.Mat; Vector2 tint = colour(g.Who);
                m.SetShaderParameter("t", t); m.SetShaderParameter("ly", g.Floor + 2f + (g.Head + 6f - g.Floor - 2f) * p); m.SetShaderParameter("red", tint.Y); m.SetShaderParameter("amber", tint.X); m.SetShaderParameter("body", 1f - end);
                m.SetShaderParameter("fan", g.Over ? 0f : fan); m.SetShaderParameter("bar", fan); m.SetShaderParameter("sheet", 0f); m.SetShaderParameter("beat", 0f);
            }
        }

        // where the light is at <t>, in units below the lens
        internal static float Height(float t, bool over, float head, float floor, float sky)
        {
            float p = Win(t, From, over ? Over : Settled), way = over ? p * p : p * (0.35f + 0.65f * p), y = floor + 2f + (head + 16f - floor - 2f) * way;
            if (!over) { return y - 90f * Math.Max(t - Settled, 0f); }
            if (t < Over) { return y; }
            float u = t - Over, fast = Math.Max(u - 0.10f, 0f);
            return y - 60f * u - (head + 16f - sky + 6f) / 0.09f * fast * fast;     // out of the screen as the lens cracks
        }

        internal void Show(float t)
        {
            if (Hunt) { ShowHunt(t); return; }
            bool on = t >= From && t < (_over ? Crack + 0.32f : 1.07f);
            if (GodotObject.IsInstanceValid(_copy)) { _copy.Visible = on; }
            float red = _over ? Win(t, Over - 0.01f, Over + 0.05f) : 0f; red = red * red * (3f - 2f * red);
            float body = _over ? 1f - Win(t, Crack, Crack + 0.32f) : 1f - Win(t, 0.88f, 1.07f);
            float fan = _over ? 1f - Win(t, Crack - 0.1f, Crack + 0.05f) : 1f - Win(t, 0.52f, 0.66f);
            foreach (Target g in _targets)
            {
                if (!GodotObject.IsInstanceValid(g.Rect)) { continue; }
                g.Rect.Visible = on && VegetaRescan.Here(g.Who);
                if (!g.Rect.Visible) { continue; }
                ShaderMaterial m = g.Mat;
                m.SetShaderParameter("t", t); m.SetShaderParameter("ly", Height(t, _over, g.Head, g.Floor, g.Sky)); m.SetShaderParameter("red", red); m.SetShaderParameter("body", body);
                m.SetShaderParameter("fan", fan); m.SetShaderParameter("bar", _over ? 1f - Win(t, Crack, Crack + 0.05f) : fan); m.SetShaderParameter("sheet", _over ? 1f : 1f - Win(t, 0.50f, 0.72f));
                m.SetShaderParameter("beat", 0.3f * red);
            }
        }
    }
}
