using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Godot;
using BaseLib.Utils;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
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
    public class VegetaGogetaPunisherDrive : VegetaGogetaCard
    {
        public const string CardId = "VEGETAMOD-VEGETA_GOGETA_PUNISHER_DRIVE";
        private const int Hits = 4;
        private const float Gap = 0.17f;
        private const float Lunge = 0.08f;
        private static readonly Color Shadow = new Color(0.16f, 0.05f, 0.26f, 0.85f);
        // per hit: height of the strike, angles of its 2 punch streaks
        private static float SpotY(int i) { i %= 4; return i == 0 ? 36f : i == 1 ? -44f : i == 2 ? -60f : 28f; }
        private static float AngleA(int i) { i %= 4; return i == 0 ? -18f : i == 1 ? 22f : i == 2 ? -30f : 16f; }
        private static float AngleB(int i) { i %= 4; return i == 0 ? 12f : i == 1 ? -10f : i == 2 ? 6f : -24f; }
        private static Texture2D s_smear;
        private static Texture2D s_star;
        private static Texture2D s_line;

        protected override IEnumerable<DynamicVar> CanonicalVars
        {
            get
            {
                return new DynamicVar[]
                {
                    new DamageVar(4m, ValueProp.Move | ValueProp.Unblockable),
                    new DynamicVar("Repeat", Hits),
                    new PowerVar<WeakPower>(1m)
                };
            }
        }

        public VegetaGogetaPunisherDrive()
            : base(2, CardType.Attack, TargetType.AnyEnemy)
        {
        }

        // Gogeta's attacks that play their own animation: this one, Stardust Breaker, Big Bang Kamehameha (268); and Vegeta's four
        // no-art attacks + Vicious Strike / Ruthless Elimination / Prince of All Saiyans
        public static bool SkipDirector(string id)
        {
            return id == CardId || id == "VEGETAMOD-VEGETA_DIVE_KICK" || id == "VEGETAMOD-VEGETA_DRAGON_THROW" || id == "VEGETAMOD-VEGETA_SUPERMASSIVE_UPPERCUT" || id == "VEGETAMOD-VEGETA_VICIOUS_STRIKE" || id == "VEGETAMOD-VEGETA_RUTHLESS_ELIMINATION" || id == "VEGETAMOD-VEGETA_PRINCE_OF_ALL_SAIYANS" || id == "VEGETAMOD-VEGETA_SHINE_SHOT" || id == "VEGETAMOD-VEGETA_EGO_BLAST" || id == "VEGETAMOD-VEGETA_HIGH_SPEED_IMPACT" || id == "VEGETAMOD-VEGETA_GREAT_APE_DESTRUCTION" || id == "VEGETAMOD-VEGETA_GOGETA_STARDUST_BREAKER" || id == "VEGETAMOD-VEGETA_GOGETA_BIG_BANG_KAMEHAMEHA" || id == "VEGETAMOD-VEGETA_GOGETA_RISING_VORTEX" || id == "VEGETAMOD-VEGETA_GOGETA_PUNISHER_SHIELD" || id == "VEGETAMOD-VEGETA_GOGETA_KEEP_UP" || id == "VEGETAMOD-VEGETA_GOGETA_FINAL_SHINE_KAMEHAMEHA" || id == "VEGETAMOD-VEGETA_GOGETA_METEOR_EXPLOSION" || id == "VEGETAMOD-VEGETA_GOGETA_LIMIT_ULTRA_KAMEHAMEHA"
                || id == "VEGETAMOD-VEGETA_VEGITO_SPIRIT_SWORD" || id == "VEGETAMOD-VEGETA_VEGITO_SUPER_BAJIT_SWORD" || id == "VEGETAMOD-VEGETA_VEGITO_GALAXY_SPIRIT_SWORD" || id == "VEGETAMOD-VEGETA_VEGITO_STRIKE"
                || id == "VEGETAMOD-VEGETA_VEGITO_BANSHEE_BLAST" || id == "VEGETAMOD-VEGETA_VEGITO_BIG_BANG_FLASH" || id == "VEGETAMOD-VEGETA_VEGITO_SAIYAN_SHIELD"
                || id == "VEGETAMOD-VEGETA_VEGITO_PRESSURE_SIGN" || id == "VEGETAMOD-VEGETA_VEGITO_SAVAGE_COUNTER" || id == "VEGETAMOD-VEGETA_VEGITO_FINAL_KAMEHAMEHA" || id == "VEGETAMOD-VEGETA_VEGITO_GOD_FINAL_KAMEHAMEHA";
        }

        protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
        {
            Creature me = Owner == null ? null : Owner.Creature;
            Creature foe = cardPlay.Target;
            if (me == null || foe == null) { return; }
            VegetaFormVisuals.RefreshFacingToTarget(me, foe);
            Sprite2D model = ModelOf(me);
            NCreatureVisuals visuals = VisualsOf(me);
            Vanish(me, foe, model);
            VegetaKiSfx.Play(me, "gogeta_drive_start");
            Texture2D[] punch = PunchPictures(me);
            try
            {
                await Wait(0.2f - Lunge);
                for (int i = 0; i < Hits; i++)
                {
                    if (foe.IsDead) { break; }
                    Strike(foe, model, i, i == Hits - 1, punch);
                    await Wait(Lunge);
                    if (visuals != null) { VegetaFxKit.Play(visuals, "AttackSfx", VegetaCombatPresentation.ResolveAttackSfx(CardId), -4f, true); }
                    VegetaKiSfx.PlayOn(me, "gogeta_drive_hit", 1 + i % 2);
                    await CommonActions.CardAttack(this, cardPlay, 1, null, null, null).Execute(choiceContext);
                    if (i < Hits - 1) { await Wait(Gap - Lunge); }
                }
                VegetaKiSfx.PlayOn(me, "gogeta_drive_end", 3);
                await Wait(0.25f);
            }
            finally
            {
                Return(model);
            }
            if (!foe.IsDead)
            {
                await VegetaPowerCmd.Apply<WeakPower>(choiceContext, foe, DynamicVars.Weak.BaseValue, me, this);
            }
        }

        protected override void OnUpgrade()
        {
        }

        private static Task Wait(float secs) { return Cmd.CustomScaledWait(secs, secs, false, default(CancellationToken)); }

        // ------------------------------------------------------------ the animation
        private static NCreatureVisuals VisualsOf(Creature c)
        {
            NCombatRoom room = NCombatRoom.Instance;
            NCreature node = room == null || c == null ? null : room.GetCreatureNode(c);
            return node == null ? null : node.Visuals;
        }

        private static Sprite2D ModelOf(Creature c)
        {
            NCreatureVisuals v = VisualsOf(c);
            return v == null ? null : v.GetNodeOrNull<Sprite2D>(new NodePath("StaticModel"));
        }

        private static Vector2 BodyOf(Creature c)
        {
            NCombatRoom room = NCombatRoom.Instance;
            NCreature node = room == null || c == null ? null : room.GetCreatureNode(c);
            return node == null ? Vector2.Zero : node.VfxSpawnPosition;
        }

        private static Node Layer()
        {
            NCombatRoom room = NCombatRoom.Instance;
            return room == null ? null : room.CombatVfxContainer;
        }

        // one shared additive material
        private static CanvasItemMaterial s_additive;

        private static CanvasItemMaterial Additive()
        {
            if (s_additive == null) { s_additive = new CanvasItemMaterial(); s_additive.BlendMode = CanvasItemMaterial.BlendModeEnum.Add; }
            return s_additive;
        }

        // a gradient from `start` (offset 0) to `end` (offset 1), with optional points between
        private static Gradient Ramp(Color start, Color end)
        {
            Gradient g = new Gradient();
            g.SetColor(0, start); g.SetOffset(0, 0f);
            g.SetColor(1, end); g.SetOffset(1, 1f);
            return g;
        }

        private static Texture2D MakeTex(Gradient g, GradientTexture2D.FillEnum fill, Vector2 from, Vector2 to, int size)
        {
            GradientTexture2D t = new GradientTexture2D();
            t.Gradient = g; t.Fill = fill; t.FillFrom = from; t.FillTo = to; t.Width = size; t.Height = size;
            return t;
        }

        private static Texture2D Smear()   // solid at the bottom (the fist), fading out toward the top (the trail)
        {
            if (s_smear != null) { return s_smear; }
            Gradient g = Ramp(new Color(1, 1, 1, 1), new Color(1, 1, 1, 0));
            g.AddPoint(0.18f, new Color(1, 1, 1, 0.85f));
            s_smear = MakeTex(g, GradientTexture2D.FillEnum.Linear, new Vector2(0.5f, 1f), new Vector2(0.5f, 0f), 64);
            return s_smear;
        }

        private static Texture2D Star()
        {
            if (s_star != null) { return s_star; }
            Gradient g = Ramp(new Color(1, 1, 1, 1), new Color(0.4f, 0.1f, 0.8f, 0f));
            g.AddPoint(0.25f, new Color(0.95f, 0.85f, 1f, 0.9f));
            g.AddPoint(0.55f, new Color(0.6f, 0.3f, 1f, 0.35f));
            s_star = MakeTex(g, GradientTexture2D.FillEnum.Radial, new Vector2(0.5f, 0.5f), new Vector2(1f, 0.5f), 128);
            return s_star;
        }

        private static Texture2D Line()
        {
            if (s_line != null) { return s_line; }
            Gradient g = Ramp(new Color(1, 1, 1, 1), new Color(1, 1, 1, 0));
            g.AddPoint(0.5f, new Color(1, 1, 1, 0.5f));
            s_line = MakeTex(g, GradientTexture2D.FillEnum.Linear, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0f), 64);
            return s_line;
        }

        private static void FreeAfter(Tween t, Node n)
        {
            t.TweenCallback(Callable.From(new Action(n.QueueFreeSafely)));
        }

        // Gogeta vanishes, a pale streak shoots from him to the enemy
        private static void Vanish(Creature me, Creature foe, Sprite2D model)
        {
            try
            {
                if (model != null && GodotObject.IsInstanceValid(model))
                {
                    Tween t = model.CreateTween();
                    t.TweenProperty(model, "modulate:a", 0f, 0.10);
                }
                Node layer = Layer();
                if (layer == null) { return; }
                Vector2 home = BodyOf(me), body = BodyOf(foe);
                Sprite2D streak = new Sprite2D();
                streak.Texture = Line(); streak.Material = Additive(); streak.ZIndex = 40;
                streak.Modulate = new Color(0.85f, 0.9f, 1f, 0.8f);
                layer.AddChildSafely(streak);
                Vector2 dir = body - home;
                streak.GlobalPosition = (home + body) / 2f + new Vector2(0, 40f);
                streak.Rotation = dir.Angle() + Mathf.Pi / 2f;
                streak.Scale = new Vector2(0.36f, dir.Length() / 64f);
                Tween st = streak.CreateTween();
                st.TweenProperty(streak, "modulate:a", 0f, 0.15);
                FreeAfter(st, streak);
            }
            catch (Exception ex) { GD.PrintErr("[Vegeta] Punisher Drive vanish fx skipped: " + ex.Message); }
        }

        // one shadow strike: it lunges in now and lands Lunge seconds later round 2: with his punch pictures the lead copy winds up
        // while it closes in and lands with his extended jab (from 60 % of the lunge), the 2 trail copies show his coil
        private static void Strike(Creature foe, Sprite2D model, int i, bool last, Texture2D[] punch)
        {
            try
            {
                Node layer = Layer();
                if (layer == null) { return; }
                float side = i % 2 == 0 ? -1f : 1f;                       // -1 = from the player's side, 1 = from behind
                Vector2 contact = BodyOf(foe) + new Vector2(side * 68f, SpotY(i));
                // the afterimage of Gogeta + 2 trail copies, facing the enemy
                Texture2D tex = model != null && GodotObject.IsInstanceValid(model) ? model.Texture : null;
                if (tex != null)
                {
                    Vector2 gs = model.GlobalScale;
                    Vector2 scale = new Vector2(Math.Abs(gs.X), Math.Abs(gs.Y)) * 0.92f;
                    float reach = side * tex.GetWidth() * scale.X * 0.16f;
                    for (int k = 0; k < 3; k++)
                    {
                        float lag = 1f - 0.35f * k;
                        Sprite2D s = new Sprite2D();
                        s.Texture = punch == null ? tex : (k == 0 ? punch[1] : punch[2]); s.Scale = scale; s.FlipH = side > 0f; s.ZIndex = 41 - k;
                        s.Modulate = new Color(Shadow.R, Shadow.G, Shadow.B, Shadow.A * (1f - 0.38f * k));
                        layer.AddChildSafely(s);
                        Vector2 end = contact + new Vector2(reach + side * 110f * (1f - lag), 0);
                        s.GlobalPosition = contact + new Vector2(reach + side * 110f, 0);
                        Tween t = s.CreateTween();
                        t.TweenProperty(s, "global_position", end, Lunge).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
                        t.TweenProperty(s, "modulate:a", 0f, 0.18);
                        FreeAfter(t, s);
                        if (punch != null && k == 0)
                        {
                            Sprite2D lead = s;
                            Texture2D jab = punch[3];
                            Tween j = s.CreateTween();
                            j.TweenInterval(Lunge * 0.6f);
                            j.TweenCallback(Callable.From(new Action(delegate { if (GodotObject.IsInstanceValid(lead)) { lead.Texture = jab; } })));
                        }
                    }
                }
                // 2 shadow punch streaks with a violet glow
                float angleA = AngleA(i), angleB = AngleB(i);
                for (int f = 0; f < 2; f++)
                {
                    Vector2 d = new Vector2(-side, 0).Rotated(Mathf.DegToRad(f == 0 ? angleA : angleB) * -side);
                    Vector2 head = contact + new Vector2(0, (f - 0.5f) * 28f);
                    for (int layerNo = 0; layerNo < 2; layerNo++)
                    {
                        float wide = layerNo == 0 ? 1f : 1.9f;
                        Sprite2D s = new Sprite2D();
                        s.Texture = Smear(); s.ZIndex = layerNo == 0 ? 43 : 42;
                        if (layerNo == 1) { s.Material = Additive(); s.Modulate = new Color(0.6f, 0.25f, 1f, 0.7f); }
                        else { s.Modulate = new Color(0.08f, 0.02f, 0.14f, 0.95f); }
                        s.Rotation = d.Angle() - Mathf.Pi / 2f;
                        s.Scale = new Vector2(0.44f * wide, 190f / 64f);
                        layer.AddChildSafely(s);
                        s.GlobalPosition = head - d * 80f - d * 95f;
                        Tween t = s.CreateTween();
                        t.TweenProperty(s, "global_position", head - d * 95f, 0.07).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
                        t.TweenInterval(0.02);
                        t.TweenProperty(s, "modulate:a", 0f, 0.14);
                        FreeAfter(t, s);
                    }
                }
                // the impact star + shake when it lands
                Sprite2D star = new Sprite2D();
                star.Texture = Star(); star.Material = Additive(); star.ZIndex = 44;
                star.Modulate = new Color(1, 1, 1, 0);
                star.Scale = Vector2.One * 0.9f;
                layer.AddChildSafely(star);
                star.GlobalPosition = contact + new Vector2(-side * 12f, -12f);
                float big = last ? 1.5f : 1f;
                Tween st = star.CreateTween();
                st.TweenInterval(Lunge);
                st.TweenCallback(Callable.From(new Action(delegate
                {
                    star.Modulate = Colors.White;
                    NGame game = NGame.Instance;
                    if (game != null) { game.ScreenShake(last ? ShakeStrength.Medium : ShakeStrength.Weak, ShakeDuration.Short, 180f); }
                })));
                st.SetParallel(true);
                st.Chain().TweenProperty(star, "scale", Vector2.One * 3.4f * big, 0.16).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
                st.TweenProperty(star, "modulate:a", 0f, 0.16);
                st.Chain();
                FreeAfter(st, star);
            }
            catch (Exception ex) { GD.PrintErr("[Vegeta] Punisher Drive strike fx skipped: " + ex.Message); }
        }

        // Gogeta fades back in at his spot
        private static void Return(Sprite2D model)
        {
            try
            {
                if (model == null || !GodotObject.IsInstanceValid(model)) { return; }
                if (MoveCancelled(model)) { model.RemoveMeta("vegeta_gogeta_move_cancelled"); return; }
                Tween t = model.CreateTween();
                t.TweenProperty(model, "modulate:a", 1f, 0.12);
            }
            catch (Exception __caught1) { VegetaMod.VegetaCode.Characters.VegetaLog.Caught(__caught1, "VegetaGogetaPunisherDrive");
            }
        }
    }
}
