using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using BaseLib.Utils;
using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Vfx.Utilities;
using MegaCrit.Sts2.Core.ValueProps;
using VegetaMod.VegetaCode.Characters;
using VegetaMod.VegetaCode.Helpers;
using VegetaMod.VegetaCode.Presentation;

namespace VegetaMod.VegetaCode.Cards.Token
{
    public class VegetaGogetaKeepUp : VegetaGogetaCard
    {
        public const string CardId = "VEGETAMOD-VEGETA_GOGETA_KEEP_UP";
        // his poses, vegeta_combat_model_frame_<prefix>keepup_<name>.png
        internal static readonly string[] PoseNames = { "taunt", "jump", "fly", "down", "chamber", "side", "land" };
        private const float Length = 1.5f;
        private static readonly Color Gold = new Color(1f, 0.85f, 0.4f);
        private static Texture2D s_radial;

        protected override IEnumerable<DynamicVar> CanonicalVars
        {
            get { return new DynamicVar[] { new DamageVar(6m, ValueProp.Move), new DynamicVar("Repeat", 2m), new PowerVar<WeakPower>(2m) }; }
        }

        public VegetaGogetaKeepUp()
            : base(1, CardType.Attack, TargetType.AnyEnemy)
        {
        }

        protected override void OnUpgrade()
        {
        }

        protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
        {
            Creature me = Owner == null ? null : Owner.Creature;
            Creature foe = cardPlay.Target;
            if (me == null || foe == null) { return; }
            VegetaFormVisuals.RefreshFacingToTarget(me, foe);
            Play(me, foe);
            await Wait(0.12f);
            float now = 0.12f;
            await VegetaPowerCmd.Apply<WeakPower>(choiceContext, foe, DynamicVars.Weak.BaseValue, me, this);
            for (int i = 0; i < 2; i++)
            {
                float hit = i == 0 ? 0.46f : 0.60f;
                await Wait(hit - now); now = hit;
                if (foe.IsDead) { break; }
                await CommonActions.CardAttack(this, cardPlay, 1, null, null, null).Execute(choiceContext);
            }
            await Wait(Math.Max(0f, Length - now));
        }

        private static Task Wait(float secs) { return Cmd.CustomScaledWait(secs, secs, false, default(CancellationToken)); }

        // ------------------------------------------------------------ helpers
        private static Texture2D Radial()
        {
            if (s_radial != null) { return s_radial; }
            Gradient g = new Gradient();
            g.SetColor(0, new Color(1, 1, 1, 1)); g.SetOffset(0, 0f);
            g.SetColor(1, new Color(1, 1, 1, 0)); g.SetOffset(1, 1f);
            g.AddPoint(0.45f, new Color(1, 1, 1, 0.55f));
            GradientTexture2D t = new GradientTexture2D();
            t.Gradient = g; t.Fill = GradientTexture2D.FillEnum.Radial;
            t.FillFrom = new Vector2(0.5f, 0.5f); t.FillTo = new Vector2(1f, 0.5f); t.Width = 128; t.Height = 128;
            s_radial = t;
            return s_radial;
        }

        // one shared additive material
        private static CanvasItemMaterial s_additive;

        private static CanvasItemMaterial Additive()
        {
            if (s_additive == null) { s_additive = new CanvasItemMaterial(); s_additive.BlendMode = CanvasItemMaterial.BlendModeEnum.Add; }
            return s_additive;
        }

        private static float Win(float t, float a, float b) { return Mathf.Clamp((t - a) / (b - a), 0f, 1f); }
        private static float EaseOut(float x) { x = Mathf.Clamp(x, 0f, 1f); return 1f - (1f - x) * (1f - x); }
        private static float EaseIn(float x) { x = Mathf.Clamp(x, 0f, 1f); return x * x; }
        private static float Bump(float t, float a, float b) { return Mathf.Sin(Win(t, a, b) * Mathf.Pi); }
        private static float Frac(float x) { return x - Mathf.Floor(x); }

        // a crescent (smear) along an arc: thick in the middle, pointed at both ends; `side` mirrors it left / right
        private static Vector2[] Crescent(Vector2 center, float radius, float a0, float a1, float width, float grow, float side)
        {
            int n = 18;
            Vector2[] pts = VegetaShapePool.Take((n + 1) * 2);
            float aEnd = Mathf.Lerp(a0, a1, grow);
            for (int i = 0; i <= n; i++)
            {
                float k = (float)i / n;
                float ang = Mathf.Lerp(a0, aEnd, k);
                Vector2 d = new Vector2(Mathf.Cos(ang) * side, Mathf.Sin(ang));
                pts[i] = center + d * radius;
                pts[(n + 1) * 2 - 1 - i] = center + d * (radius - width * Mathf.Sin(k * Mathf.Pi));
            }
            return pts;
        }

        private static Vector2[] Shrink(Vector2[] pts, float k)
        {
            Vector2 c = Vector2.Zero;
            foreach (Vector2 p in pts) { c += p; }
            c /= pts.Length;
            Vector2[] o = VegetaShapePool.Take(pts.Length);
            for (int i = 0; i < pts.Length; i++) { o[i] = c + (pts[i] - c) * k; }
            return o;
        }

        private static Vector2[] Streak(Vector2 a, Vector2 b, float width)
        {
            Vector2 n = (b - a).Normalized().Orthogonal() * width / 2f;
            Vector2 m = (a + b) / 2f;
            Vector2[] pts = VegetaShapePool.Take(4);
            pts[0] = a; pts[1] = m + n; pts[2] = b; pts[3] = m - n;
            return pts;
        }

        // the 8-point glint at his chest (32 px)
        private static Vector2[] Glint()
        {
            Vector2[] pts = VegetaShapePool.Take(8);
            for (int i = 0; i < 8; i++)
            {
                float ang = Mathf.Tau * i / 8f - Mathf.Pi / 2f;
                pts[i] = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * (i % 2 == 0 ? 32f : 8f);
            }
            return pts;
        }

        // ------------------------------------------------------------ the animation
        private static void Play(Creature me, Creature foe)
        {
            try
            {
                NCombatRoom room = NCombatRoom.Instance;
                NCreature meNode = room == null ? null : room.GetCreatureNode(me);
                NCreature foeNode = room == null ? null : room.GetCreatureNode(foe);
                Sprite2D model = meNode == null || meNode.Visuals == null ? null : meNode.Visuals.GetNodeOrNull<Sprite2D>(new NodePath("StaticModel"));
                Node layer = room == null ? null : room.CombatVfxContainer;
                if (model == null || model.Texture == null || foeNode == null || layer == null) { return; }
                VegetaKiSfx.Play(me, "gogeta_keep_up");
                Sprite2D foeModel = foeNode.Visuals == null ? null : foeNode.Visuals.GetNodeOrNull<Sprite2D>(new NodePath("StaticModel"));
                Vector2 home = model.GlobalPosition;
                Vector2 gscale = model.GlobalScale;
                Rect2 rect = model.GetRect();
                Vector2 bodyMid = model.ToGlobal(rect.GetCenter());
                Vector2 toModel = home - bodyMid;   // sprite-centre spot -> the model's own position
                float gogH = rect.Size.Y * Mathf.Abs(gscale.Y);
                Vector2 body = foeNode.VfxSpawnPosition;
                float side = body.X >= home.X ? 1f : -1f;
                float foeH = 300f;
                if (foeModel != null && foeModel.Texture != null) { foeH = foeModel.GetRect().Size.Y * Mathf.Abs(foeModel.GlobalScale.Y); }
                Vector2 head = body + new Vector2(0, -foeH * 0.36f);
                Vector2 chest = body + new Vector2(0, -foeH * 0.12f);
                Vector2 air = body + new Vector2(-300f * side, -300f);
                Vector2 kick1 = body + new Vector2(-160f * side, -140f);
                Vector2 kick2 = body + new Vector2(-170f * side, -60f);
                Vector2 mountain = body + new Vector2(360f * side, -270f);

                List<Node2D> all = new List<Node2D>();
                Func<Node2D, int, Node2D> add = delegate (Node2D n, int z) { n.ZIndex = z; layer.AddChildSafely(n); all.Add(n); return n; };
                Func<Color, bool, Polygon2D> poly = delegate (Color c, bool additive)
                {
                    Polygon2D p = new Polygon2D(); p.Color = c; if (additive) { p.Material = Additive(); } return p;
                };
                Func<Color, bool, Sprite2D> glow = delegate (Color c, bool additive)
                {
                    Sprite2D s = new Sprite2D(); s.Texture = Radial(); s.Modulate = c; if (additive) { s.Material = Additive(); } return s;
                };
                Func<Sprite2D, Color, Sprite2D> copyOf = delegate (Sprite2D src, Color c)
                {
                    Sprite2D s = new Sprite2D(); s.Texture = src.Texture; s.FlipH = src.FlipH; s.Offset = src.Offset; s.Centered = src.Centered; s.Modulate = c; return s;
                };
                Sprite2D crash = (Sprite2D)add(glow(new Color(0.7f, 0.6f, 0.5f, 0), false), 27);
                List<Sprite2D> bits = new List<Sprite2D>();
                for (int i = 0; i < 6; i++) { bits.Add((Sprite2D)add(glow(new Color(0.35f, 0.28f, 0.22f, 0), false), 27)); }
                Sprite2D flyer = foeModel != null && foeModel.Texture != null ? (Sprite2D)add(copyOf(foeModel, new Color(1, 1, 1, 0)), 28) : null;
                Vector2 foeScale = foeModel != null ? foeModel.GlobalScale : Vector2.One;
                Vector2 foeHome = foeModel != null ? foeModel.GlobalPosition : body;
                List<Polygon2D> speed = new List<Polygon2D>();
                for (int i = 0; i < 6; i++) { speed.Add((Polygon2D)add(poly(new Color(1, 1, 1, 0), true), 28)); }
                Sprite2D aura = (Sprite2D)add(glow(new Color(Gold.R, Gold.G, Gold.B, 0), true), 29);
                List<Sprite2D> ghosts = new List<Sprite2D>();
                for (int i = 0; i < 3; i++) { ghosts.Add((Sprite2D)add(copyOf(model, new Color(1f, 0.9f, 0.6f, 0)), 29)); }
                Sprite2D actor = (Sprite2D)add(copyOf(model, Colors.White), 30);
                Texture2D standTex = model.Texture;
                Texture2D[] poses = MovePictures(me, "keepup", PoseNames);
                List<Polygon2D> streaks = new List<Polygon2D>();
                for (int i = 0; i < 10; i++) { streaks.Add((Polygon2D)add(poly(new Color(1f, 0.95f, 0.75f, 0), true), 31)); }
                Polygon2D[] edges = new Polygon2D[2], cores = new Polygon2D[2];
                Sprite2D[] stars = new Sprite2D[2];
                for (int i = 0; i < 2; i++)
                {
                    edges[i] = (Polygon2D)add(poly(new Color(Gold.R, Gold.G, Gold.B, 0), false), 32);
                    cores[i] = (Polygon2D)add(poly(new Color(1, 1, 1, 0), false), 33);
                    stars[i] = (Sprite2D)add(glow(new Color(1, 1, 1, 0), true), 34);
                }
                Sprite2D shine = (Sprite2D)add(glow(new Color(1f, 0.9f, 0.5f, 0), true), 35);
                Polygon2D glint = (Polygon2D)add(poly(new Color(1f, 1f, 0.9f, 0), false), 36);
                glint.Polygon = Glint();
                HideSprite(model, all);

                bool[] shook = new bool[3];
                Tween tw = layer.CreateTween();
                tw.TweenMethod(Callable.From<float>(delegate (float t)
                {
                    // ---- Gogeta (positions are sprite centres; toModel turns them into the model's own position)
                    Vector2 pos = bodyMid;
                    float sx = 1f, sy = 1f, bright = 0f, alpha = 1f;
                    pos += new Vector2(28f * side, 0) * Bump(t, 0.0f, 0.20f);
                    if (t >= 0.20f && t < 0.28f) { float u = Win(t, 0.20f, 0.28f); sx = Mathf.Lerp(1f, 0.03f, u * u); sy = 1f + 0.15f * u; bright = u; }
                    else if (t >= 0.28f && t < 0.30f) { alpha = 0f; }
                    else if (t >= 0.30f && t < 0.62f)
                    {
                        if (t < 0.36f) { float u = Win(t, 0.30f, 0.36f); pos = air; sx = Mathf.Lerp(0.03f, 1f, EaseOut(u)); sy = 1.15f - 0.15f * u; bright = 1f - u; }
                        else if (t < 0.46f) { pos = air.Lerp(kick1, EaseIn(Win(t, 0.36f, 0.46f))); }
                        else { pos = kick1.Lerp(kick2, EaseOut(Win(t, 0.46f, 0.54f))) + new Vector2(32f * side, 0) * Bump(t, 0.52f, 0.62f); }
                    }
                    else if (t >= 0.62f) { pos = kick2.Lerp(bodyMid, EaseOut(Win(t, 0.62f, 0.85f))); }
                    if (t >= 0.90f)
                    {
                        float tug = Bump(t, 0.90f, 1.00f) + Bump(t, 1.00f, 1.10f);
                        float flex = Bump(t, 1.12f, 1.40f);
                        sy *= 1f + 0.05f * tug + 0.03f * flex; sx *= 1f - 0.03f * tug + 0.08f * flex;
                        pos += new Vector2(0, -12f * tug);
                    }
                    // taunt 0-0.30, jump 0.30, flying kick 0.36, downward kick 0.41, chamber 0.48, side kick 0.53-0.64, landing 0.78-0.90
                    Texture2D cur = standTex;
                    if (poses != null)
                    {
                        int pi = t < 0.30f ? 0 : t < 0.36f ? 1 : t < 0.41f ? 2 : t < 0.48f ? 3 : t < 0.53f ? 4 : t < 0.64f ? 5 : (t >= 0.78f && t < 0.90f) ? 6 : -1;
                        if (pi >= 0) { cur = poses[pi]; }
                    }
                    if (GodotObject.IsInstanceValid(actor))
                    {
                        actor.Texture = cur;
                        actor.GlobalPosition = pos + toModel; actor.GlobalScale = new Vector2(gscale.X * sx, gscale.Y * sy);
                        actor.Modulate = new Color(1f + 1.5f * bright, 1f + 1.4f * bright, 1f + 1f * bright, alpha);
                    }
                    for (int i = 0; i < ghosts.Count; i++)
                    {
                        Sprite2D g = ghosts[i];
                        if (!GodotObject.IsInstanceValid(g)) { continue; }
                        float tt = t - 0.03f * (i + 1);
                        bool on = false; Vector2 gp = bodyMid;
                        if (tt >= 0.36f && tt < 0.46f) { gp = air.Lerp(kick1, EaseIn(Win(tt, 0.36f, 0.46f))); on = true; }
                        else if (tt >= 0.62f && tt < 0.85f) { gp = kick2.Lerp(bodyMid, EaseOut(Win(tt, 0.62f, 0.85f))); on = true; }
                        g.Texture = cur;
                        g.GlobalPosition = gp + toModel; g.GlobalScale = gscale; g.Modulate = new Color(1f, 0.9f, 0.6f, on ? 0.45f - 0.12f * i : 0f);
                    }
                    // the taunt aura and the flex shine
                    if (GodotObject.IsInstanceValid(aura)) { aura.GlobalPosition = bodyMid; aura.GlobalScale = new Vector2(2.4f, 4f) * (1f + 0.3f * Bump(t, 0f, 0.22f)); aura.Modulate = new Color(Gold.R, Gold.G, Gold.B, 0.55f * Bump(t, 0f, 0.22f)); }
                    Vector2 chestG = bodyMid + new Vector2(8f * side, -gogH * 0.18f);
                    if (GodotObject.IsInstanceValid(shine)) { shine.GlobalPosition = chestG; shine.GlobalScale = Vector2.One * Mathf.Lerp(0.6f, 2.4f, EaseOut(Win(t, 1.14f, 1.32f))); shine.Modulate = new Color(1f, 0.9f, 0.5f, 0.85f * Bump(t, 1.14f, 1.45f)); }
                    if (GodotObject.IsInstanceValid(glint)) { glint.GlobalPosition = chestG + new Vector2(20f * side, -12f); glint.Rotation = t * 3f; glint.Scale = Vector2.One * 1.4f * Bump(t, 1.16f, 1.40f); glint.Color = new Color(1f, 1f, 0.9f, Bump(t, 1.16f, 1.42f)); }
                    // warp streaks
                    for (int i = 0; i < streaks.Count; i++)
                    {
                        Polygon2D r = streaks[i];
                        if (!GodotObject.IsInstanceValid(r)) { continue; }
                        float k = (float)i / streaks.Count;
                        Vector2 off = new Vector2((Frac(k * 7.3f) - 0.5f) * 140f, (Frac(k * 3.1f) - 0.5f) * 100f);
                        float a1 = Bump(t, 0.20f, 0.32f), a2 = Bump(t, 0.28f, 0.40f);
                        Vector2 c = (a1 >= a2 ? bodyMid : air) + off;
                        r.Polygon = Streak(c + new Vector2(0, -120f), c + new Vector2(0, 120f), 8f);
                        r.Color = new Color(1f, 0.95f, 0.75f, 0.9f * Math.Max(a1, a2));
                    }
                    // ---- the two kicks
                    for (int i = 0; i < 2; i++)
                    {
                        float t0 = i == 0 ? 0.46f : 0.60f;
                        float grow = EaseOut(Win(t, t0 - 0.08f, t0 + 0.01f));
                        float fade = 1f - Win(t, t0 + 0.04f, t0 + 0.22f);
                        bool on = t >= t0 - 0.08f && t < t0 + 0.22f;
                        Vector2[] pts;
                        Vector2 starAt;
                        if (i == 0)
                        {
                            Vector2 from = air + new Vector2(40f * side, 20f);
                            Vector2 to = from.Lerp(head + new Vector2(-12f * side, 0), grow);
                            Vector2 dir = (to - from).Normalized();
                            Vector2 n = dir.Orthogonal();
                            pts = VegetaShapePool.Take(5);
                            pts[0] = from + n * 6f; pts[1] = to + n * 32f; pts[2] = to + dir * 20f; pts[3] = to - n * 32f; pts[4] = from - n * 6f;
                            starAt = head + new Vector2(-16f * side, 0);
                        }
                        else
                        {
                            pts = Crescent(chest + new Vector2(-20f * side, 190f), 250f, -2.5f, -0.65f, 52f, grow, side);
                            starAt = chest;
                        }
                        if (GodotObject.IsInstanceValid(edges[i])) { edges[i].Polygon = pts; edges[i].Color = new Color(Gold.R, Gold.G, Gold.B, on ? 0.9f * fade : 0f); }
                        if (GodotObject.IsInstanceValid(cores[i])) { cores[i].Polygon = Shrink(pts, 0.8f); cores[i].Color = new Color(1, 1, 1, on ? 0.95f * fade : 0f); }
                        float p2 = Win(t, t0, t0 + 0.18f);
                        if (GodotObject.IsInstanceValid(stars[i])) { stars[i].GlobalPosition = starAt; stars[i].GlobalScale = Vector2.One * Mathf.Lerp(0.8f, 3.2f + 1.6f * i, EaseOut(p2)); stars[i].Modulate = new Color(1, 1, 1, t < t0 ? 0f : 1f - p2); }
                        if (t >= t0 && !shook[i]) { shook[i] = true; NGame g1 = NGame.Instance; if (g1 != null) { g1.ScreenShake(i == 1 ? ShakeStrength.Strong : ShakeStrength.Weak, ShakeDuration.Short, 180f); } }
                    }
                    // ---- the enemy sent flying into a far-off mountain (a fading copy; the real one stays)
                    float fp = Win(t, 0.60f, 0.82f);
                    Vector2 fpos = body.Lerp(mountain, EaseOut(fp)) + new Vector2(0, -120f * Mathf.Sin(fp * Mathf.Pi));
                    bool flying = t >= 0.60f && t < 0.83f;
                    if (flyer != null && GodotObject.IsInstanceValid(flyer))
                    {
                        flyer.GlobalPosition = foeHome + (fpos - body); flyer.GlobalScale = foeScale * Mathf.Lerp(1f, 0.15f, EaseOut(fp)); flyer.Rotation = 0.6f * fp * side;
                        flyer.Modulate = new Color(1, 1, 1, flying ? 0.75f * (1f - 0.5f * fp) : 0f);
                    }
                    Vector2 away = (mountain - body).Normalized();
                    for (int i = 0; i < speed.Count; i++)
                    {
                        Polygon2D sl = speed[i];
                        if (!GodotObject.IsInstanceValid(sl)) { continue; }
                        float k = (float)i / speed.Count;
                        Vector2 off = new Vector2(0, (k - 0.5f) * 140f * Mathf.Lerp(1f, 0.3f, fp));
                        sl.Polygon = Streak(fpos + off - away * (240f + 120f * Frac(k * 5.3f)), fpos + off, 6f);
                        sl.Color = new Color(1, 1, 1, flying ? 0.8f * (1f - fp * 0.6f) : 0f);
                    }
                    float cp = Win(t, 0.82f, 1.20f);
                    if (GodotObject.IsInstanceValid(crash)) { crash.GlobalPosition = mountain; crash.GlobalScale = new Vector2(2.8f, 2f) * Mathf.Lerp(0.2f, 1.3f, EaseOut(cp)); crash.Modulate = new Color(0.7f, 0.6f, 0.5f, t < 0.82f ? 0f : 0.85f * (1f - cp)); }
                    for (int i = 0; i < bits.Count; i++)
                    {
                        Sprite2D b = bits[i];
                        if (!GodotObject.IsInstanceValid(b)) { continue; }
                        float k = (float)i / bits.Count;
                        float u = Math.Max(t - 0.82f, 0f);
                        b.GlobalPosition = mountain + new Vector2((k - 0.5f) * 320f * u, (-280f - 120f * Frac(k * 3.7f)) * u + 1000f * u * u);
                        b.GlobalScale = Vector2.One * 0.16f;
                        b.Modulate = new Color(0.35f, 0.28f, 0.22f, t < 0.82f || u > 0.45f ? 0f : 0.9f);
                    }
                    if (t >= 0.82f && !shook[2]) { shook[2] = true; NGame g3 = NGame.Instance; if (g3 != null) { g3.ScreenShake(ShakeStrength.Weak, ShakeDuration.Short, 180f); } }
                }), 0f, Length, Length);
                tw.TweenCallback(Callable.From(new Action(delegate
                {
                    if (GodotObject.IsInstanceValid(model)) { ShowSprite(model); }
                    foreach (Node2D n in all) { if (GodotObject.IsInstanceValid(n)) { n.QueueFreeSafely(); } }
                })));
            }
            catch (Exception ex)
            {
                GD.PrintErr("[Vegeta] Keep Up fx skipped: " + ex.Message);
            }
        }
    }
}
