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
    public class VegetaGogetaFinalShineKamehameha : VegetaGogetaCard
    {
        public const string CardId = "VEGETAMOD-VEGETA_GOGETA_FINAL_SHINE_KAMEHAMEHA";
        private const float Fire = 1.20f;
        private const float Fly = 0.32f;
        private const float End = 2.30f;
        private static readonly Color Green = new Color(0.35f, 1f, 0.4f);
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
                Texture2D[] punch = PunchPictures(me);
                Texture2D[] kame = MovePictures(me, "kame", VegetaGogetaVisuals.KameNames);
                float size = gogH / 360f;   // 1 = his usual size
                Texture2D[] spread = MovePictures(me, "fsk", VegetaGogetaVisuals.ShineNames);
                // a ball of <units> radius that touches his palms (his palms at 1789 in the firing picture; 1 unit = 5.69 of its pixels)
                Func<float, Vector2> palms = delegate (float units) { return kame == null ? at(135f + units, -4f) : OnPicture(model, kame[1], 1789f + 5.69f * units, 1003f); };
                Vector2 back = spread == null ? at(-129f, -58f) : OnPicture(model, spread[0], 292f, 692f), hand = spread == null ? at(146f, -50f) : OnPicture(model, spread[0], 1852f, 738f), meet = palms(44f);
                Vector2 front = kame == null ? at(223f, -19f) : OnPicture(model, kame[1], 2290f, 1003f);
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
                Node2D wave = put(new Node2D(), 41);
                ShaderMaterial shinePaint = VegetaMod.VegetaCode.Presentation.VegetaChargeOrb.Paint(VegetaMod.VegetaCode.Presentation.VegetaKiBall.Green, 1f), kamePaint = VegetaMod.VegetaCode.Presentation.VegetaChargeOrb.Paint(VegetaMod.VegetaCode.Presentation.VegetaKiBall.Blue, 1f), ballPaint = VegetaMod.VegetaCode.Presentation.VegetaChargeOrb.Paint(VegetaMod.VegetaCode.Presentation.VegetaKiBall.Turquoise, 1f);
                Sprite2D shine = VegetaMod.VegetaCode.Presentation.VegetaChargeOrb.Make("VegetaGogetaShine", shinePaint), blue = VegetaMod.VegetaCode.Presentation.VegetaChargeOrb.Make("VegetaGogetaKame", kamePaint), merged = VegetaMod.VegetaCode.Presentation.VegetaChargeOrb.Make("VegetaGogetaKiBall", ballPaint);
                put(shine, 40); put(blue, 41); put(merged, 45);
                // his poses: both arms stretched out while the two spheres grow, then the palm thrust; on a copy of his sprite (the real
                // one is hidden meanwhile, his idle animation would reset it)
                Sprite2D actor = null;
                if (punch != null && kame != null)
                {
                    actor = add(punch[0], false, Colors.White, 30);
                    actor.FlipH = model.FlipH; actor.Offset = model.Offset; actor.Centered = model.Centered; actor.GlobalTransform = model.GlobalTransform;
                    HideSprite(model, all);
                    model.SetMeta(VegetaMod.VegetaCode.Powers.VegetaFusedAura.KeepMeta, true);
                    VegetaMod.VegetaCode.Presentation.VegetaKiAura.Worn(model, actor);
                }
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
                    float gone = 1f - Win(t, End - 0.25f, End);
                    if (actor != null && GodotObject.IsInstanceValid(actor))
                    {
                        Texture2D cur = t < 0.06f ? punch[0] : (t < 0.80f ? (spread == null ? punch[2] : spread[0]) : kame[1]);
                        actor.Texture = cur; actor.Modulate = new Color(1, 1, 1, t < End ? 1f : 0f);
                        if (t >= End && GodotObject.IsInstanceValid(model)) { ShowSprite(model); }
                    }
                    // ---- the two spheres, then the merge
                    float pulse = 1f + 0.03f * Mathf.Sin(t * 45f), m = VegetaMod.VegetaCode.Presentation.VegetaKiBall.Rise(t, 0.75f, 0.90f), swell = Mathf.Lerp(1f, 1.3f, m) * pulse * size;
                    float gs = 25f * EaseOut(Win(t, 0.06f, 0.40f)) * swell, bs = 25f * EaseOut(Win(t, 0.20f, 0.55f)) * swell;
                    float dip = Mathf.Sin(Mathf.Pi * m) * size;
                    Vector2 gPos = back.Lerp(meet, m) + new Vector2(0f, 34f * dip), bPos = hand.Lerp(meet, m) - new Vector2(0f, 22f * dip);
                    bool two = t < 0.90f;
                    if (GodotObject.IsInstanceValid(shine)) { shine.Visible = two && gs > 0.5f; if (shine.Visible) { VegetaMod.VegetaCode.Presentation.VegetaChargeOrb.Place(shine, shinePaint, gPos, gs, t, 1f, 1f); } }
                    if (GodotObject.IsInstanceValid(blue)) { blue.Visible = two && bs > 0.5f; if (blue.Visible) { VegetaMod.VegetaCode.Presentation.VegetaChargeOrb.Place(blue, kamePaint, bPos, bs, t + 3f, 1f, 1f); } }
                    float mf = Win(t, 0.88f, 1.08f);
                    if (GodotObject.IsInstanceValid(mergeFlash)) { mergeFlash.GlobalPosition = meet; mergeFlash.GlobalScale = Vector2.One * Mathf.Lerp(1.6f, 6f, EaseOut(mf)); mergeFlash.Modulate = new Color(Pale.R, Pale.G, Pale.B, t < 0.88f ? 0f : 0.95f * (1f - mf)); }
                    // the merged sphere: at his palms; the wave pours out of it
                    float units = (58f + 30f * EaseOut(Win(t, Fire - 0.05f, Fire))) * pulse * Mathf.Lerp(0.6f, 1f, EaseOut(Win(t, 0.90f, 0.96f)));
                    Vector2 ball = t < Fire ? palms(units) : front;
                    bool ballOn = t >= 0.90f && t < End;
                    if (GodotObject.IsInstanceValid(merged))
                    {
                        merged.Visible = ballOn && t < Fire;   // from the shot on it is the wave's own
                        VegetaMod.VegetaCode.Presentation.VegetaChargeOrb.Rays(ballPaint, 1f - Win(t, Fire - 0.05f, Fire - 0.02f));
                        if (merged.Visible) { VegetaMod.VegetaCode.Presentation.VegetaChargeOrb.Place(merged, ballPaint, ball, units * size, t, 1f, 1f); }
                    }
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
                    if (t >= 0.92f && !shook[0]) { shook[0] = true; NGame g0 = NGame.Instance; if (g0 != null) { g0.ScreenShake(ShakeStrength.Weak, ShakeDuration.Short, 180f); } }
                    // ---- the turquoise wave
                    float fly = EaseIn(Win(t, Fire, Fire + Fly));
                    Vector2 head = front.Lerp(far, fly);
                    bool beamOn = t >= Fire && t < End;
                    // half-height 130 px at his palms growing to 670 at the far end
                    if (GodotObject.IsInstanceValid(wave))
                    {
                        wave.Visible = beamOn;
                        if (beamOn) { VegetaMod.VegetaCode.Presentation.VegetaStripBeams.Smooth(wave, VegetaMod.VegetaCode.Presentation.VegetaStripBeams.Turquoise, t, front, dirBody, Math.Max(front.DistanceTo(head), 1f), front.DistanceTo(far), 670f, gone, 88f * size, VegetaMod.VegetaCode.Presentation.VegetaStripBeams.Hands); }
                    }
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
