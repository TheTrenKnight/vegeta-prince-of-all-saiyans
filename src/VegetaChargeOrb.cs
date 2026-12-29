using System;
using System.Collections.Generic;
using Godot;

namespace VegetaMod.VegetaCode.Presentation
{
    public static class VegetaChargeOrb
    {
        private const string Dir = "res://Vegeta/Images/Charui/vegeta_combat_model";
        private const string End = "_galick_gun_charge_pose.png";
        private const float Start = 0.08f, Release = 0.75f, Off = 0.07f;
        private const float Full = 120f;   // the ball's radius when full, in picture pixels (2048 px canvas)
        private const float FullSs4 = 165f;

        // the middle between his palms, in picture pixels
        private static readonly Dictionary<string, Vector2> Hands = new Dictionary<string, Vector2>(StringComparer.Ordinal)
        {
            { Dir + End, new Vector2(1300f, 682f) },
            { Dir + "_majin" + End, new Vector2(1432f, 622f) },
            { Dir + "_super_saiyan_1" + End, new Vector2(1432f, 622f) },
            { Dir + "_super_saiyan_2" + End, new Vector2(1432f, 622f) },
            { Dir + "_ultra_ego" + End, new Vector2(1432f, 622f) },
            { Dir + "_super_vegeta" + End, new Vector2(1368f, 606f) },
            { Dir + "_super_saiyan_3" + End, new Vector2(1424f, 651f) },
            { Dir + "_super_saiyan_4" + End, new Vector2(1248f, 440f) },
            { Dir + "_super_saiyan_god" + End, new Vector2(1368f, 650f) },
            { Dir + "_super_saiyan_blue" + End, new Vector2(1440f, 660f) },
            { Dir + "_super_saiyan_blue_evolved" + End, new Vector2(1325f, 770f) },
            { Dir + "_ultra_ego_destroyer" + End, new Vector2(710f, 745f) }
        };

        private const string Code =
            "shader_type canvas_item; render_mode unshaded, blend_premul_alpha;\n"
            + "uniform float t; uniform float r; uniform float room; uniform float fade; uniform float power; // r: 0..1 of full size; room: half the square in full radii\n"
            + "uniform vec3 glow; uniform vec3 pale; uniform float hand = 0.0; // hand: how far the glow steps back on the side of his hands (minus: his hands are to the right)\n"
            + "uniform float rainbow = 0.0; // 1: the glow runs through all colours round the ball and slowly turns (Gogeta's Stardust Breaker)\n"
            + "vec3 hues(float h, float s) { return vec3(1.0) - s * (vec3(1.0) - clamp(abs(fract(vec3(h) + vec3(0.0, 2.0 / 3.0, 1.0 / 3.0)) * 6.0 - vec3(3.0)) - vec3(1.0), vec3(0.0), vec3(1.0))); }\n"
            + VegetaKiMoves.Corner
            + "float noise(vec2 p) { vec2 i = floor(p); vec2 f = p - i; f = f * f * (3.0 - 2.0 * f);\n"
            + " return mix(mix(hc(i), hc(i + vec2(1.0, 0.0)), f.x), mix(hc(i + vec2(0.0, 1.0)), hc(i + vec2(1.0, 1.0)), f.x), f.y); }\n"
            + VegetaKiBall.Look
            + "void fragment() { vec2 p = (UV - 0.5) * 2.0 * room / max(r, 0.001); float g = length(p);\n"
            + " float back = 1.0 - abs(hand) * smoothstep(0.05, 0.75, -p.x * sign(hand) / max(g, 0.001)) * smoothstep(0.97, 1.06, g);\n"
            + " vec3 c1 = glow; vec3 c2 = pale;\n"
            + " if (rainbow > 0.5) { float h = atan(p.y, p.x) / 6.2831853 + t * 0.55 + 0.05 * g; c1 = hues(h, 0.88); c2 = hues(h, 0.30); }\n"
            + " COLOR = ki(p, t, c1, c2, power, room) * back * fade; }\n";
        private static Shader s_shader;
        private static ImageTexture s_dot;

        // where a fired ball touches him, in picture pixels: his front palm across, the middle of both palms up and down.
        private static readonly Dictionary<string, Vector2> Touch = new Dictionary<string, Vector2>(StringComparer.Ordinal)
        {
            { Dir + "_galick_gun_pose.png", new Vector2(1512f, 740f) },
            { Dir + "_majin_galick_gun_pose.png", new Vector2(1633f, 864f) },
            { Dir + "_super_saiyan_1_galick_gun_pose.png", new Vector2(1633f, 864f) },
            { Dir + "_super_saiyan_2_galick_gun_pose.png", new Vector2(1633f, 864f) },
            { Dir + "_ultra_ego_galick_gun_pose.png", new Vector2(1633f, 864f) },
            { Dir + "_super_vegeta_galick_gun_pose.png", new Vector2(1501f, 876f) },
            { Dir + "_super_saiyan_3_galick_gun_pose.png", new Vector2(1493f, 896f) },
            { Dir + "_super_saiyan_4_galick_gun_pose.png", new Vector2(1560f, 1016f) },
            { Dir + "_super_saiyan_god_galick_gun_pose.png", new Vector2(1613f, 900f) },
            { Dir + "_ultra_ego_destroyer_galick_gun_pose.png", new Vector2(1325f, 875f) },
            { Dir + "_final_flash_throw_pose.png", new Vector2(1775f, 900f) },
            { Dir + "_final_flash_throw_pose_ue.png", new Vector2(1855f, 895f) },
            { Dir + "_super_saiyan_blue_galick_gun_pose.png", new Vector2(1790f, 885f) },
            { Dir + "_super_saiyan_blue_evolved_galick_gun_pose.png", new Vector2(1715f, 990f) },
            { Dir + "_final_flash_throw_pose_blue.png", new Vector2(1600f, 1020f) },
            { Dir + "_final_flash_throw_pose_evolved.png", new Vector2(1475f, 850f) },
            { Dir + "_final_flash_throw_pose_majin.png", new Vector2(1855f, 895f) },
            { Dir + "_final_flash_throw_pose_ssj.png", new Vector2(1855f, 895f) },
            { Dir + "_final_flash_throw_pose_ssj2.png", new Vector2(1855f, 895f) },
            { Dir + "_final_flash_throw_pose_ssj3.png", new Vector2(1528f, 852f) },
            { Dir + "_final_flash_throw_pose_super_vegeta.png", new Vector2(1569f, 841f) },
            { Dir + "_final_flash_throw_pose_god.png", new Vector2(1630f, 994f) },
            { Dir + "_final_flash_throw_pose_destroyer.png", new Vector2(1405f, 835f) },
            { Dir + "_final_flash_throw_pose_ssj4.png", new Vector2(1717f, 1186f) }
        };

        // the middle of a fired ball of radius <orb> (screen units) in front of his palms in picture <pose>; <old>: the beam's old start, on his hands (pictures not in the table)
        public static Vector2 InFront(Sprite2D model, string pose, Vector2 old, float orb)
        {
            float side = model.FlipH ? -1f : 1f;
            Vector2 spot;
            if (pose == null || !Touch.TryGetValue(pose, out spot)) { return old + new Vector2(orb * side, 0f); }
            return model.ToGlobal(new Vector2((spot.X - 1024f) * side, spot.Y - 1024f)) + new Vector2(0.9f * orb * side, 0f);
        }

        // the last ball in his hands, for the beam that comes out of it
        private struct LastBall { public Vector2 At; public float Unit; public ulong When; }
        private static readonly Dictionary<ulong, LastBall> s_last = new Dictionary<ulong, LastBall>();

        internal static void Leave(Sprite2D model, Vector2 at, float unit)
        {
            LastBall b = new LastBall(); b.At = at; b.Unit = unit; b.When = Time.GetTicksMsec();
            s_last[model.GetInstanceId()] = b;
        }

        internal static bool Take(Sprite2D model, out Vector2 at, out float unit)
        {
            LastBall b;
            at = Vector2.Zero; unit = 0f;
            if (model == null || !s_last.TryGetValue(model.GetInstanceId(), out b)) { return false; }
            s_last.Remove(model.GetInstanceId());
            at = b.At; unit = b.Unit;
            return Time.GetTicksMsec() - b.When < 300UL;
        }

        // how full the ball is, <t> seconds into the charge: swells fast, then trembles, then tightens just before the shot
        public static float Size(float t)
        {
            float k = Mathf.Clamp((t - Start) / 0.46f, 0f, 1f);
            float grow = 0.12f + 0.88f * (1f - (1f - k) * (1f - k));
            float tight = 1f - 0.14f * Mathf.Clamp((t - (Release - 0.11f)) / 0.11f, 0f, 1f);
            return grow * tight * (1f + 0.035f * Mathf.Sin(t * 46f) * k);
        }

        public static void Show(Sprite2D model, string pose)
        {
            try
            {
                Vector2 spot;
                if (model == null || !GodotObject.IsInstanceValid(model) || !model.IsInsideTree() || pose == null || !Hands.TryGetValue(pose, out spot)) { return; }
                Node parent = model.GetParent();
                if (parent == null) { return; }
                ShaderMaterial m = Paint(VegetaKiBall.Purple, 1f);
                Sprite2D ball = Make("VegetaChargeOrb", m);
                parent.AddChild(ball);
                Tween tw = ball.CreateTween();
                tw.TweenMethod(Callable.From<float>(delegate (float t) { Step(ball, m, model, pose, spot, t); }), 0f, Release + Off, Release + Off);
                ulong id = model.GetInstanceId();
                tw.TweenCallback(Callable.From(new Action(delegate { s_last.Remove(id); if (GodotObject.IsInstanceValid(ball)) { ball.QueueFree(); } })));
            }
            catch (Exception ex)
            {
                GD.PrintErr("[Vegeta][Vfx] charge orb skipped: " + ex.Message);
            }
        }

        // the ball's look: its two colours (VegetaKiBall) and how strong the glow is
        internal static ShaderMaterial Paint(Vector3[] c, float power)
        {
            if (s_shader == null || !GodotObject.IsInstanceValid(s_shader)) { s_shader = new Shader(); s_shader.Code = Code; }
            ShaderMaterial m = new ShaderMaterial(); m.Shader = s_shader;
            m.SetShaderParameter("room", VegetaKiBall.Room); m.SetShaderParameter("t", 0f); m.SetShaderParameter("r", 0f); m.SetShaderParameter("fade", 0f);
            m.SetShaderParameter("glow", c[0]); m.SetShaderParameter("pale", c[1]); m.SetShaderParameter("power", power);
            return m;
        }

        internal static Sprite2D Make(string name, ShaderMaterial m)
        {
            if (s_dot == null || !GodotObject.IsInstanceValid(s_dot)) { Image im = Image.CreateEmpty(4, 4, false, Image.Format.Rgba8); im.Fill(Colors.White); s_dot = ImageTexture.CreateFromImage(im); }
            Sprite2D ball = new Sprite2D(); ball.Name = name; ball.Texture = s_dot; ball.Material = m; ball.ZIndex = 24; ball.Visible = false;
            return ball;
        }

        // the rays round the ball, 1..0: they belong to the charging only; a ball that fires a beam has none
        internal static void Rays(ShaderMaterial m, float rays) { m.SetShaderParameter("rays", rays); }

        // the ball at <at>, <unit> screen units in radius when full
        internal static void Place(Sprite2D ball, ShaderMaterial m, Vector2 at, float unit, float t, float size, float fade)
        {
            float half = unit * VegetaKiBall.Room;
            ball.GlobalTransform = new Transform2D(0f, new Vector2(half * 2f / 4f, half * 2f / 4f), 0f, at);
            m.SetShaderParameter("t", t); m.SetShaderParameter("r", size); m.SetShaderParameter("fade", fade);
        }

        private static void Step(Sprite2D ball, ShaderMaterial m, Sprite2D model, string pose, Vector2 spot, float t)
        {
            if (!GodotObject.IsInstanceValid(ball)) { return; }
            // once the charge picture is gone (he fires, is hit, or changes form) so is the ball
            bool on = GodotObject.IsInstanceValid(model) && model.IsInsideTree() && t >= Start && t < Release && string.Equals(VegetaFrames.ShownPath(model), pose, StringComparison.Ordinal);
            ball.Visible = on;
            if (!on) { return; }
            float side = model.FlipH ? -1f : 1f;
            Vector2 at = model.ToGlobal(new Vector2((spot.X - 1024f) * side, spot.Y - 1024f));
            float unit = (pose == Dir + "_super_saiyan_4" + End ? FullSs4 : Full) * Mathf.Abs(model.GlobalScale.Y);
            Place(ball, m, at, unit, t, Size(t), Mathf.Clamp((t - Start) / 0.06f, 0f, 1f));
            Leave(model, at, unit * Size(t));
        }
    }
}
