using System;
using VegetaMod.VegetaCode.Compatibility;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using BaseLib.Utils;
using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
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
    public class VegetaGogetaLimitUltraKamehameha : VegetaGogetaCard
    {
        public const string CardId = "VEGETAMOD-VEGETA_GOGETA_LIMIT_ULTRA_KAMEHAMEHA";
        private const float Fire = 1.73f;
        private const float Fly = 0.30f;
        private const float BeamEnd = 3.53f;
        private const float Length = 3.9f;
        public const float Hold = 3.12f;       // round 3: the longer charge
        private const int Segs = 64;
        private const float SegTex = 260f;     // one strip's width in the slice's pixels
        private const float SliceW = 800f, SliceH = 1400f;
        private const float RTip = 580f;       // the drawn beam's half-height at its tip, in sprite pixels
        private const float RGrow = 3068f;     // how much taller the far end gets, in sprite pixels
        private const string FrameDir = "res://Vegeta/Images/Charui/";

        // the pictures Play loads (its 9 frames and the beam), for VegetaGogetaVisuals.WarmMoves
        internal static IEnumerable<string> PicturePaths()
        {
            for (int i = 1; i <= 9; i++) { yield return FrameDir + "vegeta_combat_model_frame_gogeta_luk_" + i + ".png"; }
            yield return FrameDir + "vegeta_gogeta_luk_beam.png";
        }
        private static readonly Color Pale = new Color(0.8f, 0.93f, 1f);
        private static readonly Color FloorC = new Color(0.42f, 0.44f, 0.52f);
        private static Texture2D s_radial, s_ring;

        public override bool HasStarCostX { get { return true; } }

        public override IEnumerable<CardKeyword> CanonicalKeywords { get { return new CardKeyword[] { CardKeyword.Retain, CardKeyword.Exhaust }; } }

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
            get { return new DynamicVar[] { new DamageVar(30m, ValueProp.Move), new DynamicVar("KiDamage", 7m) }; }
        }

        public VegetaGogetaLimitUltraKamehameha()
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
            Creature aim = FarthestFoe(me);
            if (aim == null) { return; }
            // X: all the Ki the game took for this play
            int spent = Math.Max(0, ResolveStarXValue());
            decimal damage = DynamicVars.Damage.BaseValue + DynamicVars["KiDamage"].BaseValue * spent;
            VegetaFormVisuals.RefreshFacingToTarget(me, aim);
            float hit = Play(me, aim) + Hold;
            await Wait(hit);
            await DamageCmd.Attack(damage).FromVegetaCard(this, cardPlay).TargetingAllOpponents(CombatState).Execute(choiceContext);
            await Wait(Math.Max(0f, Length + Hold - hit));
        }

        public static Creature FarthestFoe(Creature me)
        {
            ICombatState combat = me == null ? null : me.CombatState;
            if (combat == null) { return null; }
            NCreature mine = VegetaFxKit.NodeOf(me);
            Creature best = null; float far = -1f;
            foreach (Creature c in VegetaFxKit.LivingEnemies(combat))
            {
                NCreature n = VegetaFxKit.NodeOf(c);
                float d = (n == null || mine == null) ? 0f : Math.Abs(n.GlobalPosition.X - mine.GlobalPosition.X);
                if (best == null || d > far) { best = c; far = d; }
            }
            return best;
        }

        private static Task Wait(float secs) { return Cmd.CustomScaledWait(secs, secs, false, default(CancellationToken)); }

        private static Vector2 Feet(int n)
        {
            switch (n)
            {
                case 1: return new Vector2(1139.8f, 2279.6f);
                case 2: return new Vector2(1306.6f, 2279.6f);
                case 3: return new Vector2(1299.7f, 2279.6f);
                case 4: return new Vector2(1640.2f, 2279.6f);
                case 5: return new Vector2(1334.4f, 2279.6f);
                case 6: return new Vector2(1424.8f, 2196.2f);
                case 7: return new Vector2(1028.6f, 2210.1f);
                case 8: return new Vector2(1049.5f, 2154.5f);
                default: return new Vector2(1056.4f, 2237.9f);
            }
        }

        private static Vector2 Tip(int n)
        {
            return n == 7 ? new Vector2(3725.2f, 1217.3f) : new Vector2(3961.5f, 1232.3f);
        }

        private static int FrameAt(float t)
        {
            if (t < 0.30f) { return 1; }
            if (t < 0.60f) { return 2; }
            if (t < 0.90f) { return 3; }
            if (t < 1.20f) { return 4; }
            if (t < 1.58f) { return 5; }
            if (t < 1.73f) { return 6; }
            if (t < 1.88f) { return 7; }
            if (t < BeamEnd) { return ((int)(t * 10f)) % 2 == 0 ? 8 : 7; }
            if (t < 3.83f) { return 9; }
            return 0;
        }

        // ------------------------------------------------------------ helpers
        private static Gradient Ramp(Color start, Color end)
        {
            Gradient g = new Gradient();
            g.SetColor(0, start); g.SetOffset(0, 0f);
            g.SetColor(1, end); g.SetOffset(1, 1f);
            return g;
        }

        private static Texture2D MakeTex(Gradient g, int size)
        {
            GradientTexture2D t = new GradientTexture2D();
            t.Gradient = g; t.Fill = GradientTexture2D.FillEnum.Radial;
            t.FillFrom = new Vector2(0.5f, 0.5f); t.FillTo = new Vector2(1f, 0.5f); t.Width = size; t.Height = size;
            return t;
        }

        private static Texture2D Radial()
        {
            if (s_radial != null) { return s_radial; }
            Gradient g = Ramp(new Color(1, 1, 1, 1), new Color(1, 1, 1, 0)); g.AddPoint(0.45f, new Color(1, 1, 1, 0.55f));
            s_radial = MakeTex(g, 128);
            return s_radial;
        }

        private static Texture2D RingTex()
        {
            if (s_ring != null) { return s_ring; }
            Gradient g = Ramp(new Color(1, 1, 1, 0), new Color(1, 1, 1, 0)); g.AddPoint(0.62f, new Color(1, 1, 1, 0)); g.AddPoint(0.8f, new Color(1, 1, 1, 1));
            s_ring = MakeTex(g, 256);
            return s_ring;
        }

        // one shared additive material
        private static CanvasItemMaterial s_additive;

        private static CanvasItemMaterial Additive()
        {
            if (s_additive == null) { s_additive = new CanvasItemMaterial(); s_additive.BlendMode = CanvasItemMaterial.BlendModeEnum.Add; }
            return s_additive;
        }

        // real time -> animation time (round 3): the charge plays over 1.58 + Hold s, the rest Hold s later
        private static float Stretch(float rt) { return rt < 1.58f + Hold ? rt * 1.58f / (1.58f + Hold) : rt - Hold; }

        private static float Win(float t, float a, float b) { return Mathf.Clamp((t - a) / (b - a), 0f, 1f); }
        private static float EaseOut(float x) { x = Mathf.Clamp(x, 0f, 1f); return 1f - (1f - x) * (1f - x); }
        private static float EaseIn(float x) { x = Mathf.Clamp(x, 0f, 1f); return x * x; }
        private static float Hash2(float a, float b) { float v = Mathf.Sin(a * 12.9898f + b * 78.233f) * 43758.5453f; return v - Mathf.Floor(v); }

        // ------------------------------------------------------------ the animation; returns when (s) the beam reaches the enemy
        private static float Play(Creature me, Creature foe)
        {
            float fallback = Fire + Fly * 0.6f;
            try
            {
                NCombatRoom room = NCombatRoom.Instance;
                NCreature meNode = room == null ? null : room.GetCreatureNode(me);
                NCreature foeNode = room == null ? null : room.GetCreatureNode(foe);
                Sprite2D model = meNode == null || meNode.Visuals == null ? null : meNode.Visuals.GetNodeOrNull<Sprite2D>(new NodePath("StaticModel"));
                Node layer = room == null ? null : room.CombatVfxContainer;
                if (model == null || model.Texture == null || foeNode == null || layer == null) { return fallback; }
                Texture2D[] frames = new Texture2D[10];
                for (int i = 1; i <= 9; i++)
                {
                    string path = FrameDir + "vegeta_combat_model_frame_gogeta_luk_" + i + ".png";
                    frames[i] = ResourceLoader.Exists(path, "") ? ResourceLoader.Load<Texture2D>(path, null, ResourceLoader.CacheMode.Reuse) : null;
                    if (frames[i] == null) { return fallback; }
                }
                string slicePath = FrameDir + "vegeta_gogeta_luk_beam.png";
                Texture2D slice = ResourceLoader.Exists(slicePath, "") ? ResourceLoader.Load<Texture2D>(slicePath, null, ResourceLoader.CacheMode.Reuse) : null;
                if (slice == null) { return fallback; }
                Rect2 rect = model.GetRect();
                Vector2 feet = model.ToGlobal(new Vector2(rect.GetCenter().X, rect.End.Y));
                Vector2 gs = model.GlobalScale;
                float sy = Mathf.Abs(gs.Y);
                Vector2 body = foeNode.VfxSpawnPosition;
                float side = body.X >= feet.X ? 1f : -1f;
                Vector2 sc = new Vector2(sy * side, sy);
                float u = sy / 0.088f;
                Func<int, Vector2> tipAt = delegate (int n) { Vector2 f = Feet(n), p = Tip(n); return feet + new Vector2((p.X - f.X) * sc.X, (p.Y - f.Y) * sc.Y); };
                Vector2 tip8 = tipAt(8);
                float edge = side > 0 ? 1920f : 0f;
                try { Rect2 vr = layer.GetViewport().GetVisibleRect(); edge = side > 0 ? vr.End.X : vr.Position.X; } catch (Exception __caught1) { VegetaMod.VegetaCode.Characters.VegetaLog.Caught(__caught1, "VegetaGogetaLimitUltraKamehameha"); }
                float farX = edge + 600f * side;
                float hit = Fire + Fly * Mathf.Sqrt(Math.Max(0f, (body.X - tip8.X) * side) / Math.Max(1f, (farX - tip8.X) * side));

                List<Node2D> all = new List<Node2D>();
                Func<Node2D, int, Node2D> put = delegate (Node2D n, int z) { n.ZIndex = z; layer.AddChildSafely(n); all.Add(n); return n; };
                Func<Texture2D, bool, Color, int, Sprite2D> add = delegate (Texture2D tex, bool additive, Color c, int z)
                {
                    Sprite2D s = new Sprite2D(); s.Texture = tex; s.Modulate = c; if (additive) { s.Material = Additive(); }
                    return (Sprite2D)put(s, z);
                };
                // ground (behind him), him, the beam, the hit
                Sprite2D dip = add(Radial(), false, new Color(0.1f, 0.1f, 0.16f, 0), 26);
                List<Line2D[]> cracks = new List<Line2D[]>();
                for (int i = 0; i < 8; i++)
                {
                    Line2D a = new Line2D(); a.Width = 5f * u / 2f; a.DefaultColor = new Color(0.12f, 0.1f, 0.12f, 0);
                    Line2D b = new Line2D(); b.Width = 2f * u / 2f; b.DefaultColor = new Color(0.6f, 0.85f, 1f, 0); b.Material = Additive();
                    put(a, 26); put(b, 27); cracks.Add(new Line2D[] { a, b });
                }
                List<Sprite2D> ripples = new List<Sprite2D>();
                for (int i = 0; i < 4; i++) { ripples.Add(add(RingTex(), true, new Color(0.6f, 0.85f, 1f, 0), 27)); }
                List<Polygon2D> chunks = new List<Polygon2D>();
                List<Vector2[]> shapes = new List<Vector2[]>();
                for (int i = 0; i < 12; i++)
                {
                    int n = 5 + (i % 3);
                    float s = (7f + 9f * Hash2(i, 1f)) * u;
                    Vector2[] pts = new Vector2[n];
                    for (int k = 0; k < n; k++)
                    {
                        float ang = Mathf.Tau * k / n + (Hash2(i, k) - 0.5f) * 0.6f;
                        pts[k] = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * s * (0.7f + 0.5f * Hash2(i + 9, k));
                    }
                    shapes.Add(pts);
                    chunks.Add((Polygon2D)put(new Polygon2D(), 28));
                }
                List<Sprite2D> dust = new List<Sprite2D>();
                for (int i = 0; i < 8; i++) { dust.Add(add(Radial(), false, new Color(0.62f, 0.6f, 0.62f, 0), 28)); }
                Sprite2D actor = new Sprite2D(); actor.Centered = false; put(actor, 30);
                List<Sprite2D> segs = new List<Sprite2D>();
                for (int i = 0; i < Segs; i++)
                {
                    Sprite2D s = new Sprite2D(); s.Texture = slice; s.RegionEnabled = true; s.TextureRepeat = CanvasItem.TextureRepeatEnum.Enabled; s.Modulate = new Color(1, 1, 1, 0);
                    segs.Add((Sprite2D)put(s, 31));
                }
                Sprite2D headGlow = add(Radial(), true, new Color(Pale.R, Pale.G, Pale.B, 0), 32);
                Sprite2D flare = add(Radial(), true, new Color(Pale.R, Pale.G, Pale.B, 0), 33);
                List<Sprite2D> bands = new List<Sprite2D>();
                for (int i = 0; i < 3; i++) { bands.Add(add(Radial(), true, new Color(0.85f, 0.95f, 1f, 0), 33)); }
                Sprite2D flash = add(Radial(), true, new Color(1, 1, 1, 0), 34);
                HideSprite(model, all);

                float[] lastShake = new float[] { -1f };
                float[] lastRumble = new float[] { -1f };   // the charge's rumble, every 0.25 s of real time (round 3)
                bool[] hitShook = new bool[1];
                Tween tw = layer.CreateTween();
                tw.TweenMethod(Callable.From<float>(delegate (float rt)
                {
                    float t = Stretch(rt);
                    NGame game = NGame.Instance;
                    int fi = FrameAt(t);
                    if (GodotObject.IsInstanceValid(actor))
                    {
                        if (fi == 0) { actor.Modulate = new Color(1, 1, 1, 0); }
                        else
                        {
                            Vector2 a = Feet(fi);
                            actor.Texture = frames[fi]; actor.Scale = sc; actor.GlobalPosition = feet - new Vector2(a.X * sc.X, a.Y * sc.Y);
                            actor.Modulate = Colors.White;
                        }
                    }
                    if (fi == 0 && GodotObject.IsInstanceValid(model)) { ShowSprite(model); }
                    // ---- the ground buckles
                    float charge = Win(t, 0f, 1.58f);
                    float buckle = EaseOut(charge) * (1f - Win(t, BeamEnd, BeamEnd + 0.4f));
                    if (GodotObject.IsInstanceValid(dip)) { dip.GlobalPosition = feet + new Vector2(0, 2f * u); dip.GlobalScale = new Vector2(5.5f, 0.55f) * u * (0.4f + 0.8f * EaseOut(charge)); dip.Modulate = new Color(0.1f, 0.1f, 0.16f, 0.55f * buckle); }
                    for (int i = 0; i < cracks.Count; i++)
                    {
                        float dirx = i % 2 == 0 ? -1f : 1f;
                        float len = (90f + 170f * Hash2(i, 2f)) * u * EaseOut(Win(t, 0.08f + 0.12f * i, 1.48f));
                        Vector2[] pts = VegetaShapePool.Take(8);
                        for (int k = 0; k < 8; k++)
                        {
                            float q = k / 7f;
                            pts[k] = feet + new Vector2(dirx * (14f * u + len * q), ((Hash2(i * 7 + k, 3f) - 0.5f) * 10f * q + 2f) * u);
                        }
                        Line2D a = cracks[i][0], b = cracks[i][1];
                        bool on = len > 2f;
                        if (GodotObject.IsInstanceValid(a)) { a.Points = pts; a.DefaultColor = new Color(0.12f, 0.1f, 0.12f, on ? 0.9f * buckle : 0f); }
                        if (GodotObject.IsInstanceValid(b)) { b.Points = pts; b.DefaultColor = new Color(0.6f, 0.85f, 1f, on ? (0.5f + 0.4f * Mathf.Sin(t * 30f + i)) * buckle : 0f); }
                    }
                    for (int i = 0; i < ripples.Count; i++)
                    {
                        Sprite2D r = ripples[i];
                        if (!GodotObject.IsInstanceValid(r)) { continue; }
                        float ph = t * 1.6f + i * 0.25f; ph -= Mathf.Floor(ph);
                        r.GlobalPosition = feet; r.GlobalScale = new Vector2(1f, 0.18f) * u * Mathf.Lerp(0.4f, 3.4f, ph);
                        r.Modulate = new Color(0.6f, 0.85f, 1f, t < 0.28f || t > 1.63f ? 0f : 0.5f * (1f - ph) * charge);
                    }
                    float blast = EaseIn(Win(t, Fire, Fire + 0.45f));
                    for (int i = 0; i < chunks.Count; i++)
                    {
                        Polygon2D p = chunks[i];
                        if (!GodotObject.IsInstanceValid(p)) { continue; }
                        float go = 0.23f + 0.08f * i;
                        float lift = EaseOut(Win(t, go, go + 0.5f));
                        float x = feet.X + (Hash2(i, 5f) - 0.5f) * 300f * u;
                        float hover = (lift * (25f + 85f * Hash2(i, 6f)) + Mathf.Sin(t * 4f + i) * 4f * lift) * u;
                        Vector2 pos = new Vector2(x, feet.Y - 4f * u - hover) + new Vector2(520f * side, -260f - 200f * Hash2(i, 7f)) * u * blast;
                        float rot = t * (0.6f + Hash2(i, 8f)) * (i % 2 == 0 ? 1f : -1f);
                        Vector2[] src = shapes[i];
                        Vector2[] pts = VegetaShapePool.Take(src.Length);
                        for (int k = 0; k < src.Length; k++) { pts[k] = pos + src[k].Rotated(rot); }
                        p.Polygon = pts;
                        float shade = 0.85f + 0.25f * Hash2(i, 9f);
                        p.Color = new Color(FloorC.R * shade, FloorC.G * shade, FloorC.B * shade, t < go || blast >= 1f ? 0f : 1f);
                    }
                    for (int i = 0; i < dust.Count; i++)
                    {
                        Sprite2D d = dust[i];
                        if (!GodotObject.IsInstanceValid(d)) { continue; }
                        float k = (float)i / dust.Count;
                        float p3 = t * 0.7f + k; p3 -= Mathf.Floor(p3);
                        d.GlobalPosition = feet + new Vector2((k - 0.5f) * 260f * (0.4f + p3), -10f - 30f * p3) * u;
                        d.GlobalScale = new Vector2(1.6f, 0.8f) * u * (0.6f + 1.2f * p3);
                        d.Modulate = new Color(0.62f, 0.6f, 0.62f, t < 0.38f ? 0f : 0.45f * (1f - p3) * buckle);
                    }
                    // the rumble grows through the charge
                    if (t < Fire && game != null && rt - lastRumble[0] > 0.25f)
                    {
                        lastRumble[0] = rt;
                        game.ScreenShake(t > 1.0f ? ShakeStrength.Medium : ShakeStrength.Weak, ShakeDuration.Short, 180f);
                    }
                    float fly = EaseIn(Win(t, Fire, Fire + Fly));
                    bool beamOn = t >= Fire && t < BeamEnd;
                    float gone = 1f - Win(t, BeamEnd - 0.25f, BeamEnd);
                    float pulse = 1f + 0.05f * Mathf.Sin(t * 22f);
                    Vector2 tip = tipAt(fi == 7 ? 7 : 8);
                    float total = Math.Max(1f, (farX - tip.X) * side);
                    float blen = total * fly;
                    float segW = SegTex * sy;
                    float scroll = t * 2600f; scroll -= Mathf.Floor(scroll / SliceW) * SliceW;
                    bool flip = ((int)(t * 10f)) % 2 == 0;
                    for (int i = 0; i < segs.Count; i++)
                    {
                        Sprite2D s = segs[i];
                        if (!GodotObject.IsInstanceValid(s)) { continue; }
                        float x0 = i * segW;
                        if (!beamOn || x0 > blen) { s.Modulate = new Color(1, 1, 1, 0); continue; }
                        float k = x0 / total;
                        float r = (RTip + RGrow * Mathf.Pow(k, 1.3f) * fly) * pulse;
                        float rx = SliceW - scroll + i * SegTex; rx -= Mathf.Floor(rx / SliceW) * SliceW;
                        s.RegionRect = new Rect2(rx, 0, SegTex, SliceH);
                        s.GlobalPosition = tip + new Vector2((x0 + segW / 2f) * side, 0);
                        s.GlobalScale = new Vector2(sy * 1.04f * side, sy * (r / RTip) * (flip ? -1f : 1f));
                        float a = x0 + segW < blen ? 1f : Mathf.Clamp((blen - x0) / segW, 0f, 1f);
                        s.Modulate = new Color(1, 1, 1, a * gone);
                    }
                    Vector2 head = tip + new Vector2(blen * side, 0);
                    if (GodotObject.IsInstanceValid(headGlow))
                    {
                        float rh = (RTip + RGrow * fly) * sy;
                        headGlow.GlobalPosition = head; headGlow.GlobalScale = new Vector2(1.6f, 2.4f) * (rh / 110f);
                        headGlow.Modulate = new Color(Pale.R, Pale.G, Pale.B, beamOn && fly < 1f ? 0.8f : 0f);
                    }
                    // ---- the hit
                    float e = t - hit;
                    float boom = Win(e, 0f, 0.7f);
                    float hold = e < 0.7f ? 0f : gone * (0.55f + 0.1f * Mathf.Sin(t * 20f));
                    if (GodotObject.IsInstanceValid(flare))
                    {
                        flare.GlobalPosition = body; flare.GlobalScale = new Vector2(2.6f, 1.4f) * u * (e < 0.7f ? Mathf.Lerp(1.8f, 4.2f, EaseOut(boom)) : 3.8f + 0.3f * Mathf.Sin(t * 14f));
                        flare.Modulate = new Color(Pale.R, Pale.G, Pale.B, e < 0f || t >= BeamEnd ? 0f : (e < 0.7f ? 0.95f * (1f - boom) : 0f) + hold);
                    }
                    for (int i = 0; i < bands.Count; i++)
                    {
                        Sprite2D b = bands[i];
                        if (!GodotObject.IsInstanceValid(b)) { continue; }
                        float flick = 0.5f + 0.5f * Mathf.Sin(t * 31f + i * 2.1f);
                        b.GlobalPosition = body + new Vector2(0, (i - 1) * 70f * u); b.GlobalScale = new Vector2(4f, 0.4f) * u * (0.9f + 0.2f * flick);
                        b.Modulate = new Color(0.85f, 0.95f, 1f, e < 0f || t >= BeamEnd ? 0f : 0.7f * flick * gone);
                    }
                    if (GodotObject.IsInstanceValid(flash)) { flash.GlobalPosition = body; flash.GlobalScale = Vector2.One * 34f * u / 2f; flash.Modulate = new Color(1, 1, 1, e < 0f ? 0f : 0.85f * (1f - Win(e, 0f, 0.35f))); }
                    if (e >= 0f && !hitShook[0]) { hitShook[0] = true; lastShake[0] = t; if (game != null) { game.ScreenShake(ShakeStrength.Strong, ShakeDuration.Normal, 180f); } }
                    else if (hitShook[0] && e > 0.7f && t < BeamEnd - 0.25f && t - lastShake[0] > 0.3f) { lastShake[0] = t; if (game != null) { game.ScreenShake(ShakeStrength.Weak, ShakeDuration.Short, 180f); } }
                }), 0f, Length + Hold, Length + Hold);
                tw.TweenCallback(Callable.From(new Action(delegate
                {
                    if (GodotObject.IsInstanceValid(model)) { ShowSprite(model); }
                    foreach (Node2D n in all) { if (GodotObject.IsInstanceValid(n)) { n.QueueFreeSafely(); } }
                })));
                return hit;
            }
            catch (Exception ex)
            {
                GD.PrintErr("[Vegeta] Limit Ultra Kamehameha fx skipped: " + ex.Message);
                return fallback;
            }
        }
    }
}
