using System;
using VegetaMod.VegetaCode.Compatibility;
using System.Collections.Generic;
using System.Linq;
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
    // Attack, 3 Energy + 3 Ki (2 + 3 in Super Saiyan 4: cards costing 2+ cost 1 less there), all enemies, always upgraded.
    // Deal 25 damage to ALL enemies.
    // The usual attack presentation is skipped (VegetaGogetaPunisherDrive.SkipDirector).
    public class VegetaGogetaFinalShineKamehameha : VegetaGogetaCard
    {
        public const string CardId = "VEGETAMOD-VEGETA_GOGETA_FINAL_SHINE_KAMEHAMEHA";
        private const float Fire = 1.20f;
        private const float Fly = 0.32f;
        private const float End = 2.30f;
        private const int Strips = 60;
        private static readonly Color Green = new Color(0.35f, 1f, 0.4f);
        private static readonly Color Blue = new Color(0.3f, 0.6f, 1f);
        private static readonly Color Turq = new Color(0.2f, 0.95f, 0.85f);
        private static readonly Color Pale = new Color(0.8f, 1f, 0.97f);
        private static Texture2D s_radial, s_ring;

        public override int CanonicalStarCost { get { return 3; } }

        public override IEnumerable<CardKeyword> CanonicalKeywords { get { return new CardKeyword[] { CardKeyword.Retain }; } }

        protected override bool IsPlayable
        {
            get
            {
                Creature me = Owner == null ? null : Owner.Creature;
                return base.IsPlayable && (me == null || me.HasPower<VegetaSuperSaiyan4GogetaPower>());
            }
        }

        protected override IEnumerable<DynamicVar> CanonicalVars
        {
            get { return new DynamicVar[] { new DamageVar(40m, ValueProp.Move) }; }
        }

        public VegetaGogetaFinalShineKamehameha()
            : base(3, CardType.Attack, TargetType.AllEnemies)
        {
        }

        protected VegetaGogetaFinalShineKamehameha(TargetType target)
            : base(3, CardType.Attack, target)
        {
        }

        protected override void OnUpgrade()
        {
        }

        protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
        {
            Creature me = Owner == null ? null : Owner.Creature;
            if (me == null || CombatState == null) { return; }
            Creature first = CombatState.HittableEnemies.FirstOrDefault();
            if (first != null) { VegetaFormVisuals.RefreshFacingToTarget(me, first); }
            float hit = first != null ? Play(me, first) : Fire;
            await Wait(hit);
            List<Creature> before = VegetaFxKit.LivingEnemies(CombatState);
            await DamageCmd.Attack(DynamicVars.Damage.BaseValue).FromVegetaCard(this, cardPlay).TargetingAllOpponents(CombatState).Execute(choiceContext);
            int kills = 0;
            foreach (Creature c in before) { if (!c.IsAlive) { kills++; } }
            if (kills > 0 && Owner != null) { await PlayerCmd.GainStars(kills, Owner); }
            await Wait(Math.Max(0f, End - hit));
        }

        private static Task Wait(float secs) { return Cmd.CustomScaledWait(secs, secs, false, default(CancellationToken)); }

        // ------------------------------------------------------------ textures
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
            Gradient g = Ramp(new Color(1, 1, 1, 0), new Color(1, 1, 1, 0)); g.AddPoint(0.6f, new Color(1, 1, 1, 0)); g.AddPoint(0.8f, new Color(1, 1, 1, 1));
            s_ring = MakeTex(g, true, new Vector2(0.5f, 0.5f), new Vector2(1f, 0.5f), 256);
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
        private static float EaseIn(float x) { x = Mathf.Clamp(x, 0f, 1f); return x * x; }
        private static float Hash2(float a, float b) { float v = Mathf.Sin(a * 12.9898f + b * 78.233f) * 43758.5453f; return v - Mathf.Floor(v); }

        // a jagged lightning zigzag between two points, re-rolled with `seed`
        private static Vector2[] Bolt(Vector2 a, Vector2 b, float seed)
        {
            int n = 6;
            Vector2[] pts = VegetaShapePool.Take(n + 1);
            Vector2 nrm = (b - a).Normalized().Orthogonal();
            for (int i = 0; i <= n; i++)
            {
                float j = i == 0 || i == n ? 0f : (Hash2(i, seed) - 0.5f) * 44f;
                pts[i] = a.Lerp(b, (float)i / n) + nrm * j;
            }
            return pts;
        }

        // ------------------------------------------------------------ the animation; returns when (s) the wave reaches the first enemy
        private static float Play(Creature me, Creature foe)
        {
            float fallback = Fire + Fly * 0.7f;
            try
            {
                NCombatRoom room = NCombatRoom.Instance;
                NCreature meNode = room == null ? null : room.GetCreatureNode(me);
                NCreature foeNode = room == null ? null : room.GetCreatureNode(foe);
                Sprite2D model = meNode == null || meNode.Visuals == null ? null : meNode.Visuals.GetNodeOrNull<Sprite2D>(new NodePath("StaticModel"));
                Node layer = room == null ? null : room.CombatVfxContainer;
                if (model == null || model.Texture == null || foeNode == null || layer == null) { return fallback; }
                VegetaKiSfx.Play(me, VegetaKiSfx.GogetaFinalShineKamehameha);
                Rect2 r = model.GetRect();
                Vector2 mid = model.ToGlobal(r.GetCenter());
                float gogH = r.Size.Y * Mathf.Abs(model.GlobalScale.Y);
                Vector2 body = foeNode.VfxSpawnPosition;
                float side = body.X >= mid.X ? 1f : -1f;
                Func<float, float, Vector2> at = delegate (float x, float y) { return mid + new Vector2(x * side, y); };
                Vector2 back = at(-96f, -36f), hand = at(84f, -16f), meet = at(116f, -28f), hip = at(-88f, 28f), thrust = at(124f, -20f);
                Vector2 front = thrust + new Vector2(44f * side, -8f);
                Vector2 dirBody = (body - front).Normalized();
                float screenEdge = side > 0 ? 1920f : 0f;
                try { Rect2 vr = layer.GetViewport().GetVisibleRect(); screenEdge = side > 0 ? vr.End.X : vr.Position.X; } catch (Exception __caught1) { VegetaMod.VegetaCode.Characters.VegetaLog.Caught(__caught1, "VegetaGogetaFinalShineKamehameha"); }
                float reach = side > 0 ? (screenEdge + 600f - front.X) : (front.X - (screenEdge - 600f));
                Vector2 far = front + dirBody * (reach / Math.Max(Math.Abs(dirBody.X), 0.2f));
                float hit = Fire + Fly * Mathf.Sqrt(front.DistanceTo(body) / Math.Max(1f, front.DistanceTo(far)));

                List<Node2D> all = new List<Node2D>();
                Func<Node2D, int, Node2D> put = delegate (Node2D n, int z) { n.ZIndex = z; layer.AddChildSafely(n); all.Add(n); return n; };
                Func<Texture2D, bool, Color, int, Sprite2D> add = delegate (Texture2D tex, bool additive, Color col, int z)
                {
                    Sprite2D s = new Sprite2D(); s.Texture = tex; s.Modulate = col; if (additive) { s.Material = Additive(); }
                    return (Sprite2D)put(s, z);
                };
                List<Polygon2D> auras = new List<Polygon2D>();
                for (int k = 0; k < 2; k++)
                {
                    Polygon2D p = new Polygon2D(); p.Material = Additive(); p.Color = k == 0 ? new Color(Green.R, Green.G, Green.B, 0) : new Color(Blue.R, Blue.G, Blue.B, 0);
                    auras.Add((Polygon2D)put(p, 29));
                }
                Sprite2D shineBody = add(Radial(), false, new Color(Green.R, Green.G, Green.B, 0), 40), shineCore = add(Radial(), true, new Color(1, 1, 1, 0), 41);
                Sprite2D kameBody = add(Radial(), false, new Color(Blue.R, Blue.G, Blue.B, 0), 40), kameCore = add(Radial(), true, new Color(1, 1, 1, 0), 41);
                string slicePath = "res://Vegeta/Images/Charui/vegeta_gogeta_fsk_beam.png";
                Texture2D slice = ResourceLoader.Exists(slicePath, "") ? ResourceLoader.Load<Texture2D>(slicePath, null, ResourceLoader.CacheMode.Reuse) : null;
                float sy = Mathf.Abs(model.GlobalScale.Y);
                List<Sprite2D> strips = new List<Sprite2D>();
                if (slice != null)
                {
                    for (int i = 0; i < Strips; i++) { strips.Add((Sprite2D)put(BeamStrip(slice), 41)); }
                }
                // his poses: right arm drawn back while the Final Shine grows behind him, guard as the spheres merge in front, hands
                // cupped at his back hip with the merged sphere, the palm thrust as it fires; on a copy of his sprite (the real one
                // is hidden meanwhile, his idle animation would reset it)
                Texture2D[] punch = PunchPictures(me);
                Texture2D[] kame = MovePictures(me, "kame", VegetaGogetaVisuals.KameNames);
                Sprite2D actor = null;
                if (punch != null && kame != null)
                {
                    actor = add(punch[2], false, Colors.White, 30);
                    actor.FlipH = model.FlipH; actor.Offset = model.Offset; actor.Centered = model.Centered; actor.GlobalTransform = model.GlobalTransform;
                    HideSprite(model, all);
                }
                Sprite2D ballBody = add(Radial(), false, new Color(Turq.R, Turq.G, Turq.B, 0), 45);
                Sprite2D ballRim = add(RingTex(), false, new Color(Green.R, Green.G, Green.B, 0), 46);
                Sprite2D ballCore = add(Radial(), true, new Color(1, 1, 1, 0), 47);
                Sprite2D mergeFlash = add(Radial(), true, new Color(Pale.R, Pale.G, Pale.B, 0), 48);
                List<Line2D> bolts = new List<Line2D>();
                for (int i = 0; i < 8; i++)
                {
                    Line2D l = new Line2D(); l.Width = 5f; l.Material = Additive();
                    l.DefaultColor = i % 2 == 0 ? new Color(Green.R, Green.G, Green.B, 0) : new Color(0.6f, 0.85f, 1f, 0);
                    bolts.Add((Line2D)put(l, 48));
                }
                Sprite2D flare = add(Radial(), true, new Color(Pale.R, Pale.G, Pale.B, 0), 44);
                List<Sprite2D> bands = new List<Sprite2D>();
                for (int i = 0; i < 3; i++) { bands.Add(add(Radial(), true, new Color(0.85f, 1f, 0.95f, 0), 44)); }
                Sprite2D flash = add(Radial(), true, new Color(1, 1, 1, 0), 49);

                bool[] shook = new bool[2];
                float[] lastRumble = new float[] { 0f };
                Tween tw = layer.CreateTween();
                tw.TweenMethod(Callable.From<float>(delegate (float t)
                {
                    float step = Mathf.Floor(t * 15f);
                    float pulse = 1f + 0.06f * Mathf.Sin(t * 22f);
                    float gone = 1f - Win(t, End - 0.25f, End);
                    if (actor != null && GodotObject.IsInstanceValid(actor))
                    {
                        Texture2D cur = t < 0.75f ? punch[2] : (t < 0.92f ? punch[0] : (t < 1.15f ? kame[0] : kame[1]));
                        actor.Texture = cur; actor.Modulate = new Color(1, 1, 1, t < End ? 1f : 0f);
                        if (t >= End && GodotObject.IsInstanceValid(model)) { ShowSprite(model); }
                    }
                    // ---- the two spheres, then the merge
                    float gs = EaseOut(Win(t, 0f, 0.45f)) * pulse, bs = EaseOut(Win(t, 0.30f, 0.75f)) * pulse;
                    float m = EaseIn(Win(t, 0.75f, 0.90f));
                    Vector2 gPos = back.Lerp(meet, m), bPos = hand.Lerp(meet, m);
                    bool two = t < 0.90f;
                    if (GodotObject.IsInstanceValid(shineBody)) { shineBody.GlobalPosition = gPos; shineBody.GlobalScale = Vector2.One * 2.2f * gs; shineBody.Modulate = new Color(Green.R, Green.G, Green.B, two ? 0.9f : 0f); }
                    if (GodotObject.IsInstanceValid(shineCore)) { shineCore.GlobalPosition = gPos; shineCore.GlobalScale = Vector2.One * 1.2f * gs; shineCore.Modulate = new Color(1, 1, 1, two ? 0.9f : 0f); }
                    if (GodotObject.IsInstanceValid(kameBody)) { kameBody.GlobalPosition = bPos; kameBody.GlobalScale = Vector2.One * 2.2f * bs; kameBody.Modulate = new Color(Blue.R, Blue.G, Blue.B, two && t >= 0.30f ? 0.9f : 0f); }
                    if (GodotObject.IsInstanceValid(kameCore)) { kameCore.GlobalPosition = bPos; kameCore.GlobalScale = Vector2.One * 1.2f * bs; kameCore.Modulate = new Color(1, 1, 1, two && t >= 0.30f ? 0.9f : 0f); }
                    float mf = Win(t, 0.88f, 1.08f);
                    if (GodotObject.IsInstanceValid(mergeFlash)) { mergeFlash.GlobalPosition = meet; mergeFlash.GlobalScale = Vector2.One * Mathf.Lerp(1.6f, 6f, EaseOut(mf)); mergeFlash.Modulate = new Color(Pale.R, Pale.G, Pale.B, t < 0.88f ? 0f : 0.95f * (1f - mf)); }
                    // the merged sphere: to his back hip, then thrust forward; the wave pours out of it
                    Vector2 ball = meet.Lerp(hip, EaseOut(Win(t, 0.92f, 1.12f)));
                    if (t >= Fire - 0.05f) { ball = hip.Lerp(thrust, EaseOut(Win(t, Fire - 0.05f, Fire + 0.03f))); }
                    bool ballOn = t >= 0.90f && t < End;
                    float bsz = 1.7f * pulse * gone;
                    if (GodotObject.IsInstanceValid(ballBody)) { ballBody.GlobalPosition = ball; ballBody.GlobalScale = Vector2.One * bsz; ballBody.Modulate = new Color(Turq.R, Turq.G, Turq.B, ballOn ? 0.9f : 0f); }
                    if (GodotObject.IsInstanceValid(ballRim)) { ballRim.GlobalPosition = ball; ballRim.GlobalScale = Vector2.One * bsz * 0.6f; ballRim.Rotation = t * 6f; ballRim.Modulate = new Color(Green.R, Green.G, Green.B, ballOn ? 0.8f : 0f); }
                    if (GodotObject.IsInstanceValid(ballCore)) { ballCore.GlobalPosition = ball; ballCore.GlobalScale = Vector2.One * bsz * 0.7f; ballCore.Modulate = new Color(1, 1, 1, ballOn ? 1f : 0f); }
                    // crackling lightning (green around the Final Shine, then green-and-blue around the merged sphere)
                    for (int i = 0; i < bolts.Count; i++)
                    {
                        Line2D l = bolts[i];
                        if (!GodotObject.IsInstanceValid(l)) { continue; }
                        float ang = Hash2(i, step) * Mathf.Tau;
                        Vector2 c = t < 0.90f ? gPos : ball;
                        float r0 = 28f + 20f * Hash2(i + 5, step), r1 = r0 + 52f + 40f * Hash2(i + 9, step);
                        l.Points = Bolt(c + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * r0, c + new Vector2(Mathf.Cos(ang + 0.4f), Mathf.Sin(ang + 0.4f)) * r1, step + i);
                        bool on = (t >= 0.10f && t < 0.90f && i % 2 == 0) || (t >= 0.90f && t < End);
                        Color dc = l.DefaultColor;
                        l.DefaultColor = new Color(dc.R, dc.G, dc.B, on && Hash2(i, step + 3f) > 0.25f ? 0.9f * gone : 0f);
                    }
                    // the bristling green-and-blue aura (jagged flame outlines re-rolled 15 times a second)
                    float auraOn = Win(t, 0.90f, 1.05f) * gone;
                    for (int k = 0; k < auras.Count; k++)
                    {
                        Polygon2D p = auras[k];
                        if (!GodotObject.IsInstanceValid(p)) { continue; }
                        int n = 22;
                        Vector2[] pts = VegetaShapePool.Take(n);
                        for (int i = 0; i < n; i++)
                        {
                            float ang = Mathf.Tau * i / n;
                            float rx = 92f + (i % 2 == 1 ? 36f : 0f) * Hash2(i + k * 50, step);
                            float ry = Math.Max(184f, gogH * 0.55f) + (i % 2 == 1 ? 68f : 0f) * Hash2(i + k * 50 + 7, step);
                            float up = -36f * Math.Max(0f, -Mathf.Sin(ang));
                            pts[i] = mid + new Vector2(Mathf.Cos(ang) * rx * (1f + 0.1f * k), Mathf.Sin(ang) * ry * (1f + 0.08f * k) + up);
                        }
                        p.Polygon = pts;
                        Color bc = k == 0 ? Green : Blue;
                        p.Color = new Color(bc.R, bc.G, bc.B, t >= 0.90f && t < End ? 0.32f * auraOn : 0f);
                    }
                    if (t >= 0.92f && !shook[0]) { shook[0] = true; NGame g0 = NGame.Instance; if (g0 != null) { g0.ScreenShake(ShakeStrength.Weak, ShakeDuration.Short, 180f); } }
                    // ---- the turquoise wave
                    float fly = EaseIn(Win(t, Fire, Fire + Fly));
                    Vector2 head = front.Lerp(far, fly);
                    bool beamOn = t >= Fire && t < End;
                    // Limit Ultra style strips; half-height 320 px at his hands growing to 670 at the head
                    float blen = front.DistanceTo(head);
                    DrawBeamStrips(strips, t, front, dirBody, blen, 320f * pulse, (320f + 350f * fly) * pulse, StripTex * sy, beamOn ? gone : 0f);
                    // ---- where the wave runs through the first enemy: white flash, a turquoise flare while it holds
                    float e = t - hit;
                    float boom = Win(e, 0f, 0.7f);
                    float along = (body - front).Angle();
                    float hold = e < 0.7f ? 0f : gone * (0.55f + 0.1f * Mathf.Sin(t * 20f));
                    if (GodotObject.IsInstanceValid(flare))
                    {
                        flare.GlobalPosition = body; flare.GlobalRotation = along;
                        flare.GlobalScale = new Vector2(2.4f, 1.2f) * 2f * (e < 0.7f ? Mathf.Lerp(1.6f, 3.6f, EaseOut(boom)) : 3.2f + 0.25f * Mathf.Sin(t * 14f));
                        flare.Modulate = new Color(Pale.R, Pale.G, Pale.B, e < 0f || t >= End ? 0f : (e < 0.7f ? 0.95f * (1f - boom) : 0f) + hold);
                    }
                    for (int i = 0; i < bands.Count; i++)
                    {
                        Sprite2D b = bands[i];
                        if (!GodotObject.IsInstanceValid(b)) { continue; }
                        float flick = 0.5f + 0.5f * Mathf.Sin(t * 31f + i * 2.1f);
                        b.GlobalPosition = body + new Vector2(0, (i - 1) * 120f).Rotated(along); b.GlobalRotation = along;
                        b.GlobalScale = new Vector2(6.8f, 0.7f) * (0.9f + 0.2f * flick);
                        b.Modulate = new Color(0.85f, 1f, 0.95f, e < 0f || t >= End ? 0f : 0.7f * flick * gone);
                    }
                    if (GodotObject.IsInstanceValid(flash)) { flash.GlobalPosition = body; flash.GlobalScale = Vector2.One * 30f; flash.Modulate = new Color(1, 1, 1, e < 0f ? 0f : 0.8f * (1f - Win(e, 0f, 0.3f))); }
                    NGame game = NGame.Instance;
                    if (e >= 0f && !shook[1]) { shook[1] = true; lastRumble[0] = t; if (game != null) { game.ScreenShake(ShakeStrength.Strong, ShakeDuration.Normal, 180f); } }
                    else if (shook[1] && e > 0.7f && t < End - 0.25f && t - lastRumble[0] > 0.3f) { lastRumble[0] = t; if (game != null) { game.ScreenShake(ShakeStrength.Weak, ShakeDuration.Short, 180f); } }
                }), 0f, End, End);
                tw.TweenCallback(Callable.From(new Action(delegate
                {
                    if (actor != null && GodotObject.IsInstanceValid(model)) { ShowSprite(model); }
                    foreach (Node2D n in all) { if (GodotObject.IsInstanceValid(n)) { n.QueueFreeSafely(); } }
                })));
                return hit;
            }
            catch (Exception ex)
            {
                GD.PrintErr("[Vegeta] Final Shine Kamehameha fx skipped: " + ex.Message);
                return fallback;
            }
        }
    }
}
