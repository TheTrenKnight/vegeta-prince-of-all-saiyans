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
    public class VegetaGogetaPunisherShield : VegetaGogetaCard
    {
        public const string CardId = "VEGETAMOD-VEGETA_GOGETA_PUNISHER_SHIELD";
        private const float Length = 1.5f;
        private const float KickHit = 0.90f;
        private const float NoAttackShift = 0.30f;
        private static readonly Color Teal = new Color(0.15f, 0.85f, 0.8f);
        private static readonly Color Ki = new Color(1f, 0.88f, 0.2f);
        private static Texture2D s_radial;

        protected override IEnumerable<DynamicVar> CanonicalVars
        {
            get { return new DynamicVar[] { new BlockVar(10m, ValueProp.Move), new DamageVar(8m, ValueProp.Move), new PowerVar<ReflectPower>(1m) }; }
        }

        // 1 Ki on top of the 2 Energy
        public override int CanonicalStarCost { get { return 1; } }

        public VegetaGogetaPunisherShield()
            : base(2, CardType.Attack, TargetType.AnyEnemy)
        {
        }

        protected override void OnUpgrade()
        {
        }

        protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
        {
            Creature me = Owner == null ? null : Owner.Creature;
            Creature foe = cardPlay.Target;
            if (me == null) { return; }
            bool attacking = foe != null && foe.Monster != null && foe.Monster.IntendsToAttack;
            float shift = attacking ? 0f : NoAttackShift;
            if (foe != null) { VegetaFormVisuals.RefreshFacingToTarget(me, foe); Play(me, foe, attacking); }
            await Wait(0.15f);
            await CommonActions.CardBlock(this, cardPlay);
            await VegetaPowerCmd.Apply<ReflectPower>(choiceContext, me, DynamicVars["ReflectPower"].BaseValue, me, this);
            float now = 0.15f;
            if (foe != null && foe.IsAlive)
            {
                await Wait(KickHit - shift - now); now = KickHit - shift;
                await CommonActions.CardAttack(this, cardPlay, 1, null, null, null).Execute(choiceContext);
            }
            await Wait(Math.Max(0f, Length - shift - now));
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

        // a thin pointed streak between two points
        private static Vector2[] Streak(Vector2 a, Vector2 b, float width)
        {
            Vector2 n = (b - a).Normalized().Orthogonal() * width / 2f;
            Vector2 m = (a + b) / 2f;
            Vector2[] pts = VegetaShapePool.Take(4);
            pts[0] = a; pts[1] = m + n; pts[2] = b; pts[3] = m - n;
            return pts;
        }

        // ------------------------------------------------------------ the animation
        private static void Play(Creature me, Creature foe, bool attacking)
        {
            try
            {
                NCombatRoom room = NCombatRoom.Instance;
                NCreature meNode = room == null ? null : room.GetCreatureNode(me);
                NCreature foeNode = room == null ? null : room.GetCreatureNode(foe);
                Sprite2D model = meNode == null || meNode.Visuals == null ? null : meNode.Visuals.GetNodeOrNull<Sprite2D>(new NodePath("StaticModel"));
                Node layer = room == null ? null : room.CombatVfxContainer;
                if (model == null || model.Texture == null || foeNode == null || layer == null) { return; }
                Sprite2D foeModel = foeNode.Visuals == null ? null : foeNode.Visuals.GetNodeOrNull<Sprite2D>(new NodePath("StaticModel"));
                Vector2 home = model.GlobalPosition;
                Vector2 gscale = model.GlobalScale;
                Vector2 bodyMid = model.ToGlobal(model.GetRect().GetCenter());
                Vector2 body = foeNode.VfxSpawnPosition;
                float side = body.X >= home.X ? 1f : -1f;
                float foeH = 300f;
                if (foeModel != null && foeModel.Texture != null) { foeH = foeModel.GetRect().Size.Y * Mathf.Abs(foeModel.GlobalScale.Y); }
                Vector2 chest = body + new Vector2(0, -foeH * 0.12f);
                float floorY = body.Y + foeH * 0.42f;
                Vector2 shieldC = bodyMid + new Vector2(-40f * side, -12f);
                Vector2 hitPt = bodyMid + new Vector2(124f * side, -20f);
                Vector2 hand = body + new Vector2(-110f * side, -50f);
                Vector2 behind = body + new Vector2(180f * side, -220f) - (bodyMid - home);
                Vector2 land = body + new Vector2(120f * side, -140f) - (bodyMid - home);
                Vector2 kickC = body + new Vector2(120f * side, -140f);
                float shift = attacking ? 0f : NoAttackShift;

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
                List<Sprite2D> dust = new List<Sprite2D>(), debris = new List<Sprite2D>();
                for (int i = 0; i < 6; i++) { dust.Add((Sprite2D)add(glow(new Color(0.62f, 0.55f, 0.48f, 0), false), 28)); }
                for (int i = 0; i < 8; i++) { debris.Add((Sprite2D)add(glow(new Color(0.3f, 0.24f, 0.2f, 0), false), 28)); }
                Texture2D standTex = model.Texture;
                Texture2D[] block = BlockPictures(me);
                bool baseFlip = model.FlipH;
                Sprite2D actor = new Sprite2D(); actor.Texture = model.Texture; actor.FlipH = model.FlipH; actor.Offset = model.Offset; actor.Centered = model.Centered;
                add(actor, 30);
                Polygon2D barrierEdge = (Polygon2D)add(poly(new Color(Teal.R, Teal.G, Teal.B, 0), false), 31);
                Polygon2D barrierCore = (Polygon2D)add(poly(new Color(1, 1, 1, 0), true), 32);
                List<Polygon2D> slashes = new List<Polygon2D>();
                for (int i = 0; i < 3; i++) { slashes.Add((Polygon2D)add(poly(new Color(0.8f, 1f, 0.95f, 0), true), 33)); }
                List<Sprite2D> trail = new List<Sprite2D>();
                for (int i = 0; i < 4; i++) { trail.Add((Sprite2D)add(glow(new Color(Ki.R, Ki.G, Ki.B, 0), true), 34)); }
                Sprite2D ball = (Sprite2D)add(glow(new Color(Ki.R, Ki.G, Ki.B, 0), false), 35);
                Sprite2D flash = (Sprite2D)add(glow(new Color(0.8f, 1f, 1f, 0), true), 36);
                Sprite2D burst = (Sprite2D)add(glow(new Color(Ki.R, Ki.G, Ki.B, 0), false), 36);
                List<Polygon2D> streaks = new List<Polygon2D>();
                for (int i = 0; i < 10; i++) { streaks.Add((Polygon2D)add(poly(new Color(1f, 0.95f, 0.75f, 0), true), 37)); }
                Polygon2D kickEdge = (Polygon2D)add(poly(new Color(Teal.R, Teal.G, Teal.B, 0), false), 38);
                Polygon2D kickCore = (Polygon2D)add(poly(new Color(1, 1, 1, 0), false), 39);
                Sprite2D kickStar = (Sprite2D)add(glow(new Color(1, 1, 1, 0), true), 40);
                HideSprite(model, all);

                bool shookBurst = false, shookKick = false;
                Tween tw = layer.CreateTween();
                tw.TweenMethod(Callable.From<float>(delegate (float t)
                {
                    float tk = t + shift;   // the teleport / kick / fade part of the timeline
                    // ---- Gogeta: here -> vanish -> behind the enemy (facing it) -> kick -> vanish -> home
                    Vector2 pos = home;
                    float face = 1f, sx = 1f, sy = 1f, bright = 0f, alpha = 1f;
                    pos += new Vector2(20f * side, 0) * Bump(t, 0.02f, 0.30f);
                    if (tk >= 0.62f && tk < 0.70f) { float u = Win(tk, 0.62f, 0.70f); sx = Mathf.Lerp(1f, 0.03f, u * u); sy = 1f + 0.15f * u; bright = u; }
                    else if (tk >= 0.70f && tk < 0.72f) { alpha = 0f; }
                    else if (tk >= 0.72f && tk < 1.00f)
                    {
                        face = -1f;
                        pos = behind.Lerp(land, EaseOut(Win(tk, 0.78f, 0.88f)));
                        if (tk < 0.78f) { float u = Win(tk, 0.72f, 0.78f); sx = Mathf.Lerp(0.03f, 1f, EaseOut(u)); sy = 1.15f - 0.15f * u; bright = 1f - u; }
                    }
                    else if (tk >= 1.00f && tk < 1.08f) { face = -1f; pos = land; float u = Win(tk, 1.00f, 1.08f); sx = Mathf.Lerp(1f, 0.03f, u * u); bright = u; }
                    else if (tk >= 1.08f && tk < 1.15f) { alpha = 0f; }
                    else if (tk >= 1.15f && tk < 1.23f) { float u = Win(tk, 1.15f, 1.23f); sx = Mathf.Lerp(0.03f, 1f, EaseOut(u)); bright = 1f - u; }
                    if (GodotObject.IsInstanceValid(actor))
                    {
                        // his block: fists up 0.02, arms crossing 0.06, arms crossed 0.10 while the barrier holds, guard 0.06 s
                        // before the blink, then standing for the blink and the kick
                        if (block != null)
                        {
                            float blink = 0.62f - shift;
                            int bi = t < 0.02f ? -1 : t < 0.06f ? 0 : t < 0.10f ? 1 : t < blink - 0.06f ? 2 : t < blink ? 3 : -1;
                            actor.Texture = bi < 0 ? standTex : block[bi];
                        }
                        actor.FlipH = face < 0f ? !baseFlip : baseFlip; actor.Rotation = 0f;
                        actor.GlobalPosition = pos; actor.GlobalScale = new Vector2(gscale.X * sx, gscale.Y * sy);
                        actor.Modulate = new Color(1f + 1.5f * bright, 1f + 1.4f * bright, 1f + 1f * bright, alpha);
                    }
                    for (int i = 0; i < streaks.Count; i++)
                    {
                        Polygon2D r = streaks[i];
                        if (!GodotObject.IsInstanceValid(r)) { continue; }
                        float k = (float)i / streaks.Count;
                        Vector2 off = new Vector2((Frac(k * 7.3f) - 0.5f) * 140f, (Frac(k * 3.1f) - 0.5f) * 100f);
                        float a1 = Bump(tk, 0.62f, 0.74f), a2 = Bump(tk, 0.70f, 0.82f), a3 = Bump(tk, 1.00f, 1.12f), a4 = Bump(tk, 1.13f, 1.25f);
                        float best = Math.Max(Math.Max(a1, a2), Math.Max(a3, a4));
                        Vector2 c = bodyMid;
                        if (best == a2) { c = behind + (bodyMid - home); }
                        else if (best == a3) { c = land + (bodyMid - home); }
                        c += off;
                        float half = 100f + 60f * Frac(k * 5.7f);
                        r.Polygon = Streak(c + new Vector2(0, -half), c + new Vector2(0, half), 8f);
                        r.Color = new Color(1f, 0.95f, 0.75f, 0.9f * best);
                    }
                    // ---- the barrier: sliced open by the arm swipe, shimmers, fades
                    float grow = EaseOut(Win(t, 0.05f, 0.20f));
                    float fade = 1f - Win(tk, 0.52f, 0.70f);
                    float shimmer = 0.85f + 0.15f * Mathf.Sin(t * 55f);
                    bool on = t >= 0.05f && tk < 0.70f;
                    Vector2[] arc = Crescent(shieldC, 184f, -1.25f, 1.25f, 52f, grow, side);
                    if (GodotObject.IsInstanceValid(barrierEdge)) { barrierEdge.Polygon = arc; barrierEdge.Color = new Color(Teal.R, Teal.G, Teal.B, on ? 0.75f * shimmer * fade : 0f); }
                    if (GodotObject.IsInstanceValid(barrierCore)) { barrierCore.Polygon = Shrink(arc, 0.7f); barrierCore.Color = new Color(1, 1, 1, on ? 0.45f * shimmer * fade : 0f); }
                    for (int i = 0; i < slashes.Count; i++)
                    {
                        Polygon2D s = slashes[i];
                        if (!GodotObject.IsInstanceValid(s)) { continue; }
                        float k = (float)i / slashes.Count;
                        float ang = Mathf.Lerp(-0.9f, 0.9f, k);
                        Vector2 d = new Vector2(Mathf.Cos(ang) * side, Mathf.Sin(ang));
                        Vector2 dn = new Vector2(Mathf.Cos(ang + 1.57f) * side, Mathf.Sin(ang + 1.57f));
                        Vector2 p0 = shieldC + d * 140f;
                        Vector2 p1 = p0 + dn * 140f * Math.Max(EaseOut(Win(t, 0.06f + 0.03f * i, 0.20f + 0.03f * i)), 0.02f);
                        s.Polygon = Streak(p0, p1, 10f);
                        s.Color = new Color(0.8f, 1f, 0.95f, 0.9f * Bump(t, 0.06f + 0.03f * i, 0.30f + 0.03f * i));
                    }
                    // ---- (only against an attack) the enemy's ki blast hits the barrier and the same ball flies back into it
                    if (attacking)
                    {
                        Func<float, Vector2> ballAt = delegate (float tt) { return tt < 0.39f ? hand.Lerp(hitPt, Win(tt, 0.20f, 0.38f)) : hitPt.Lerp(chest, Win(tt, 0.40f, 0.52f)); };
                        bool kiOn = (t >= 0.20f && t < 0.38f) || (t >= 0.40f && t < 0.52f);
                        if (GodotObject.IsInstanceValid(ball)) { ball.GlobalPosition = ballAt(t); ball.GlobalScale = Vector2.One * 1.1f; ball.Modulate = new Color(Ki.R, Ki.G, Ki.B, kiOn ? 1f : 0f); }
                        for (int i = 0; i < trail.Count; i++)
                        {
                            Sprite2D tr = trail[i];
                            if (!GodotObject.IsInstanceValid(tr)) { continue; }
                            float tt = t - 0.02f * (i + 1);
                            bool trOn = kiOn && ((tt > 0.20f && tt < 0.38f) || (tt > 0.40f && tt < 0.52f));
                            tr.GlobalPosition = ballAt(tt); tr.GlobalScale = Vector2.One * (0.84f - 0.14f * i);
                            tr.Modulate = new Color(Ki.R, Ki.G, Ki.B, trOn ? 0.6f - 0.12f * i : 0f);
                        }
                        float fl = Win(t, 0.37f, 0.50f);
                        if (GodotObject.IsInstanceValid(flash)) { flash.GlobalPosition = hitPt; flash.GlobalScale = Vector2.One * Mathf.Lerp(1.2f, 4f, EaseOut(fl)); flash.Modulate = new Color(0.8f, 1f, 1f, t < 0.37f ? 0f : 0.95f * (1f - fl)); }
                        float hb = Win(t, 0.52f, 0.74f);
                        if (GodotObject.IsInstanceValid(burst)) { burst.GlobalPosition = chest; burst.GlobalScale = Vector2.One * Mathf.Lerp(1.6f, 6f, EaseOut(hb)); burst.Modulate = new Color(Ki.R, Ki.G, Ki.B, t < 0.52f ? 0f : 0.9f * (1f - hb)); }
                        if (t >= 0.52f && !shookBurst) { shookBurst = true; NGame g1 = NGame.Instance; if (g1 != null) { g1.ScreenShake(ShakeStrength.Weak, ShakeDuration.Short, 180f); } }
                    }
                    // ---- the downward kick from behind, at a high angle
                    float kg = EaseOut(Win(tk, 0.80f, 0.88f));
                    bool kOn = tk >= 0.80f && tk < 1.06f;
                    float kFade = 1f - Win(tk, 0.90f, 1.06f);
                    Vector2[] karc = Crescent(kickC, 240f, -1.3f, -3.9f, 68f, kg, side);
                    if (GodotObject.IsInstanceValid(kickEdge)) { kickEdge.Polygon = karc; kickEdge.Color = new Color(Teal.R, Teal.G, Teal.B, kOn ? 0.9f * kFade : 0f); }
                    if (GodotObject.IsInstanceValid(kickCore)) { kickCore.Polygon = Shrink(karc, 0.8f); kickCore.Color = new Color(1, 1, 1, kOn ? 0.95f * kFade : 0f); }
                    float ks = Win(tk, KickHit, KickHit + 0.18f);
                    if (GodotObject.IsInstanceValid(kickStar)) { kickStar.GlobalPosition = body + new Vector2(0, -foeH * 0.25f); kickStar.GlobalScale = Vector2.One * Mathf.Lerp(0.8f, 4f, EaseOut(ks)); kickStar.Modulate = new Color(1, 1, 1, tk < KickHit ? 0f : 1f - ks); }
                    if (tk >= KickHit && !shookKick) { shookKick = true; NGame g2 = NGame.Instance; if (g2 != null) { g2.ScreenShake(ShakeStrength.Strong, ShakeDuration.Short, 180f); } }
                    // ---- dust and debris on the floor
                    Vector2 floorPt = new Vector2(body.X, floorY);
                    for (int i = 0; i < dust.Count; i++)
                    {
                        Sprite2D d = dust[i];
                        if (!GodotObject.IsInstanceValid(d)) { continue; }
                        float k = (float)i / dust.Count;
                        float p3 = Win(tk, KickHit, KickHit + 0.58f);
                        d.GlobalPosition = floorPt + new Vector2((k - 0.5f) * 440f * EaseOut(p3), -40f * EaseOut(p3));
                        d.GlobalScale = new Vector2(2.8f, 1.6f) * (0.5f + 1.2f * EaseOut(p3));
                        d.Modulate = new Color(0.62f, 0.55f, 0.48f, tk < KickHit ? 0f : 0.7f * (1f - p3));
                    }
                    for (int i = 0; i < debris.Count; i++)
                    {
                        Sprite2D r = debris[i];
                        if (!GodotObject.IsInstanceValid(r)) { continue; }
                        float k = (float)i / debris.Count;
                        float u = Math.Max(tk - KickHit, 0f);
                        Vector2 at = floorPt + new Vector2((k - 0.5f) * 840f * u, (-520f - 240f * Frac(k * 3.7f)) * u + 1800f * u * u);
                        r.GlobalPosition = at; r.GlobalScale = Vector2.One * 0.28f;
                        r.Modulate = new Color(0.3f, 0.24f, 0.2f, tk < KickHit || at.Y > floorPt.Y + 20f ? 0f : 0.95f);
                    }
                }), 0f, Length - shift, Length - shift);
                tw.TweenCallback(Callable.From(new Action(delegate
                {
                    if (GodotObject.IsInstanceValid(model)) { ShowSprite(model); }
                    foreach (Node2D n in all) { if (GodotObject.IsInstanceValid(n)) { n.QueueFreeSafely(); } }
                })));
            }
            catch (Exception ex)
            {
                GD.PrintErr("[Vegeta] Punisher Shield fx skipped: " + ex.Message);
            }
        }
    }
}
