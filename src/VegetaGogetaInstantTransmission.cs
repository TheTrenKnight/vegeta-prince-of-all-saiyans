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
using VegetaMod.VegetaCode.Helpers;
using VegetaMod.VegetaCode.Presentation;

namespace VegetaMod.VegetaCode.Cards.Token
{
    public class VegetaGogetaInstantTransmission : VegetaGogetaCard
    {
        public const string CardId = "VEGETAMOD-VEGETA_GOGETA_INSTANT_TRANSMISSION";
        // his poses, vegeta_combat_model_frame_<prefix>it_<name>.png
        internal static readonly string[] PoseNames = { "raise", "salute", "focus" };
        private const float Length = 1.2f;
        private const float Reappear = 0.60f;
        private static Texture2D s_radial;

        protected override IEnumerable<DynamicVar> CanonicalVars
        {
            get { return new DynamicVar[] { new PowerVar<BlurPower>(1m), new CardsVar(2) }; }
        }

        public override int CanonicalStarCost { get { return 1; } }

        public VegetaGogetaInstantTransmission()
            : base(0, CardType.Skill, TargetType.Self)
        {
        }

        protected override void OnUpgrade()
        {
        }

        protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
        {
            Creature me = Owner == null ? null : Owner.Creature;
            if (me == null) { return; }
            Play(me);
            await Wait(Reappear);
            await VegetaPowerCmd.Apply<BlurPower>(choiceContext, me, DynamicVars["BlurPower"].BaseValue, me, this);
            await CardPileCmd.Draw(choiceContext, DynamicVars["Cards"].BaseValue, Owner, false);
            await Wait(0.2f);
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

        // a crescent (strike smear) along an arc: thick in the middle, pointed at both ends; `side` mirrors it left / right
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

        // a thin vertical streak, pointed at both ends
        private static Vector2[] Streak(Vector2 c, float length, float width)
        {
            Vector2[] pts = VegetaShapePool.Take(4);
            pts[0] = c + new Vector2(0, -length / 2f); pts[1] = c + new Vector2(width / 2f, 0);
            pts[2] = c + new Vector2(0, length / 2f); pts[3] = c + new Vector2(-width / 2f, 0);
            return pts;
        }

        // the 8-point glint at his brow (32 px)
        private static Vector2[] Glint()
        {
            Vector2[] pts = VegetaShapePool.Take(8);
            for (int i = 0; i < 8; i++)
            {
                float ang = Mathf.Tau * i / 8f - Mathf.Pi / 2f;
                float r = i % 2 == 0 ? 32f : 8.5f;
                pts[i] = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * r;
            }
            return pts;
        }

        // the picture he shows at time t (see the poses note at the top)
        private static Texture2D PoseAt(float t, Texture2D[] poses, Texture2D standing)
        {
            if (t < 0.06f) { return poses[0]; }
            if (t < 0.16f) { return poses[1]; }
            if (t < 0.60f) { return poses[2]; }
            if (t < 0.85f) { return poses[1]; }
            if (t < 0.92f) { return poses[0]; }
            return standing;
        }

        // ------------------------------------------------------------ the animation
        private static void Play(Creature me)
        {
            try
            {
                NCombatRoom room = NCombatRoom.Instance;
                NCreature meNode = room == null ? null : room.GetCreatureNode(me);
                Sprite2D model = meNode == null || meNode.Visuals == null ? null : meNode.Visuals.GetNodeOrNull<Sprite2D>(new NodePath("StaticModel"));
                Node layer = room == null ? null : room.CombatVfxContainer;
                if (model == null || model.Texture == null || layer == null) { return; }
                Vector2 home = model.GlobalPosition;
                Vector2 gscale = model.GlobalScale;
                Rect2 rect = model.GetRect();
                Vector2 bodyMid = model.ToGlobal(rect.GetCenter());
                float gogH = rect.Size.Y * Mathf.Abs(gscale.Y);
                // which way the enemies are (the swipe comes from their side)
                float side = 1f;
                if (me.CombatState != null)
                {
                    foreach (Creature c in me.CombatState.HittableEnemies)
                    {
                        NCreature n = room.GetCreatureNode(c);
                        if (n != null) { side = n.VfxSpawnPosition.X >= home.X ? 1f : -1f; break; }
                    }
                }
                Vector2 back = new Vector2(-60f * side, -44f);   // where he reappears: a step back and up (offset from home)
                Vector2 head = bodyMid + new Vector2(20f * side, -gogH * 0.335f);

                List<Node2D> all = new List<Node2D>();
                Func<Node2D, int, Node2D> add = delegate (Node2D n, int z) { n.ZIndex = z; layer.AddChildSafely(n); all.Add(n); return n; };
                Func<Color, Sprite2D> copy = delegate (Color col)
                {
                    Sprite2D s = new Sprite2D(); s.Texture = model.Texture; s.FlipH = model.FlipH; s.Offset = model.Offset; s.Centered = model.Centered;
                    s.Modulate = col; return s;
                };
                Sprite2D ghost = (Sprite2D)add(copy(new Color(0.85f, 0.9f, 1f, 0)), 29);
                ghost.GlobalPosition = home; ghost.GlobalScale = gscale;
                Sprite2D actor = (Sprite2D)add(copy(Colors.White), 30);
                Texture2D standing = model.Texture;
                Texture2D[] poses = MovePictures(me, "it", PoseNames);
                if (poses != null) { ghost.Texture = poses[2]; }
                List<Polygon2D> streaks = new List<Polygon2D>();
                for (int i = 0; i < 10; i++) { Polygon2D r = new Polygon2D(); r.Color = new Color(1f, 0.95f, 0.75f, 0); r.Material = Additive(); streaks.Add((Polygon2D)add(r, 31)); }
                Sprite2D brow = new Sprite2D(); brow.Texture = Radial(); brow.Material = Additive(); brow.Modulate = new Color(1f, 0.85f, 0.4f, 0);
                add(brow, 32);
                Polygon2D glint = new Polygon2D(); glint.Polygon = Glint(); glint.Color = new Color(1f, 1f, 0.9f, 0);
                add(glint, 33);
                Polygon2D swipe = new Polygon2D(); swipe.Color = new Color(1f, 0.3f, 0.2f, 0);
                add(swipe, 34);
                HideSprite(model, all);

                bool shook = false;
                Tween tw = layer.CreateTween();
                tw.TweenMethod(Callable.From<float>(delegate (float t)
                {
                    // ---- Gogeta: there -> pinched to a line -> gone -> opens back up a step back -> floats home
                    Vector2 pos = home;
                    float sx = 1f, sy = 1f, bright = 0f, alpha = 1f;
                    if (t >= 0.25f && t < 0.35f) { float u = Win(t, 0.25f, 0.35f); sx = Mathf.Lerp(1f, 0.03f, u * u); sy = 1f + 0.15f * u; bright = u; }
                    else if (t >= 0.35f && t < 0.60f) { alpha = 0f; }
                    else if (t >= 0.60f && t < 0.70f) { float u = Win(t, 0.60f, 0.70f); pos = home + back; sx = Mathf.Lerp(0.03f, 1f, EaseOut(u)); sy = 1.15f - 0.15f * u; bright = 1f - u; }
                    if (t >= 0.70f) { pos = (home + back).Lerp(home, EaseOut(Win(t, 0.80f, 1.15f))); }
                    if (GodotObject.IsInstanceValid(actor))
                    {
                        if (poses != null) { actor.Texture = PoseAt(t, poses, standing); }
                        actor.GlobalPosition = pos; actor.GlobalScale = new Vector2(gscale.X * sx, gscale.Y * sy);
                        actor.Modulate = new Color(1f + 1.5f * bright, 1f + 1.4f * bright, 1f + 1f * bright, alpha);
                    }
                    if (GodotObject.IsInstanceValid(ghost)) { ghost.Modulate = new Color(0.85f, 0.9f, 1f, t < 0.30f || t > 0.58f ? 0f : 0.5f * (1f - Win(t, 0.40f, 0.58f))); }
                    // ---- two fingers to the forehead: brow flash + glint
                    if (GodotObject.IsInstanceValid(brow)) { brow.GlobalPosition = head; brow.GlobalScale = Vector2.One * (0.64f + 0.2f * Mathf.Sin(t * 40f)) * Bump(t, 0.05f, 0.30f); brow.Modulate = new Color(1f, 0.85f, 0.4f, Bump(t, 0.05f, 0.32f)); }
                    if (GodotObject.IsInstanceValid(glint)) { glint.GlobalPosition = head; glint.Rotation = t * 3f; glint.Scale = Vector2.One * 1.5f * Bump(t, 0.05f, 0.30f); glint.Color = new Color(1f, 1f, 0.9f, Bump(t, 0.05f, 0.32f)); }
                    // ---- vertical speed streaks on the vanish and on the reappear
                    for (int i = 0; i < streaks.Count; i++)
                    {
                        Polygon2D r = streaks[i];
                        if (!GodotObject.IsInstanceValid(r)) { continue; }
                        float k = (float)i / streaks.Count;
                        float dx = (Frac(k * 7.3f) - 0.5f) * 140f;
                        float dy = (Frac(k * 3.1f) - 0.5f) * 100f;
                        float a1 = Bump(t, 0.26f + 0.01f * i, 0.40f + 0.01f * i);
                        float a2 = Bump(t, 0.58f + 0.008f * i, 0.72f + 0.008f * i);
                        Vector2 c = bodyMid + (a1 >= a2 ? Vector2.Zero : back) + new Vector2(dx, dy);
                        r.Polygon = Streak(c, 180f + 120f * Frac(k * 5.7f), 8f);
                        r.Color = new Color(1f, 0.95f, 0.75f, 0.9f * Math.Max(a1, a2));
                    }
                    if (t >= 0.62f && !shook) { shook = true; NGame game = NGame.Instance; if (game != null) { game.ScreenShake(ShakeStrength.Weak, ShakeDuration.Short, 180f); } }
                    // ---- the enemy's swipe through the empty spot
                    if (GodotObject.IsInstanceValid(swipe))
                    {
                        swipe.Polygon = Crescent(bodyMid + new Vector2(140f * side, -20f), 140f, Mathf.Pi + 1.9f, Mathf.Pi - 1.4f, 44f, EaseOut(Win(t, 0.38f, 0.48f)), side);
                        swipe.Color = new Color(1f, 0.3f, 0.2f, t < 0.38f || t > 0.56f ? 0f : 0.85f * (1f - Win(t, 0.48f, 0.56f)));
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
                GD.PrintErr("[Vegeta] Instant Transmission fx skipped: " + ex.Message);
            }
        }
    }
}
