using System;
using Godot;

namespace VegetaMod.VegetaCode.Presentation
{
    public static class VegetaKiBall
    {
        internal const float Room = 4.2f;   // half the drawn square, in ball radii: the glow and the longest streaks reach that far

        // glow colour, pale colour next to the white
        internal static readonly Vector3[] Purple = { new Vector3(0.80f, 0.16f, 1f), new Vector3(0.95f, 0.74f, 1f) };
        internal static readonly Vector3[] White = { new Vector3(0.80f, 0.84f, 0.92f), new Vector3(0.96f, 0.98f, 1f) };
        internal static readonly Vector3[] Blue = { new Vector3(0.10f, 0.58f, 1f), new Vector3(0.70f, 0.93f, 1f) };
        internal static readonly Vector3[] Gold = { new Vector3(1f, 0.82f, 0.14f), new Vector3(1f, 0.96f, 0.66f) };
        internal static readonly Vector3[] Lemon = { new Vector3(0.98f, 0.95f, 0.40f), new Vector3(1f, 1f, 0.80f) };
        internal static readonly Vector3[] Green = { new Vector3(0.18f, 0.95f, 0.30f), new Vector3(0.78f, 1f, 0.78f) };
        internal static readonly Vector3[] Turquoise = { new Vector3(0.04f, 0.88f, 0.66f), new Vector3(0.70f, 1f, 0.92f) };   // Gogeta's Final Shine Kamehameha
        internal static readonly Vector3[] Orange = { new Vector3(1f, 0.52f, 0.10f), new Vector3(1f, 0.88f, 0.60f) };

        // Its names all start with k: Godot refuses a function whose names repeat the shader's own uniforms.
        // needs h2 and noise above it. P: from the ball's middle, in ball radii. Gives premultiplied colour (it adds light round the ball) and how solid it is.
        internal const string Look =
            "uniform float rays = 1.0;\n"
            + "float ki_rays(vec2 kq, float ko, float kt, float kf, float ks, float klo, float khi, float ksh) {\n"
            + " if (ko >= khi) { return 0.0; }\n"
            + " float kk = kt * 11.0 + ks; float ka = floor(kk); float kb = kk - ka; kb = kb * kb * (3.0 - 2.0 * kb); float ka0 = mod(ka, 64.0); float ka1 = mod(ka + 1.0, 64.0);\n"
            + " float kL = mix(noise(kq * kf + vec2(ka0 * 7.3 + ks, ka0 * 3.1 + 50.0)), noise(kq * kf + vec2(ka1 * 7.3 + ks, ka1 * 3.1 + 50.0)), kb); kL = clamp((kL - 0.25) / 0.6, 0.0, 1.0); kL = klo + (khi - klo) * kL * kL;\n"
            + " return pow(clamp(1.0 - ko / kL, 0.0, 1.0), 1.3) * smoothstep(ksh, ksh + 0.35, noise(kq * kf * 2.7 + vec2(ks * 3.0 + 20.0, 80.0)));\n"
            + "}\n"
            + "vec4 ki(vec2 kP, float kt, vec3 kglow, vec3 kpale, float kpow, float kroom) {\n"
            + " float kd = length(kP); vec2 kq = kP / max(kd, 0.001); float ko = max(kd - 1.0, 0.0);\n"
            + " float ked = smoothstep(0.0, 1.0, (kroom - kd) / (kroom * 0.45)); float kdisc = 1.0 - smoothstep(0.95, 1.06, kd);\n"
            + " float kr = 0.0;\n"
            + " if (kd > 0.8 && rays > 0.0) { kr = max(ki_rays(kq, ko, kt, 8.0, 2.0, 0.30, 1.90, 0.40), ki_rays(kq, ko, kt, 16.0, 6.0, 0.15, 0.90, 0.30) * 0.9); kr = max(kr, ki_rays(kq, ko, kt, 30.0, 9.0, 0.10, 0.50, 0.22) * 0.9) * rays; }\n"
            + " float kwide = pow(clamp(1.0 - kd / (3.9 * (1.0 + 0.05 * sin(kt * 23.0))), 0.0, 1.0), 1.8);\n"
            + " vec3 kc = kglow * (exp(-ko * 2.2) * 0.95 + kwide * 0.55) * kpow + kpale * exp(-ko * 9.0) * 0.45 + (kglow * 0.45 + kpale * 0.55) * kr * 0.95;\n"
            + " kc = kc * (1.0 - kdisc) + kdisc * (1.0 - (1.0 - kpale) * smoothstep(0.80, 1.02, kd) * 0.55);\n"
            + " float kal = clamp(kdisc + max(exp(-ko * 3.2) * 0.80, kr * 0.5) * (1.0 - kdisc), 0.0, 1.0);\n"   // the glow colours what is behind it: his white gloves
            + " return vec4(kc, kal) * ked;\n"
            + "}\n";

        // a ball on <holder>, unseen until Set
        internal static Sprite2D On(Node2D holder, Vector3[] c)
        {
            Sprite2D ball = VegetaChargeOrb.Make("VegetaKiBall", VegetaChargeOrb.Paint(c, 1f));
            ball.ZIndex = 1;
            holder.AddChild(ball);
            return ball;
        }

        // <unit>: its radius in screen units
        internal static void Set(Sprite2D ball, float unit, float fade, float rays = 1f)
        {
            if (ball == null || !GodotObject.IsInstanceValid(ball) || !ball.IsInsideTree()) { return; }
            Node2D holder = ball.GetParent() as Node2D;
            ShaderMaterial m = ball.Material as ShaderMaterial;
            if (holder == null || m == null) { return; }
            ball.Visible = unit > 0.5f && fade > 0.01f;
            float t = (Time.GetTicksMsec() % 60000UL) / 1000f;
            VegetaChargeOrb.Rays(m, rays);
            if (ball.Visible) { VegetaChargeOrb.Place(ball, m, holder.GlobalPosition, unit * (1f + 0.02f * Mathf.Sin(t * 31f)), t, 1f, Mathf.Clamp(fade, 0f, 1f)); }
        }

        internal static Sprite2D Alone(Node layer, Vector3[] c, float end, int z, System.Func<float, Vector2> at, System.Func<float, float> unit, float hand = 0f, float calm = float.MaxValue)
        {
            ShaderMaterial m = VegetaChargeOrb.Paint(c, 1f);
            m.SetShaderParameter("hand", hand);
            Sprite2D ball = VegetaChargeOrb.Make("VegetaKiBallAlone", m);
            ball.ZIndex = z;
            layer.AddChild(ball);
            Tween tw = ball.CreateTween();
            tw.TweenMethod(Callable.From<float>(delegate (float t)
            {
                if (!GodotObject.IsInstanceValid(ball) || !ball.IsInsideTree()) { return; }
                float r = unit(t);
                ball.Visible = r > 0.5f;
                if (t >= calm) { VegetaChargeOrb.Rays(m, 0f); }   // <calm>: from then on he fires, no rays any more
                if (ball.Visible) { VegetaChargeOrb.Place(ball, m, at(t), r * (1f + 0.03f * Mathf.Sin(t * 45f)), t, 1f, 1f); }
            }), 0f, end, end);
            tw.TweenCallback(Callable.From(new System.Action(ball.QueueFree)));
            return ball;
        }

        // 0..1, soft at both ends, while <t> runs from <a> to <b>
        internal static float Rise(float t, float a, float b) { float x = Mathf.Clamp((t - a) / Mathf.Max(b - a, 0.0001f), 0f, 1f); return x * x * (3f - 2f * x); }

        // the same ball on a holder that flies by itself, for as long as the holder lives
        internal static void Ride(Node2D holder, Vector3[] c, float unit, float seconds)
        {
            Sprite2D ball = On(holder, c);
            Tween tw = ball.CreateTween();
            tw.TweenMethod(Callable.From<float>(delegate (float t) { Set(ball, unit * (0.7f + 0.3f * Mathf.Clamp(t / 0.06f, 0f, 1f)), 1f); }), 0f, seconds, seconds);
        }
    }
}
