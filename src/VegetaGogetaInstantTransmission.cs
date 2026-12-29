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
            VegetaMod.VegetaCode.Presentation.VegetaKiSfx.Play(me, "fusion_instant_transmission");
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

        private static float Win(float t, float a, float b) { return Mathf.Clamp((t - a) / (b - a), 0f, 1f); }
        private static float EaseOut(float x) { x = Mathf.Clamp(x, 0f, 1f); return 1f - (1f - x) * (1f - x); }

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
                Vector2 back = new Vector2(-60f * side, 0f);   // where he reappears: a step back (offset from home)
                List<Node2D> all = new List<Node2D>();
                Func<Node2D, int, Node2D> add = delegate (Node2D n, int z) { n.ZIndex = z; layer.AddChildSafely(n); all.Add(n); return n; };
                Func<Color, Sprite2D> copy = delegate (Color col)
                {
                    Sprite2D s = new Sprite2D(); s.Texture = model.Texture; s.FlipH = model.FlipH; s.Offset = model.Offset; s.Centered = model.Centered;
                    s.Modulate = col; return s;
                };
                Sprite2D actor = (Sprite2D)add(copy(Colors.White), 30);
                Texture2D standing = model.Texture;
                Texture2D[] poses = MovePictures(me, "it", PoseNames);
                VegetaMod.VegetaCode.Presentation.VegetaKiTear tear = new VegetaMod.VegetaCode.Presentation.VegetaKiTear();
                add(tear.Root, 30); tear.Hide();
                VegetaMod.VegetaCode.Presentation.VegetaKiPen strike = new VegetaMod.VegetaCode.Presentation.VegetaKiPen(layer, "VegetaKiSwipe", 29);
                all.Add(strike.Root);
                float unit = VegetaMod.VegetaCode.Presentation.VegetaKiScene.Unit(model);
                HideSprite(model, all);

                bool shook = false;
                Tween tw = layer.CreateTween();
                tw.TweenMethod(Callable.From<float>(delegate (float t)
                {
                    // ---- Gogeta: there -> torn into slivers -> gone -> back together a step back -> walks home
                    float b = t < 0.45f ? Win(t, 0.17f, 0.40f) : 1f - Win(t, 0.55f, 0.76f);
                    Vector2 pos = t < 0.45f ? home : (home + back).Lerp(home, EaseOut(Win(t, 0.80f, 1.15f)));
                    Texture2D pic = poses == null ? standing : t >= 0.45f && t < 0.85f ? poses[1] : PoseAt(t, poses, standing);
                    if (GodotObject.IsInstanceValid(actor)) { actor.Texture = pic; actor.GlobalPosition = pos; actor.GlobalScale = gscale; actor.Visible = b <= 0f; }
                    if (b > 0f && b < 1f)
                    {
                        Vector2 size = new Vector2(rect.Size.X * Mathf.Abs(gscale.X), rect.Size.Y * Mathf.Abs(gscale.Y)), middle = bodyMid + pos - home;
                        float way = model.FlipH ? -1f : 1f;
                        tear.Show(pic, middle - new Vector2(size.X * 0.5f * way, size.Y * 0.5f), new Vector2(size.X * way, size.Y), VegetaMod.VegetaCode.Presentation.VegetaKiTear.Outline(poses == null ? null : pic, t < 0.45f), unit, b, t < 0.45f ? 1f : -1f, t < 0.45f ? 3 : 53);
                    }
                    else { tear.Hide(); }
                    if (strike.Alive) { VegetaMod.VegetaCode.Presentation.VegetaKiGogetaFx.Swipe(strike, bodyMid, side, unit, t); }
                    if (t >= 0.62f && !shook) { shook = true; NGame game = NGame.Instance; if (game != null) { game.ScreenShake(ShakeStrength.Weak, ShakeDuration.Short, 180f); } }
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
