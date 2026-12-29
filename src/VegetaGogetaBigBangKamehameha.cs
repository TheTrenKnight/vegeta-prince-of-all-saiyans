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

namespace VegetaMod.VegetaCode.Cards.Token
{
    public class VegetaGogetaBigBangKamehameha : VegetaGogetaCard
    {
        public const string CardId = "VEGETAMOD-VEGETA_GOGETA_BIG_BANG_KAMEHAMEHA";
        private const float Charge = 0.55f;
        private const float Fire = 0.30f;
        private const float End = 2.15f;
        private static readonly Color Blue = new Color(0.35f, 0.65f, 1f);
        private static readonly Color Pale = new Color(0.75f, 0.9f, 1f);
        private static Texture2D s_radial, s_ring, s_spark;

        public override int CanonicalStarCost { get { return 5; } }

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
            get { return new DynamicVar[] { new DamageVar(50m, ValueProp.Move) }; }
        }

        public VegetaGogetaBigBangKamehameha()
            : base(3, CardType.Attack, TargetType.AllEnemies)
        {
        }

        protected override void OnUpgrade()
        {
        }

        protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
        {
            Creature me = Owner == null ? null : Owner.Creature;
            if (me == null || CombatState == null) { return; }
            Creature foe = VegetaGogetaLimitUltraKamehameha.FarthestFoe(me);
            if (foe == null) { return; }
            VegetaFormVisuals.RefreshFacingToTarget(me, foe);
            float hit = Play(me, foe);
            await Wait(hit);
            await DamageCmd.Attack(DynamicVars.Damage.BaseValue).FromVegetaCard(this, cardPlay).TargetingAllOpponents(CombatState).Execute(choiceContext);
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
        private static float EaseIn(float x) { x = Mathf.Clamp(x, 0f, 1f); return x * x; }

        // ------------------------------------------------------------ the animation; returns when (s) the beam reaches the enemy
        private static float Play(Creature me, Creature foe)
        {
            float fallback = Charge + Fire * 0.7f;
            try
            {
                NCombatRoom room = NCombatRoom.Instance;
                NCreature meNode = room == null ? null : room.GetCreatureNode(me);
                NCreature foeNode = room == null ? null : room.GetCreatureNode(foe);
                Sprite2D model = meNode == null || meNode.Visuals == null ? null : meNode.Visuals.GetNodeOrNull<Sprite2D>(new NodePath("StaticModel"));
                Node layer = room == null ? null : room.CombatVfxContainer;
                if (model == null || model.Texture == null || foeNode == null || layer == null) { return fallback; }
                Rect2 r = model.GetRect();
                Vector2 feet = model.ToGlobal(new Vector2(r.GetCenter().X, r.End.Y));
                Vector2 top = model.ToGlobal(new Vector2(r.GetCenter().X, r.Position.Y));
                Vector2 body = foeNode.VfxSpawnPosition;
                float side = body.X >= feet.X ? 1f : -1f;
                Texture2D[] blk = BlockPictures(me);
                Texture2D[] kame = MovePictures(me, "kame", VegetaGogetaVisuals.KameNames);
                float size = model.GetRect().Size.Y * Mathf.Abs(model.GlobalScale.Y) / 360f;   // 1 = his usual size
                Vector2 front = kame == null ? feet.Lerp(top, 0.61f) + new Vector2(230f * side, 0f) : OnPicture(model, kame[1], 2290f, 1003f);
                Vector2 dirBody = (body - front).Normalized();
                float screenRight = 1920f;
                try { Rect2 vr = layer.GetViewport().GetVisibleRect(); screenRight = side > 0 ? vr.End.X : vr.Position.X; } catch (Exception __caught1) { VegetaMod.VegetaCode.Characters.VegetaLog.Caught(__caught1, "VegetaGogetaBigBangKamehameha"); }
                float reach = side > 0 ? (screenRight + 600f - front.X) : (front.X - (screenRight - 600f));
                Vector2 far = front + dirBody * (reach / Math.Max(Math.Abs(dirBody.X), 0.2f));
                float hit = Charge + Fire * Mathf.Sqrt(front.DistanceTo(body) / Math.Max(1f, front.DistanceTo(far)));

                // a ball of <units> radius that touches his palms (his palms at 1789 in the firing picture; 1 unit = 5.69 of its pixels)
                Func<float, Vector2> palms = delegate (float units) { return kame == null ? front : OnPicture(model, kame[1], 1789f + 5.69f * units, 1003f); };

                List<Node2D> all = new List<Node2D>();
                Func<Texture2D, bool, Color, int, Sprite2D> add = delegate (Texture2D tex, bool additive, Color col, int z)
                {
                    Sprite2D s = new Sprite2D();
                    s.Texture = tex; s.ZIndex = z; s.Modulate = col;
                    if (additive) { s.Material = Additive(); }
                    layer.AddChildSafely(s); all.Add(s);
                    return s;
                };
                Node2D beam = new Node2D(); beam.ZIndex = 41; layer.AddChildSafely(beam); all.Add(beam);
                ShaderMaterial ballPaint = VegetaMod.VegetaCode.Presentation.VegetaChargeOrb.Paint(VegetaMod.VegetaCode.Presentation.VegetaKiBall.Blue, 1f);
                Sprite2D ball = VegetaMod.VegetaCode.Presentation.VegetaChargeOrb.Make("VegetaGogetaKiBall", ballPaint);
                ball.ZIndex = 46; layer.AddChildSafely(ball); all.Add(ball);
                // his poses: hands up for a moment, then the palm thrust while it grows and while the beam pours out of it; on a
                // copy of his sprite (the real one is hidden meanwhile, his idle animation would reset it)
                Sprite2D actor = null;
                if (blk != null && kame != null)
                {
                    actor = add(blk[0], false, Colors.White, 30);
                    actor.FlipH = model.FlipH; actor.Offset = model.Offset; actor.Centered = model.Centered; actor.GlobalTransform = model.GlobalTransform;
                    HideSprite(model, all);
                }
                Sprite2D flare = add(Radial(), true, new Color(Pale.R, Pale.G, Pale.B, 0), 44);
                List<Sprite2D> bands = new List<Sprite2D>();
                for (int i = 0; i < 3; i++) { bands.Add(add(Radial(), true, new Color(0.85f, 0.95f, 1f, 0), 44)); }
                List<Sprite2D> sparks = new List<Sprite2D>();
                for (int i = 0; i < 8; i++) { sparks.Add(add(Spark(), true, new Color(0.8f, 0.95f, 1f, 0), 48)); }
                Sprite2D flash = add(Radial(), true, new Color(1, 1, 1, 0), 49);

                bool[] fired = new bool[1];
                float[] lastRumble = new float[] { 0f };
                Tween tw = layer.CreateTween();
                tw.TweenMethod(Callable.From<float>(delegate (float t)
                {
                    float fly = EaseIn(Win(t, Charge, Charge + Fire));
                    float thin = 1f - Win(t, End - 0.25f, End);
                    bool beamOn = t >= Charge && t < End;
                    if (actor != null && GodotObject.IsInstanceValid(actor))
                    {
                        Texture2D cur = t < 0.06f ? blk[0] : kame[1];
                        actor.Texture = cur; actor.Modulate = new Color(1, 1, 1, t < End ? 1f : 0f);
                        if (t >= End && GodotObject.IsInstanceValid(model)) { ShowSprite(model); }
                    }
                    // the ki ball at his palms; from the shot on it is the beam's own
                    float units = (16f + 46f * VegetaMod.VegetaCode.Presentation.VegetaKiBall.Rise(t, 0f, 0.50f) + 26f * VegetaMod.VegetaCode.Presentation.VegetaKiBall.Rise(t, Charge - 0.05f, Charge)) * (1f + 0.03f * Mathf.Sin(t * 45f));
                    Vector2 held = palms(units);
                    if (GodotObject.IsInstanceValid(ball))
                    {
                        ball.Visible = t >= 0.06f && t < Charge;
                        VegetaMod.VegetaCode.Presentation.VegetaChargeOrb.Rays(ballPaint, t < Charge - 0.05f ? 1f : 0f);
                        if (ball.Visible) { VegetaMod.VegetaCode.Presentation.VegetaChargeOrb.Place(ball, ballPaint, held, units * size, t, 1f, 1f); }
                    }
                    for (int i = 0; i < sparks.Count; i++)
                    {
                        Sprite2D s = sparks[i];
                        if (!GodotObject.IsInstanceValid(s)) { continue; }
                        float k = (float)i / sparks.Count;
                        float go = k * 0.35f;
                        float p = Win(t, go, go + 0.2f);
                        float ang = k * Mathf.Tau + 0.7f;
                        Vector2 d = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
                        s.GlobalPosition = held + d * (400f * (1f - EaseOut(p)) + 80f); s.GlobalRotation = ang; s.GlobalScale = new Vector2(3.6f, 0.16f);
                        s.Modulate = new Color(0.8f, 0.95f, 1f, t < go || p >= 1f || t >= Charge ? 0f : 0.9f);
                    }
                    // the beam out of the ball (half-height 125 px at his palms growing to 620 at the far end)
                    if (GodotObject.IsInstanceValid(beam))
                    {
                        beam.Visible = beamOn;
                        float total = front.DistanceTo(far);
                        if (beamOn) { VegetaMod.VegetaCode.Presentation.VegetaStripBeams.Smooth(beam, VegetaMod.VegetaCode.Presentation.VegetaStripBeams.Blue, t, front, dirBody, Math.Max(total * fly, 1f), total, 620f, thin, 88f * size, VegetaMod.VegetaCode.Presentation.VegetaStripBeams.Hands); }
                    }
                    // where the beam runs through the enemy: it flares (no round fireball - only the beam is fired)
                    float e = t - hit;
                    float boom = Win(e, 0f, 0.7f);
                    float along = (body - front).Angle();
                    float hold = e < 0.7f ? 0f : thin * (0.55f + 0.1f * Mathf.Sin(t * 20f));
                    if (GodotObject.IsInstanceValid(flare))
                    {
                        flare.GlobalPosition = body; flare.GlobalRotation = along;
                        flare.GlobalScale = new Vector2(2.6f, 1f) * 2f * (e < 0.7f ? Mathf.Lerp(1.6f, 3.4f, EaseOut(boom)) : 3f + 0.25f * Mathf.Sin(t * 14f));
                        flare.Modulate = new Color(Pale.R, Pale.G, Pale.B, e < 0f || t >= End ? 0f : (e < 0.7f ? 0.95f * (1f - boom) : 0f) + hold);
                    }
                    for (int i = 0; i < bands.Count; i++)
                    {
                        Sprite2D b = bands[i];
                        if (!GodotObject.IsInstanceValid(b)) { continue; }
                        float flick = 0.5f + 0.5f * Mathf.Sin(t * 31f + i * 2.1f);
                        b.GlobalPosition = body + new Vector2(0, (i - 1) * 120f).Rotated(along); b.GlobalRotation = along;
                        b.GlobalScale = new Vector2(6.8f, 0.7f) * (0.9f + 0.2f * flick);
                        b.Modulate = new Color(0.85f, 0.95f, 1f, e < 0f || t >= End ? 0f : 0.7f * flick * thin);
                    }
                    if (GodotObject.IsInstanceValid(flash)) { flash.GlobalPosition = body; flash.GlobalScale = Vector2.One * 30f; flash.Modulate = new Color(1, 1, 1, e < 0f ? 0f : 0.8f * (1f - Win(e, 0f, 0.3f))); }
                    NGame game = NGame.Instance;
                    if (e >= 0f && !fired[0]) { fired[0] = true; lastRumble[0] = t; if (game != null) { game.ScreenShake(ShakeStrength.Strong, ShakeDuration.Normal, 180f); } }
                    else if (fired[0] && e > 0.7f && t < End - 0.25f && t - lastRumble[0] > 0.3f) { lastRumble[0] = t; if (game != null) { game.ScreenShake(ShakeStrength.Weak, ShakeDuration.Short, 180f); } }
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
                GD.PrintErr("[Vegeta] Big Bang Kamehameha fx skipped: " + ex.Message);
                return fallback;
            }
        }
    }
}
