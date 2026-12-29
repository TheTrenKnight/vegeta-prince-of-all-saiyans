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
            ulong start = Time.GetTicksMsec();
            await Wait(0.12f);
            await VegetaPowerCmd.Apply<WeakPower>(choiceContext, foe, DynamicVars.Weak.BaseValue, me, this);
            int hits = HitsNow(cardPlay, 2);
            for (int i = 0; i < hits; i++)
            {
                float hit = 0.46f + 0.14f * i;
                await Wait(hit - Since(start));
                if (foe.IsDead) { break; }
                await AtOnce(CommonActions.CardAttack(this, cardPlay, 1, null, null, null)).Execute(choiceContext);
            }
            await Wait(Math.Max(0f, Length - Since(start)));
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
                List<Sprite2D> ghosts = new List<Sprite2D>();
                for (int i = 0; i < 3; i++) { ghosts.Add((Sprite2D)add(copyOf(model, new Color(1f, 0.9f, 0.6f, 0)), 29)); }
                Sprite2D actor = (Sprite2D)add(copyOf(model, Colors.White), 30);
                Texture2D standTex = model.Texture;
                Texture2D[] poses = MovePictures(me, "keepup", PoseNames);
                HideSprite(model, all);

                Vector2[] now = new Vector2[] { bodyMid, body };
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
                    now[0] = pos;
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
                    for (int i = 0; i < 2; i++)
                    {
                        if (t >= (i == 0 ? 0.46f : 0.60f) && !shook[i]) { shook[i] = true; NGame g1 = NGame.Instance; if (g1 != null) { g1.ScreenShake(i == 1 ? ShakeStrength.Strong : ShakeStrength.Medium, ShakeDuration.Short, 180f); } }
                    }
                    // ---- the enemy sent flying into a far-off mountain (a fading copy; the real one stays)
                    float fp = Win(t, 0.60f, 0.82f);
                    Vector2 fpos = body.Lerp(mountain, EaseOut(fp)) + new Vector2(0, -120f * Mathf.Sin(fp * Mathf.Pi));
                    now[1] = fpos;
                    bool flying = t >= 0.60f && t < 0.83f;
                    if (flyer != null && GodotObject.IsInstanceValid(flyer))
                    {
                        flyer.GlobalPosition = foeHome + (fpos - body); flyer.GlobalScale = foeScale * Mathf.Lerp(1f, 0.15f, EaseOut(fp)); flyer.Rotation = 0.6f * fp * side;
                        flyer.Modulate = new Color(1, 1, 1, flying ? 0.75f * (1f - 0.5f * fp) : 0f);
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
                VegetaMod.VegetaCode.Presentation.VegetaKiGogetaFx.KeepUp(layer, model, foeNode, Length, side, bodyMid, model.ToGlobal(new Vector2(rect.GetCenter().X, rect.End.Y)), body, head, chest, air, mountain, now, all);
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
