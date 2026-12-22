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
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Vfx.Utilities;
using MegaCrit.Sts2.Core.ValueProps;
using VegetaMod.VegetaCode.Characters;
using VegetaMod.VegetaCode.Presentation;

namespace VegetaMod.VegetaCode.Cards.Token
{
    public class VegetaGogetaRisingVortex : VegetaGogetaCard
    {
        public const string CardId = "VEGETAMOD-VEGETA_GOGETA_RISING_VORTEX";
        private const float Length = 1.3f;
        private static readonly Color Gold = new Color(1f, 0.85f, 0.4f);
        private static Texture2D s_radial, s_ring;

        protected override IEnumerable<DynamicVar> CanonicalVars
        {
            get { return new DynamicVar[] { new DamageVar(4m, ValueProp.Move), new DynamicVar("Repeat", 3m) }; }
        }

        public VegetaGogetaRisingVortex()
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
            if (me == null || foe == null) { return; }
            bool attacking = foe.Monster != null && foe.Monster.IntendsToAttack;
            VegetaFormVisuals.RefreshFacingToTarget(me, foe);
            Play(me, foe);
            float now = 0f;
            int hitCount = 3;
            for (int i = 0; i < hitCount; i++)
            {
                await Wait(HitAt(i) - now); now = HitAt(i);
                if (foe.IsDead) { break; }
                await CommonActions.CardAttack(this, cardPlay, 1, null, null, null).Execute(choiceContext);
            }
            if (attacking && foe.IsAlive) { await CreatureCmd.Stun(foe, (string)null); }
            await Wait(Math.Max(0f, Length - now));
        }

        // the three hit times
        private static float HitAt(int i) { return i == 0 ? 0.25f : (i == 1 ? 0.55f : 0.82f); }

        private static Task Wait(float secs) { return Cmd.CustomScaledWait(secs, secs, false, default(CancellationToken)); }

        // ------------------------------------------------------------ textures
        private static Gradient Ramp(Color start, Color end)
        {
            Gradient g = new Gradient();
            g.SetColor(0, start); g.SetOffset(0, 0f);
            g.SetColor(1, end); g.SetOffset(1, 1f);
            return g;
        }

        private static Texture2D MakeRadial(Gradient g)
        {
            GradientTexture2D t = new GradientTexture2D();
            t.Gradient = g; t.Fill = GradientTexture2D.FillEnum.Radial;
            t.FillFrom = new Vector2(0.5f, 0.5f); t.FillTo = new Vector2(1f, 0.5f); t.Width = 128; t.Height = 128;
            return t;
        }

        private static Texture2D Radial()
        {
            if (s_radial != null) { return s_radial; }
            Gradient g = Ramp(new Color(1, 1, 1, 1), new Color(1, 1, 1, 0)); g.AddPoint(0.45f, new Color(1, 1, 1, 0.55f));
            s_radial = MakeRadial(g);
            return s_radial;
        }

        private static Texture2D RingTex()
        {
            if (s_ring != null) { return s_ring; }
            Gradient g = Ramp(new Color(1, 1, 1, 0), new Color(1, 1, 1, 0)); g.AddPoint(0.62f, new Color(1, 1, 1, 0)); g.AddPoint(0.8f, new Color(1, 1, 1, 1));
            s_ring = MakeRadial(g);
            return s_ring;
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

        // a crescent (strike smear) along an arc: thick in the middle, pointed at both ends; `flip` mirrors it for a left-facing fight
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

        internal static readonly string[] PoseNames = { "launch", "upper1", "upper2", "dodge", "wind", "elbow", "spin1", "spin2", "spin3", "spin4", "kickup", "flip", "axe", "land" };

        private static int PoseAt(float t)
        {
            if (t < 0.18f) { return 0; }
            if (t < 0.25f) { return 1; }
            if (t < 0.35f) { return 2; }
            if (t < 0.50f) { return 3; }
            if (t < 0.55f) { return 4; }
            if (t < 0.62f) { return 5; }
            if (t < 0.74f) { return 6 + ((int)((t - 0.62f) / 0.03f)) % 4; }
            if (t < 0.79f) { return 10; }
            if (t < 0.82f) { return 11; }
            if (t < 0.95f) { return 12; }
            if (t < 1.02f) { return 13; }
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
                VegetaKiSfx.Play(me, "gogeta_rising_vortex");
                Sprite2D foeModel = foeNode.Visuals == null ? null : foeNode.Visuals.GetNodeOrNull<Sprite2D>(new NodePath("StaticModel"));
                Vector2 home = model.GlobalPosition;
                Vector2 body = foeNode.VfxSpawnPosition;
                float side = body.X >= home.X ? 1f : -1f;
                float foeH = 300f;
                if (foeModel != null && foeModel.Texture != null) { foeH = foeModel.GetRect().Size.Y * Mathf.Abs(foeModel.GlobalScale.Y); }
                Vector2 head = body + new Vector2(0, -foeH * 0.30f);
                Vector2 chest = body + new Vector2(0, -foeH * 0.05f);
                float floorY = body.Y + foeH * 0.42f;
                Vector2 close = new Vector2(body.X - 190f * side, home.Y - 60f);

                List<Node2D> all = new List<Node2D>();
                Func<Texture2D, bool, Color, int, Sprite2D> add = delegate (Texture2D tex, bool additive, Color col, int z)
                {
                    Sprite2D s = new Sprite2D(); s.Texture = tex; s.ZIndex = z; s.Modulate = col;
                    if (additive) { s.Material = Additive(); }
                    layer.AddChildSafely(s); all.Add(s); return s;
                };
                Func<Color, int, Polygon2D> poly = delegate (Color col, int z)
                {
                    Polygon2D p = new Polygon2D(); p.Color = col; p.ZIndex = z;
                    layer.AddChildSafely(p); all.Add(p); return p;
                };
                // the stand-in that does the moving, its afterimages, the dodge afterimage
                Vector2 gscale = model.GlobalScale;
                Sprite2D actor = add(model.Texture, false, Colors.White, 30);
                actor.FlipH = model.FlipH; actor.Offset = model.Offset; actor.Centered = model.Centered;
                List<Sprite2D> ghosts = new List<Sprite2D>();
                for (int i = 0; i < 2; i++) { Sprite2D g = add(model.Texture, false, new Color(1f, 0.9f, 0.6f, 0), 29); g.FlipH = model.FlipH; g.Offset = model.Offset; g.Centered = model.Centered; g.GlobalScale = gscale; ghosts.Add(g); }
                // his poses: 2048x2816 pictures (room above his head), bottom-aligned with his 2048 sprite
                Texture2D standTex = model.Texture;
                Vector2 baseOffset = model.Offset;
                Texture2D[] poses = MovePictures(me, "rv", PoseNames);
                Sprite2D dodgeGhost = add(model.Texture, false, new Color(1, 1, 1, 0), 29);
                dodgeGhost.FlipH = model.FlipH; dodgeGhost.Offset = model.Offset; dodgeGhost.Centered = model.Centered; dodgeGhost.GlobalScale = gscale;
                Sprite2D whirl = add(RingTex(), true, new Color(1f, 0.9f, 0.5f, 0), 31);
                Polygon2D swipe = poly(new Color(1f, 0.3f, 0.2f, 0), 32);
                List<Polygon2D[]> smears = new List<Polygon2D[]>();
                List<Sprite2D> stars = new List<Sprite2D>();
                for (int i = 0; i < 3; i++)
                {
                    smears.Add(new Polygon2D[] { poly(new Color(Gold.R, Gold.G, Gold.B, 0), 33), poly(new Color(1, 1, 1, 0), 34) });
                    stars.Add(add(Radial(), true, new Color(1, 1, 1, 0), 35));
                }
                List<Sprite2D> dust = new List<Sprite2D>(), debris = new List<Sprite2D>();
                for (int i = 0; i < 6; i++) { dust.Add(add(Radial(), false, new Color(0.62f, 0.55f, 0.48f, 0), 28)); }
                for (int i = 0; i < 8; i++) { debris.Add(add(Radial(), false, new Color(0.3f, 0.24f, 0.2f, 0), 28)); }
                HideSprite(model, all);

                bool[] shook = new bool[3];
                Tween tw = layer.CreateTween();
                tw.TweenMethod(Callable.From<float>(delegate (float t)
                {
                    // ---- Gogeta's path
                    Vector2 pos = home;
                    float spin = 1f;
                    if (t < 0.20f) { float u = EaseOut(Win(t, 0f, 0.20f)); pos = home.Lerp(close, u) + new Vector2(0, -120f * Mathf.Sin(u * Mathf.Pi)); }
                    else { pos = close; }
                    pos += new Vector2(0, -80f * Bump(t, 0.20f, 0.35f));
                    pos += new Vector2(-90f * side, -70f) * Bump(t, 0.35f, 0.52f);
                    pos += new Vector2(60f * side, 0) * Bump(t, 0.50f, 0.62f);
                    if (t >= 0.62f && t < 0.80f) { spin = Mathf.Cos(Win(t, 0.62f, 0.80f) * Mathf.Tau * 2f); }
                    pos += new Vector2(0, -60f) * Bump(t, 0.70f, 0.88f);
                    if (t >= 1.00f) { pos = close.Lerp(home, EaseOut(Win(t, 1.00f, 1.25f))); }
                    Texture2D cur = standTex;
                    if (poses != null)
                    {
                        spin = 1f;
                        int pi = PoseAt(t);
                        if (pi >= 0) { cur = poses[pi]; }
                    }
                    if (GodotObject.IsInstanceValid(actor))
                    {
                        Show(actor, cur, baseOffset);
                        actor.GlobalPosition = pos;
                        float sx = Mathf.Abs(spin) > 0.08f ? spin : 0.08f * (spin >= 0f ? 1f : -1f);
                        actor.GlobalScale = new Vector2(gscale.X * sx, gscale.Y);
                    }
                    for (int i = 0; i < ghosts.Count; i++)
                    {
                        Sprite2D g = ghosts[i];
                        if (!GodotObject.IsInstanceValid(g)) { continue; }
                        float tt = t - 0.04f * (i + 1);
                        bool on = false; Vector2 gp = home;
                        if (tt >= 0f && tt < 0.20f) { float u = EaseOut(Win(tt, 0f, 0.20f)); gp = home.Lerp(close, u) + new Vector2(0, -120f * Mathf.Sin(u * Mathf.Pi)); on = true; }
                        else if (tt >= 1.00f && tt < 1.25f) { gp = close.Lerp(home, EaseOut(Win(tt, 1.00f, 1.25f))); on = true; }
                        Show(g, cur, baseOffset);
                        g.GlobalPosition = gp; g.Modulate = new Color(1f, 0.9f, 0.6f, on ? 0.45f - 0.15f * i : 0f);
                    }
                    // the dodge: an afterimage where he stood, the enemy's swipe cuts through it
                    if (GodotObject.IsInstanceValid(dodgeGhost))
                    {
                        Show(dodgeGhost, poses != null ? poses[2] : standTex, baseOffset);
                        dodgeGhost.GlobalPosition = close + new Vector2(0, -80f * Bump(0.36f, 0.20f, 0.35f));
                        dodgeGhost.Modulate = new Color(1, 1, 1, t >= 0.36f && t < 0.52f ? 0.55f * (1f - Win(t, 0.38f, 0.52f)) : 0f);
                    }
                    if (GodotObject.IsInstanceValid(swipe))
                    {
                        swipe.Polygon = Crescent(close + new Vector2(140f * side, -20f), 140f, -1.9f, 1.4f, 44f, EaseOut(Win(t, 0.36f, 0.46f)), -side);
                        swipe.Color = new Color(1f, 0.3f, 0.2f, t < 0.36f || t > 0.54f ? 0f : 0.85f * (1f - Win(t, 0.46f, 0.54f)));
                    }
                    // ---- the three strikes
                    for (int i = 0; i < 3; i++)
                    {
                        float t0 = HitAt(i);
                        float grow = EaseOut(Win(t, t0 - 0.06f, t0 + 0.02f));
                        float fade = 1f - Win(t, t0 + 0.04f, t0 + 0.22f);
                        bool on = t >= t0 - 0.06f && t < t0 + 0.22f;
                        Vector2[] pts;
                        Vector2 starAt;
                        if (i == 0) { pts = Crescent(head + new Vector2(-60f * side, 80f), 150f, 2.6f, 4.9f, 52f, grow, side); starAt = head + new Vector2(-20f * side, 0); }
                        else if (i == 1) { pts = Crescent(chest + new Vector2(-120f * side, 0), 100f, -0.9f, 0.9f, 40f, grow, side); starAt = chest + new Vector2(-16f * side, 0); }
                        else { pts = Crescent(body + new Vector2(-80f * side, -120f), 240f, -1.3f, 1.25f, 68f, grow, side); starAt = body + new Vector2(0, foeH * 0.1f); }
                        Polygon2D edge = smears[i][0], core = smears[i][1];
                        if (GodotObject.IsInstanceValid(edge)) { edge.Polygon = pts; edge.Color = new Color(Gold.R, Gold.G, Gold.B, on ? 0.9f * fade : 0f); }
                        if (GodotObject.IsInstanceValid(core))
                        {
                            Vector2 ctr = Vector2.Zero;
                            foreach (Vector2 p in pts) { ctr += p; }
                            ctr /= pts.Length;
                            Vector2[] inner = VegetaShapePool.Take(pts.Length);
                            for (int j = 0; j < pts.Length; j++) { inner[j] = ctr + (pts[j] - ctr) * 0.8f; }
                            core.Polygon = inner; core.Color = new Color(1, 1, 1, on ? 0.95f * fade : 0f);
                        }
                        Sprite2D st = stars[i];
                        float p2 = Win(t, t0, t0 + 0.18f);
                        if (GodotObject.IsInstanceValid(st)) { st.GlobalPosition = starAt; st.GlobalScale = Vector2.One * Mathf.Lerp(0.8f, 2.8f + i, EaseOut(p2)); st.Modulate = new Color(1, 1, 1, t < t0 ? 0f : 1f - p2); }
                        if (t >= t0 && !shook[i]) { shook[i] = true; NGame game = NGame.Instance; if (game != null) { game.ScreenShake(i == 2 ? ShakeStrength.Strong : ShakeStrength.Weak, ShakeDuration.Short, 180f); } }
                    }
                    // the whirl while he spins
                    if (GodotObject.IsInstanceValid(whirl)) { whirl.GlobalPosition = pos; whirl.Rotation = t * 20f; whirl.GlobalScale = new Vector2(2f, 0.9f) * (0.8f + 0.4f * Win(t, 0.62f, 0.80f)); whirl.Modulate = new Color(1f, 0.9f, 0.5f, 0.75f * Bump(t, 0.62f, 0.82f)); }
                    // dust and debris when the kick smashes the enemy into the ground
                    Vector2 floorPt = new Vector2(body.X, floorY);
                    for (int i = 0; i < dust.Count; i++)
                    {
                        Sprite2D d = dust[i];
                        if (!GodotObject.IsInstanceValid(d)) { continue; }
                        float k = (float)i / dust.Count;
                        float p3 = Win(t, 0.82f, 1.3f);
                        d.GlobalPosition = floorPt + new Vector2((k - 0.5f) * 440f * EaseOut(p3), -40f * EaseOut(p3));
                        d.GlobalScale = new Vector2(2.8f, 1.6f) * (0.5f + 1.2f * EaseOut(p3)); d.Modulate = new Color(0.62f, 0.55f, 0.48f, t < 0.82f ? 0f : 0.7f * (1f - p3));
                    }
                    for (int i = 0; i < debris.Count; i++)
                    {
                        Sprite2D r = debris[i];
                        if (!GodotObject.IsInstanceValid(r)) { continue; }
                        float k = (float)i / debris.Count;
                        float u = Math.Max(t - 0.82f, 0f);
                        float f7 = k * 3.7f; f7 -= Mathf.Floor(f7);
                        Vector2 at = floorPt + new Vector2((k - 0.5f) * 840f * u, (-520f - 240f * f7) * u + 1800f * u * u);
                        r.GlobalPosition = at; r.GlobalScale = Vector2.One * 0.28f;
                        r.Modulate = new Color(0.3f, 0.24f, 0.2f, t < 0.82f || at.Y > floorPt.Y + 20f ? 0f : 0.95f);
                    }
                }), 0f, Length, Length);
                tw.TweenCallback(Callable.From(new Action(delegate
                {
                    if (GodotObject.IsInstanceValid(model)) { ShowSprite(model); }
                    foreach (Node2D n in all) { if (GodotObject.IsInstanceValid(n)) { n.QueueFreeSafely(); } }
                })));
            }
            catch (Exception ex)
            {
                GD.PrintErr("[Vegeta] Rising Vortex fx skipped: " + ex.Message);
            }
        }
    }
}
