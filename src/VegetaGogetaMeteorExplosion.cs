using System;
using VegetaMod.VegetaCode.Compatibility;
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
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Vfx.Utilities;
using MegaCrit.Sts2.Core.ValueProps;
using VegetaMod.VegetaCode.Characters;
using VegetaMod.VegetaCode.Powers;
using VegetaMod.VegetaCode.Cards.Ancient;
using VegetaMod.VegetaCode.Presentation;

namespace VegetaMod.VegetaCode.Cards.Token
{
    // Poses: guard as the aura flares, a dash in, jab / coil / jab / coil / jab, the upward kick, a hop back, then arms crossed 1.05
    // s, fists up 1.15, hands open 1.25, both arms to the sky 1.35-1.95 through the pillar and the detonation; recovery, a hop and
    // landing home.
    public class VegetaGogetaMeteorExplosion : VegetaGogetaCard
    {
        public const string CardId = "VEGETAMOD-VEGETA_GOGETA_METEOR_EXPLOSION";
        // its own poses, vegeta_combat_model_frame_<prefix>me_<name>.png; it also borrows Rising Vortex's kickup / land and Keep
        // Up's jump
        internal static readonly string[] OwnPoseNames = { "dash", "cross", "fists", "open", "reach" };
        private const float Length = 2.8f;
        private const float Boom = 1.88f;
        private static readonly Color Blue = new Color(0.3f, 0.6f, 1f);
        private static readonly Color Pale = new Color(0.8f, 0.92f, 1f);
        private static readonly Color Gold = new Color(1f, 0.9f, 0.5f);
        private static Texture2D s_radial, s_ring, s_spark;

        public override int CanonicalStarCost { get { return 3; } }

        public override IEnumerable<CardKeyword> CanonicalKeywords { get { return new CardKeyword[] { CardKeyword.Retain }; } }

        protected override bool IsPlayable
        {
            get
            {
                Creature me = Owner == null ? null : Owner.Creature;
                return base.IsPlayable && (me == null || me.HasPower<VegetaGogetaBluePower>());
            }
        }

        protected override IEnumerable<DynamicVar> CanonicalVars
        {
            get { return new DynamicVar[] { new DamageVar(5m, ValueProp.Move), new DynamicVar("Repeat", 3m), new DamageVar("AllDamage", 30m, ValueProp.Move) }; }
        }

        public VegetaGogetaMeteorExplosion()
            : base(3, CardType.Attack, TargetType.AnyEnemy)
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
            float now = 0f;
            for (int i = 0; i < 3; i++)
            {
                float hit = 0.45f + 0.10f * i;
                await Wait(hit - now); now = hit;
                if (foe.IsDead) { break; }
                await CommonActions.CardAttack(this, cardPlay, 1, null, null, null).Execute(choiceContext);
            }
            await Wait(Boom - now); now = Boom;
            if (CombatState != null) { await DamageCmd.Attack(DynamicVars["AllDamage"].BaseValue).FromVegetaCard(this, cardPlay).TargetingAllOpponents(CombatState).Execute(choiceContext); }
            await Wait(Math.Max(0f, Length - now));
        }

        private static Task Wait(float secs) { return Cmd.CustomScaledWait(secs, secs, false, default(CancellationToken)); }

        // ------------------------------------------------------------ textures and helpers
        private static Gradient Ramp(Color start, Color end)
        {
            Gradient g = new Gradient();
            g.SetColor(0, start); g.SetOffset(0, 0f);
            g.SetColor(1, end); g.SetOffset(1, 1f);
            return g;
        }

        private static Texture2D MakeTex(Gradient g, bool radial, Vector2 from, Vector2 to, int size)
        {
            GradientTexture2D t = new GradientTexture2D();
            t.Gradient = g; t.Fill = radial ? GradientTexture2D.FillEnum.Radial : GradientTexture2D.FillEnum.Linear;
            t.FillFrom = from; t.FillTo = to; t.Width = size; t.Height = size;
            return t;
        }

        private static Texture2D Radial()
        {
            if (s_radial != null) { return s_radial; }
            Gradient g = Ramp(new Color(1, 1, 1, 1), new Color(1, 1, 1, 0)); g.AddPoint(0.45f, new Color(1, 1, 1, 0.55f));
            s_radial = MakeTex(g, true, new Vector2(0.5f, 0.5f), new Vector2(1f, 0.5f), 128);
            return s_radial;
        }

        private static Texture2D RingTex()
        {
            if (s_ring != null) { return s_ring; }
            Gradient g = Ramp(new Color(1, 1, 1, 0), new Color(1, 1, 1, 0)); g.AddPoint(0.62f, new Color(1, 1, 1, 0)); g.AddPoint(0.8f, new Color(1, 1, 1, 1));
            s_ring = MakeTex(g, true, new Vector2(0.5f, 0.5f), new Vector2(1f, 0.5f), 256);
            return s_ring;
        }

        private static Texture2D Spark()
        {
            if (s_spark != null) { return s_spark; }
            Gradient g = Ramp(new Color(1, 1, 1, 0), new Color(1, 1, 1, 0)); g.AddPoint(0.5f, new Color(1, 1, 1, 1));
            s_spark = MakeTex(g, false, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), 64);
            return s_spark;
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
        private static float Hash2(float a, float b) { float v = Mathf.Sin(a * 12.9898f + b * 78.233f) * 43758.5453f; return v - Mathf.Floor(v); }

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

        private static Vector2[] Quad(Vector2 a, Vector2 b, Vector2 c, Vector2 d)
        {
            Vector2[] q = VegetaShapePool.Take(4);
            q[0] = a; q[1] = b; q[2] = c; q[3] = d;
            return q;
        }

        // which picture shows at t (index into the Play's poses list: guard, dash, wind-up, jab, coil, kick-up, jump, arms crossed,
        // fists up, hands open, arms to the sky, recovery, landing), or -1 for his standing sprite
        private static int PoseAt(float t)
        {
            if (t < 0.25f) { return 0; }
            if (t < 0.40f) { return 1; }
            if (t < 0.45f) { return 2; }
            if (t < 0.50f) { return 3; }
            if (t < 0.55f) { return 4; }
            if (t < 0.60f) { return 3; }
            if (t < 0.65f) { return 4; }
            if (t < 0.72f) { return 3; }
            if (t < 0.85f) { return 5; }
            if (t < 1.05f) { return 6; }
            if (t < 1.15f) { return 7; }
            if (t < 1.25f) { return 8; }
            if (t < 1.35f) { return 9; }
            if (t < 1.95f) { return 10; }
            if (t < 2.30f) { return 11; }
            if (t < 2.45f) { return 6; }
            if (t < 2.58f) { return 12; }
            return -1;
        }

        // a sprite shows <tex>, its bottom edge where a 2048 picture's would be
        private static void Show(Sprite2D s, Texture2D tex, Vector2 baseOffset)
        {
            if (tex == null || !GodotObject.IsInstanceValid(s)) { return; }
            s.Texture = tex;
            s.Offset = baseOffset + new Vector2(0f, -(tex.GetHeight() - 2048f) / 2f);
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
                VegetaKiSfx.Play(me, VegetaKiSfx.GogetaMeteorExplosion);
                Sprite2D foeModel = foeNode.Visuals == null ? null : foeNode.Visuals.GetNodeOrNull<Sprite2D>(new NodePath("StaticModel"));
                Vector2 home = model.GlobalPosition;
                Vector2 gscale = model.GlobalScale;
                Vector2 mid = model.ToGlobal(model.GetRect().GetCenter());
                Vector2 toModel = home - mid;
                Vector2 body = foeNode.VfxSpawnPosition;
                float side = body.X >= home.X ? 1f : -1f;
                float foeH = 300f;
                if (foeModel != null && foeModel.Texture != null) { foeH = foeModel.GetRect().Size.Y * Mathf.Abs(foeModel.GlobalScale.Y); }
                Vector2 head = body + new Vector2(0, -foeH * 0.36f);
                Vector2 chest = body + new Vector2(0, -foeH * 0.12f);
                float floorY = body.Y + foeH * 0.42f;
                Vector2 close = body + new Vector2(-190f * side, -20f);
                Vector2 hover = body + new Vector2(-420f * side, -140f);
                float topY = floorY - 1400f;
                try { Rect2 vr = layer.GetViewport().GetVisibleRect(); topY = vr.Position.Y - 80f; } catch (Exception __caught1) { VegetaMod.VegetaCode.Characters.VegetaLog.Caught(__caught1, "VegetaGogetaMeteorExplosion"); }

                List<Node2D> all = new List<Node2D>();
                Func<Node2D, int, Node2D> put = delegate (Node2D n, int z) { n.ZIndex = z; layer.AddChildSafely(n); all.Add(n); return n; };
                Func<Texture2D, bool, Color, int, Sprite2D> add = delegate (Texture2D tex, bool additive, Color c, int z)
                {
                    Sprite2D s = new Sprite2D(); s.Texture = tex; s.Modulate = c; if (additive) { s.Material = Additive(); }
                    return (Sprite2D)put(s, z);
                };
                Func<Color, bool, int, Polygon2D> poly = delegate (Color c, bool additive, int z)
                {
                    Polygon2D p = new Polygon2D(); p.Color = c; if (additive) { p.Material = Additive(); }
                    return (Polygon2D)put(p, z);
                };
                Func<Color, int, Sprite2D> copy = delegate (Color c, int z)
                {
                    Sprite2D s = new Sprite2D(); s.Texture = model.Texture; s.FlipH = model.FlipH; s.Offset = model.Offset; s.Centered = model.Centered; s.Modulate = c;
                    return (Sprite2D)put(s, z);
                };
                // back to front: dust, the pillar's glow and body (behind the enemy's light), crater, inner glow, pillar core / edges /
                // streaks, rising rocks, Gogeta's aura and copies, impacts, sparks, the detonation, debris, the flash
                List<Sprite2D> dust = new List<Sprite2D>();
                for (int i = 0; i < 8; i++) { dust.Add(add(Radial(), false, new Color(0.62f, 0.55f, 0.48f, 0), 26)); }
                Sprite2D pillarGlow = add(Radial(), true, new Color(Blue.R, Blue.G, Blue.B, 0), 27);
                Polygon2D pillarBody = poly(new Color(0.25f, 0.55f, 1f, 0), false, 27);
                Sprite2D crater = add(Radial(), true, new Color(0.5f, 0.75f, 1f, 0), 28);
                Sprite2D inner = add(Radial(), true, new Color(Pale.R, Pale.G, Pale.B, 0), 28);
                Polygon2D pillarCore = poly(new Color(0.85f, 0.95f, 1f, 0), true, 28);
                Polygon2D[] pillarEdges = new Polygon2D[2];
                for (int i = 0; i < 2; i++) { pillarEdges[i] = poly(new Color(Gold.R, Gold.G, Gold.B, 0), true, 28); }
                List<Polygon2D> pStreaks = new List<Polygon2D>();
                for (int i = 0; i < 12; i++) { pStreaks.Add(poly(new Color(0.9f, 0.97f, 1f, 0), true, 28)); }
                List<Sprite2D> rising = new List<Sprite2D>();
                for (int i = 0; i < 22; i++) { rising.Add(add(Radial(), false, new Color(0.3f, 0.24f, 0.19f, 0), 28)); }
                Sprite2D aura = add(Radial(), true, new Color(Blue.R, Blue.G, Blue.B, 0), 29);
                List<Sprite2D> ghosts = new List<Sprite2D>();
                for (int i = 0; i < 3; i++) { ghosts.Add(copy(new Color(0.7f, 0.85f, 1f, 0), 29)); }
                Sprite2D actor = copy(Colors.White, 30);
                Texture2D standTex = model.Texture;
                Vector2 baseOffset = model.Offset;
                Texture2D[] punch = PunchPictures(me);
                Texture2D[] rv = MovePictures(me, "rv", new string[] { "kickup", "land" });
                Texture2D[] ku = MovePictures(me, "keepup", new string[] { "jump" });
                Texture2D[] mp = MovePictures(me, "me", OwnPoseNames);
                Texture2D[] poses = punch == null || rv == null || ku == null || mp == null ? null : new Texture2D[]
                {
                    punch[0], mp[0], punch[1], punch[3], punch[2], rv[0], ku[0], mp[1], mp[2], mp[3], mp[4], punch[4], rv[1]
                };
                List<Sprite2D> stars = new List<Sprite2D>();
                for (int i = 0; i < 4; i++) { stars.Add(add(Radial(), true, new Color(Pale.R, Pale.G, Pale.B, 0), 31)); }
                Polygon2D kickEdge = poly(new Color(Blue.R, Blue.G, Blue.B, 0), false, 31);
                Polygon2D kickCore = poly(new Color(1, 1, 1, 0), false, 32);
                List<Sprite2D> sparks = new List<Sprite2D>();
                for (int i = 0; i < 10; i++) { sparks.Add(add(Spark(), true, new Color(Pale.R, Pale.G, Pale.B, 0), 32)); }
                Sprite2D dome = add(Radial(), false, new Color(0.15f, 0.45f, 1f, 0), 33);
                Sprite2D domeCore = add(Radial(), true, new Color(1, 1, 1, 0), 34);
                Sprite2D shock = add(RingTex(), true, new Color(Pale.R, Pale.G, Pale.B, 0), 34);
                List<Sprite2D> debris = new List<Sprite2D>();
                for (int i = 0; i < 14; i++) { debris.Add(add(Radial(), false, new Color(0.32f, 0.26f, 0.2f, 0), 35)); }
                Sprite2D flash = add(Radial(), true, new Color(0.55f, 0.75f, 1f, 0), 36);
                HideSprite(model, all);

                bool[] shook = new bool[7];
                float[] lastRumble = new float[] { 0f };
                Tween tw = layer.CreateTween();
                tw.TweenMethod(Callable.From<float>(delegate (float t)
                {
                    float gone = 1f - Win(t, 2.45f, 2.75f);
                    NGame game = NGame.Instance;
                    // ---- Gogeta (sprite centres; toModel turns them into the model's own position)
                    Vector2 pos = mid;
                    if (t >= 0.25f && t < 0.85f) { pos = mid.Lerp(close, EaseOut(Win(t, 0.25f, 0.40f))); }
                    if (t >= 0.45f && t < 0.70f) { pos += new Vector2(24f * side, 0) * (Bump(t, 0.43f, 0.50f) + Bump(t, 0.53f, 0.60f) + Bump(t, 0.63f, 0.70f)); }
                    if (t >= 0.72f && t < 0.85f) { pos += new Vector2(12f * side, -52f) * Bump(t, 0.72f, 0.85f); }
                    if (t >= 0.85f && t < 2.30f) { pos = close.Lerp(hover, EaseOut(Win(t, 0.85f, 1.05f))); }
                    if (t >= 2.30f) { pos = hover.Lerp(mid, EaseOut(Win(t, 2.30f, 2.55f))); }
                    float swell = Bump(t, 1.05f, 1.55f);
                    if (poses != null) { Show(actor, PoseAt(t) < 0 ? standTex : poses[PoseAt(t)], baseOffset); }
                    if (GodotObject.IsInstanceValid(actor)) { actor.GlobalPosition = pos + toModel; actor.GlobalScale = new Vector2(gscale.X * (1f + 0.06f * swell), gscale.Y * (1f + 0.04f * swell)); }
                    for (int i = 0; i < ghosts.Count; i++)
                    {
                        Sprite2D g = ghosts[i];
                        if (!GodotObject.IsInstanceValid(g)) { continue; }
                        float tt = t - 0.035f * (i + 1);
                        bool on = false; Vector2 gp = mid;
                        if (tt >= 0.25f && tt < 0.40f) { gp = mid.Lerp(close, EaseOut(Win(tt, 0.25f, 0.40f))); on = true; }
                        else if (tt >= 2.30f && tt < 2.55f) { gp = hover.Lerp(mid, EaseOut(Win(tt, 2.30f, 2.55f))); on = true; }
                        if (poses != null) { Show(g, PoseAt(tt) < 0 ? standTex : poses[PoseAt(tt)], baseOffset); }
                        g.GlobalPosition = gp + toModel; g.GlobalScale = gscale; g.Modulate = new Color(0.7f, 0.85f, 1f, on ? 0.45f - 0.12f * i : 0f);
                    }
                    float ap = Bump(t, 0f, 0.30f) + 1.2f * Bump(t, 1.02f, 1.70f);
                    if (GodotObject.IsInstanceValid(aura)) { aura.GlobalPosition = pos; aura.GlobalScale = new Vector2(2.6f, 4.2f) * (1f + 0.25f * ap + 0.05f * Mathf.Sin(t * 30f)); aura.Modulate = new Color(Blue.R, Blue.G, Blue.B, 0.55f * Math.Min(ap, 1f)); }
                    if (t >= 0.05f && !shook[0]) { shook[0] = true; if (game != null) { game.ScreenShake(ShakeStrength.Weak, ShakeDuration.Short, 180f); } }
                    // ---- three punches + the upward kick
                    for (int i = 0; i < 4; i++)
                    {
                        float t0 = i < 3 ? 0.45f + 0.10f * i : 0.80f;
                        float p2 = Win(t, t0, t0 + 0.16f);
                        Sprite2D st = stars[i];
                        if (GodotObject.IsInstanceValid(st))
                        {
                            st.GlobalPosition = i < 3 ? chest + new Vector2(-28f * side, -16f + 20f * i) : head;
                            st.GlobalScale = Vector2.One * Mathf.Lerp(0.6f, i == 2 ? 4.8f : 2.2f + 0.6f * i, EaseOut(p2));
                            st.Modulate = new Color(Pale.R, Pale.G, Pale.B, t < t0 ? 0f : 1f - p2);
                        }
                        if (t >= t0 && !shook[1 + i]) { shook[1 + i] = true; if (game != null) { game.ScreenShake(i == 2 ? ShakeStrength.Medium : ShakeStrength.Weak, ShakeDuration.Short, 180f); } }
                    }
                    float kg = EaseOut(Win(t, 0.72f, 0.81f));
                    bool kon = t >= 0.72f && t < 0.98f;
                    Vector2[] karc = Crescent(head + new Vector2(-60f * side, 80f), 140f, 2.6f, 4.9f, 48f, kg, side);
                    if (GodotObject.IsInstanceValid(kickEdge)) { kickEdge.Polygon = karc; kickEdge.Color = new Color(Blue.R, Blue.G, Blue.B, kon ? 0.9f * (1f - Win(t, 0.84f, 0.98f)) : 0f); }
                    if (GodotObject.IsInstanceValid(kickCore)) { kickCore.Polygon = Shrink(karc, 0.8f); kickCore.Color = new Color(1, 1, 1, kon ? 0.95f * (1f - Win(t, 0.84f, 0.98f)) : 0f); }
                    // the ki inside the enemy: in on contact with the third punch, then swelling with his charge (no streams)
                    float ig = 0f;
                    if (t >= 0.65f)
                    {
                        ig = 0.55f + 0.1f * Mathf.Sin(t * 18f);
                        ig += 0.45f * (1f - Win(t, 0.65f, 0.85f));
                        ig += 0.35f * Win(t, 1.05f, 1.62f) + 0.5f * Win(t, 1.55f, 1.85f);
                    }
                    if (GodotObject.IsInstanceValid(inner)) { inner.GlobalPosition = chest; inner.GlobalScale = new Vector2(1.8f, 3.2f) * (0.6f + 0.8f * ig); inner.Modulate = new Color(Pale.R, Pale.G, Pale.B, t < 0.65f || t >= Boom + 0.05f ? 0f : Math.Min(ig, 1f)); }
                    for (int i = 0; i < sparks.Count; i++)
                    {
                        Sprite2D s = sparks[i];
                        if (!GodotObject.IsInstanceValid(s)) { continue; }
                        float k = (float)i / sparks.Count;
                        float go = 1.05f + k * 0.35f;
                        float p = Win(t, go, go + 0.16f);
                        float ang = k * Mathf.Tau + 0.5f;
                        s.GlobalPosition = pos + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * (300f * (1f - EaseOut(p)) + 40f); s.GlobalRotation = ang; s.GlobalScale = new Vector2(3.2f, 0.14f);
                        s.Modulate = new Color(Pale.R, Pale.G, Pale.B, t < go || p >= 1f ? 0f : 0.9f);
                    }
                    // ---- the pillar of ki light: huge, engulfing Gogeta too (he is drawn on top), up past the top of the screen
                    float pr = EaseOut(Win(t, 1.55f, 1.70f));
                    bool pon = t >= 1.55f && t < Boom + 0.25f;
                    float pfade = 1f - Win(t, Boom, Boom + 0.25f);
                    float pw = (560f + 28f * Mathf.Sin(t * 40f)) * Mathf.Lerp(0.35f, 1f, pr);
                    float pwt = pw * 1.18f;
                    float bx = body.X, by = floorY + 12f;
                    float ty = Mathf.Lerp(floorY, topY, pr);
                    if (GodotObject.IsInstanceValid(pillarBody)) { pillarBody.Polygon = Quad(new Vector2(bx - pw, by), new Vector2(bx + pw, by), new Vector2(bx + pwt, ty), new Vector2(bx - pwt, ty)); pillarBody.Color = new Color(0.25f, 0.55f, 1f, pon ? 0.72f * pfade : 0f); }
                    if (GodotObject.IsInstanceValid(pillarCore)) { pillarCore.Polygon = Quad(new Vector2(bx - pw * 0.3f, by), new Vector2(bx + pw * 0.3f, by), new Vector2(bx + pwt * 0.26f, ty), new Vector2(bx - pwt * 0.26f, ty)); pillarCore.Color = new Color(0.85f, 0.95f, 1f, pon ? (0.45f + 0.2f * Mathf.Sin(t * 45f)) * pfade : 0f); }
                    for (int i = 0; i < 2; i++)
                    {
                        Polygon2D e = pillarEdges[i];
                        if (!GodotObject.IsInstanceValid(e)) { continue; }
                        float sg = i == 0 ? -1f : 1f;
                        float x0 = bx + sg * pw, x1 = bx + sg * pwt;
                        e.Polygon = Quad(new Vector2(x0 - 10f, by), new Vector2(x0 + 10f, by), new Vector2(x1 + 10f, ty), new Vector2(x1 - 10f, ty));
                        e.Color = new Color(Gold.R, Gold.G, Gold.B, pon ? 0.95f * pfade : 0f);
                    }
                    if (GodotObject.IsInstanceValid(pillarGlow)) { pillarGlow.GlobalPosition = new Vector2(bx, (floorY + ty) / 2f); pillarGlow.GlobalScale = new Vector2(18f, Math.Max(floorY - ty, 1f) / 60f); pillarGlow.Modulate = new Color(Blue.R, Blue.G, Blue.B, pon ? 0.6f * pfade : 0f); }
                    float step = Mathf.Floor(t * 15f);
                    for (int i = 0; i < pStreaks.Count; i++)
                    {
                        Polygon2D p = pStreaks[i];
                        if (!GodotObject.IsInstanceValid(p)) { continue; }
                        float x = bx + (Hash2(i, step) - 0.5f) * 1.7f * pw;
                        float y0 = Mathf.Lerp(floorY, ty, Hash2(i + 20, step));
                        float len = 120f + 240f * Hash2(i + 40, step);
                        float w = 12f + 20f * Hash2(i + 60, step);
                        p.Polygon = Quad(new Vector2(x, y0), new Vector2(x + w * 0.5f, y0 - len * 0.5f), new Vector2(x, y0 - len), new Vector2(x - w * 0.5f, y0 - len * 0.5f));
                        p.Color = new Color(0.9f, 0.97f, 1f, pon && pr > 0.3f ? 0.85f * pfade : 0f);
                    }
                    for (int i = 0; i < rising.Count; i++)
                    {
                        Sprite2D r = rising[i];
                        if (!GodotObject.IsInstanceValid(r)) { continue; }
                        float go = 1.55f + 0.2f * Hash2(i, 6f);
                        float u = Math.Max(t - go, 0f);
                        r.GlobalPosition = new Vector2(bx + (Hash2(i, 1f) - 0.5f) * 1.6f * 560f + Mathf.Sin(t * 6f + i) * 20f, floorY - 12f - 80f * Hash2(i, 2f) - (760f + 520f * Hash2(i, 9f)) * u);
                        r.GlobalScale = Vector2.One * (0.32f + 0.36f * Hash2(i, 4f)); r.Rotation = t * 4f + i;
                        r.Modulate = new Color(0.3f, 0.24f, 0.19f, pon && t >= go ? 0.95f * pfade : 0f);
                    }
                    if (GodotObject.IsInstanceValid(crater)) { crater.GlobalPosition = new Vector2(bx, floorY - 4f); crater.GlobalScale = new Vector2(14f, 1.8f) * Mathf.Lerp(0.4f, 1f, pr); crater.Modulate = new Color(0.5f, 0.75f, 1f, pon ? 0.8f * pfade : 0f); }
                    if (pon && t < Boom && t - lastRumble[0] > 0.12f) { lastRumble[0] = t; if (game != null) { game.ScreenShake(ShakeStrength.Weak, ShakeDuration.Short, 180f); } }
                    // ---- the detonation
                    float e2 = t - Boom;
                    bool don = e2 >= 0f;
                    float dp = Win(e2, 0f, 0.45f);
                    if (GodotObject.IsInstanceValid(dome)) { dome.GlobalPosition = chest; dome.GlobalScale = new Vector2(1.3f, 1f) * Mathf.Lerp(1f, 13f, EaseOut(dp)); dome.Modulate = new Color(0.15f, 0.45f, 1f, don ? 0.95f * gone : 0f); }
                    if (GodotObject.IsInstanceValid(domeCore)) { domeCore.GlobalPosition = chest; domeCore.GlobalScale = new Vector2(1.3f, 1f) * Mathf.Lerp(0.6f, 5.2f, EaseOut(dp)); domeCore.Modulate = new Color(1, 1, 1, don ? 0.75f * gone : 0f); }
                    float sp = Win(e2, 0f, 0.6f);
                    if (GodotObject.IsInstanceValid(shock)) { shock.GlobalPosition = new Vector2(bx, floorY); shock.GlobalScale = new Vector2(12f, 1.4f) * Mathf.Lerp(0.2f, 1.6f, EaseOut(sp)); shock.Modulate = new Color(Pale.R, Pale.G, Pale.B, don ? 0.9f * (1f - sp) : 0f); }
                    for (int i = 0; i < dust.Count; i++)
                    {
                        Sprite2D d = dust[i];
                        if (!GodotObject.IsInstanceValid(d)) { continue; }
                        float k = (float)i / dust.Count;
                        float p3 = Win(e2, 0f, 0.85f);
                        d.GlobalPosition = new Vector2(bx + (k - 0.5f) * 1800f * EaseOut(p3), floorY - 20f - 60f * EaseOut(p3));
                        d.GlobalScale = new Vector2(5.2f, 2.4f) * (0.5f + 1.4f * EaseOut(p3));
                        d.Modulate = new Color(0.62f, 0.55f, 0.48f, don ? 0.75f * (1f - p3) : 0f);
                    }
                    for (int i = 0; i < debris.Count; i++)
                    {
                        Sprite2D r = debris[i];
                        if (!GodotObject.IsInstanceValid(r)) { continue; }
                        float k = (float)i / debris.Count;
                        float u = Math.Max(e2, 0f);
                        Vector2 at = new Vector2(bx, floorY) + new Vector2((k - 0.5f) * 1800f * u, (-840f - 520f * Hash2(i, 3f)) * u + 1800f * u * u);
                        r.GlobalPosition = at; r.GlobalScale = Vector2.One * (0.2f + 0.16f * Hash2(i, 5f));
                        r.Modulate = new Color(0.32f, 0.26f, 0.2f, !don || at.Y > floorY + 60f ? 0f : 0.95f);
                    }
                    if (GodotObject.IsInstanceValid(flash)) { flash.GlobalPosition = chest; flash.GlobalScale = Vector2.One * 34f; flash.Modulate = new Color(0.55f, 0.75f, 1f, don ? 0.6f * (1f - Win(e2, 0f, 0.3f)) : 0f); }
                    if (don && !shook[5]) { shook[5] = true; lastRumble[0] = t; if (game != null) { game.ScreenShake(ShakeStrength.Strong, ShakeDuration.Normal, 180f); } }
                    else if (shook[5] && e2 > 0.6f && t < 2.45f && t - lastRumble[0] > 0.3f) { lastRumble[0] = t; if (game != null) { game.ScreenShake(ShakeStrength.Weak, ShakeDuration.Short, 180f); } }
                }), 0f, Length, Length);
                tw.TweenCallback(Callable.From(new Action(delegate
                {
                    if (GodotObject.IsInstanceValid(model)) { ShowSprite(model); }
                    foreach (Node2D n in all) { if (GodotObject.IsInstanceValid(n)) { n.QueueFreeSafely(); } }
                })));
            }
            catch (Exception ex)
            {
                GD.PrintErr("[Vegeta] Meteor Explosion fx skipped: " + ex.Message);
            }
        }
    }
}
