using System;
using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;

namespace VegetaMod.VegetaCode.Presentation
{
    internal static class VegetaApeHowl
    {
        private const string Name = "VegetaApeHowl";
        private const float Apart = 0.17f, Life = 0.66f;   // a new wave every .17 s for as long as he howls; each lives .66 s
        internal static readonly Vector2 Charging = new Vector2(1600f, 412f), Standing = new Vector2(1472f, 285f);   // his lips, in pixels of the 2048 picture
        private static readonly Rect2 Room = new Rect2(-235f, -435f, 670f, 870f);

        internal const string Code = "shader_type canvas_item; render_mode unshaded, blend_premul_alpha;\n"
            + "uniform sampler2D screen : hint_screen_texture, repeat_disable, filter_linear;\n"
            + "uniform float su; uniform float sd; uniform vec4 view; uniform float fade = 1.0; // su: seconds since the howl began, sd: how long he howls\n"
            + "const vec2 FW = vec2(0.966, -0.259); // the way he howls: ahead, a little up\n"
            + "float h1(float i, float k) { return fract(sin(i * 127.1 + k * 311.7) * 43758.5453); }\n"
            + "float h2(vec2 p) { uvec2 a = uvec2(ivec2(floor(p * 10.0 + 0.5))); uint n = a.x * 374761393u + a.y * 668265263u; n = (n ^ (n >> 13u)) * 1274126177u; n = n ^ (n >> 16u); return float(n & 16777215u) / 16777216.0; }\n"
            + "float noise(vec2 p) { vec2 i = floor(p); vec2 f = p - i; f = f * f * f * (f * (f * 6.0 - 15.0) + 10.0); return mix(mix(h2(i), h2(i + vec2(1.0, 0.0)), f.x), mix(h2(i + vec2(0.0, 1.0)), h2(i + vec2(1.0, 1.0)), f.x), f.y); }\n"
            + "vec4 over(vec4 c, vec3 x, float a) { a = clamp(a, 0.0, 1.0); return vec4(x * a, a) + c * (1.0 - a); }\n"
            + "float S(float a, float b, float x) { float v = clamp((x - a) / (b - a), 0.0, 1.0); return v * v * (3.0 - 2.0 * v); }\n"
            + "void fragment() {\n"
            + " vec2 d = view.xy + UV * view.zw; vec2 one = vec2(dFdx(d.x), abs(dFdy(d.y))); vec2 bend = vec2(0.0); vec4 c = vec4(0.0);\n"
            + " float l = max(length(d), 0.001); float a = atan(d.y, d.x); float w = S(-0.35, 0.75, dot(d / l, FW)); float n0 = floor(su / 0.17);\n"
            + " if (w > 0.0) { for (int i = 0; i < 5; i++) {\n"
            + "  float n = n0 - float(i); if (n < 0.0 || n * 0.17 > sd) { continue; }\n"
            + "  float q = (su - n * 0.17) / 0.66; if (q >= 1.0) { continue; }\n"
            + "  float r = mix(12.0, 360.0, 1.0 - pow(1.0 - q, 1.7)); float fd = pow(1.0 - q, 1.1) * S(0.0, 0.08, q) * w; float G = 0.35 + r / 190.0; float tri = 0.0;\n"
            + "  for (int z = 0; z < 2; z++) {\n"   // sharp teeth of uneven size, no wobble
            + "   float A = a * (z == 0 ? 11.0 : 27.0) + n * (z == 0 ? 1.7 : 4.1); float m = floor(A); float h = A - m; float pk = mix(0.25, 0.75, h1(m + n * 13.0, 31.0 + float(z)));\n"
            + "   float v = h < pk ? h / pk : (1.0 - h) / (1.0 - pk); tri += pow(v, 1.6) * (z == 0 ? 9.0 : 5.0) * (0.35 + h1(m + n * 13.0, 41.0 + float(z)));\n"
            + "  }\n"
            + "  float e = r + (tri - 5.0) * G - l; float inside = max(e, 0.0); float bell = (e - 10.0) / 16.0;\n"
            + "  bend += d / max(l, 1.0) * 18.0 * exp(-bell * bell) * fd;\n"
            + "  c = over(c, vec3(0.02, 0.04, 0.08), S(-0.5, 0.8, e) * (0.12 + 0.26 * exp(-inside / (26.0 * G + 6.0))) * fd);\n"   // darker air inside, darkest at the edge
            + "  float k = noise(vec2(a * 58.0 + n * 11.0, n * 1.7)); float sp = (8.0 + 52.0 * k * k) * G;\n"
            + "  c = over(c, vec3(0.01, 0.02, 0.05), step(0.0, e) * (1.0 - S(0.1, 1.0, e / sp)) * 0.50 * fd * S(0.30, 0.55, k));\n"   // dark notches
            + "  c = over(c, vec3(0.80, 0.90, 1.0), S(-0.5, 0.8, e) * exp(-inside / (7.0 * G + 2.0)) * 0.38 * fd);\n"   // the light bends at the edge
            + "  float wd = (0.5 + 1.5 * S(0.30, 0.75, noise(vec2(a * 6.0 + n * 9.0, 4.0)))) * (0.75 + 0.4 * G); c = over(c, vec3(0.95, 0.98, 1.0), clamp(wd - abs(e - 0.8) + 0.5, 0.0, 1.0) * 0.85 * fd);\n"
            + " } }\n"
            + " bend *= fade; c *= fade; float on = max(c.a, clamp(length(bend) * 4.0, 0.0, 1.0));\n"
            + " vec2 to = vec2(bend.x / (abs(one.x) < 0.00001 ? 1.0 : one.x), bend.y / max(one.y, 0.00001)) * SCREEN_PIXEL_SIZE;\n"
            + " vec3 behind = clamp(textureLod(screen, SCREEN_UV - to, 0.0).rgb, 0.0, 1.0);\n"
            + " COLOR = vec4((behind * (1.0 - c.a) + c.rgb) * step(0.002, on), step(0.002, on));\n"   // where nothing bends it is the picture behind, so there is no seam
            + "}\n";
        private static Shader s_shader;

        // he charges Ki: the waves follow his mouth in the charge pose
        internal static void Charge(Creature me)
        {
            try
            {
                NCombatRoom room = NCombatRoom.Instance;
                NCreature node = room == null ? null : room.GetCreatureNode(me);
                Sprite2D model = node == null || node.Visuals == null ? null : node.Visuals.GetNodeOrNull<Sprite2D>(new NodePath("StaticModel"));
                Node holder = model == null ? null : model.GetParent();
                if (holder == null || !model.IsInsideTree() || model.Texture == null) { return; }
                Node2D old = holder.GetNodeOrNull<Node2D>(new NodePath(Name));
                if (old != null) { old.Name = Name + "Old"; old.QueueFree(); }
                Node2D root = Make(holder, model.ZIndex);
                holder.MoveChild(root, model.GetIndex(false));   // right behind his sprite, over the aura that is behind him
                Run(root, 0.70f, delegate
                {
                    if (!GodotObject.IsInstanceValid(model) || !model.IsInsideTree() || model.Texture == null || !(model.Texture.ResourcePath.Contains("great_ape") || model.Texture.ResourcePath.Contains("_frame_ape_"))) { return null; }
                    Vector2 size = model.GetRect().Size, at = (Charging / 2048f - new Vector2(0.5f, 0.5f)) * size;
                    if (model.FlipH) { at.X = -at.X; }
                    Transform2D his = model.GlobalTransform;
                    float unit = size.Y / 2048f / 0.176f;   // one of his units in the sprite's own pixels
                    return new Transform2D(his.X * unit * (model.FlipH ? -1f : 1f), his.Y * unit, his * (model.GetRect().GetCenter() + at));
                });
            }
            catch (Exception ex) { GD.PrintErr("[Vegeta] ape howl skipped: " + ex.Message); }
        }

        // a node for the waves; the copy of the screen comes right before them, so they bend everything drawn until then
        internal static Node2D Make(Node holder, int z)
        {
            if (s_shader == null || !GodotObject.IsInstanceValid(s_shader)) { s_shader = new Shader(); s_shader.Code = Code; }
            Node2D root = new Node2D(); root.Name = Name; root.ZIndex = z;
            BackBufferCopy copy = new BackBufferCopy(); copy.CopyMode = BackBufferCopy.CopyModeEnum.Viewport; copy.Visible = false; root.AddChild(copy);
            ShaderMaterial m = new ShaderMaterial(); m.Shader = s_shader;
            m.SetShaderParameter("view", new Vector4(Room.Position.X, Room.Position.Y, Room.Size.X, Room.Size.Y));
            Sprite2D s = VegetaChargeOrb.Make("Waves", m); s.Visible = false; s.ZIndex = 0;
            s.Transform = new Transform2D(new Vector2(Room.Size.X / 4f, 0f), new Vector2(0f, Room.Size.Y / 4f), Room.GetCenter());   // drawn with a 4 x 4 picture
            root.AddChild(s);
            holder.AddChild(root, false, Node.InternalMode.Disabled);
            return root;
        }

        // the waves <t> seconds after he opened his mouth, for <howls> seconds; <at>: his mouth, x the way he looks, one unit long
        internal static void Show(Node2D root, float t, float howls, Transform2D at, float fade = 1f)
        {
            if (root == null || !GodotObject.IsInstanceValid(root) || !root.IsInsideTree()) { return; }
            BackBufferCopy copy = root.GetChild<BackBufferCopy>(0); Sprite2D s = root.GetChild<Sprite2D>(1);
            copy.Visible = s.Visible = t >= 0f && t < howls + Life && fade > 0.01f;
            if (!s.Visible) { return; }
            root.GlobalTransform = at;
            ShaderMaterial m = (ShaderMaterial)s.Material;
            m.SetShaderParameter("su", t); m.SetShaderParameter("sd", howls); m.SetShaderParameter("fade", Mathf.Clamp(fade, 0f, 1f));
        }

        private static void Run(Node2D root, float howls, Func<Transform2D?> mouth)
        {
            float all = 0.05f + howls + Life;
            Tween tw = root.CreateTween();
            tw.TweenMethod(Callable.From<float>(delegate (float t)
            {
                Transform2D? at = mouth();
                if (at == null) { if (GodotObject.IsInstanceValid(root)) { root.Visible = false; } return; }
                Show(root, t - 0.05f, howls, at.Value);
            }), 0f, all, all);
            tw.TweenCallback(Callable.From(new Action(delegate { if (GodotObject.IsInstanceValid(root)) { root.QueueFree(); } })));
        }
    }
}
