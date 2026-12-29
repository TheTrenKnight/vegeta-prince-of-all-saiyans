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
        private static Texture2D s_radial;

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
            ulong start = Time.GetTicksMsec();
            int hits = HitsNow(cardPlay, 3);
            for (int i = 0; i < hits; i++)
            {
                float hit = 0.45f + 0.10f * i;
                await Wait(hit - Since(start));
                if (foe.IsDead) { break; }
                await AtOnce(CommonActions.CardAttack(this, cardPlay, 1, null, null, null)).Execute(choiceContext);
            }
            await Wait(Boom - Since(start));
            if (CombatState != null) { await AtOnce(DamageCmd.Attack(DynamicVars["AllDamage"].BaseValue).FromVegetaCard(this, cardPlay)).TargetingAllOpponents(CombatState).Execute(choiceContext); }
            await Wait(Math.Max(0f, Length - Since(start)));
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
                float floorY = VegetaMod.VegetaCode.Presentation.VegetaKiScene.Floor(foeNode).Y;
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
                // back to front: the pillar of ki, rocks torn up in it, the wave, thrown rocks, the ki in the enemy, the blast, the
                // flash; then Gogeta with the light round him, on top of it all; his punches' impacts
                Sprite2D pillar = (Sprite2D)put(VegetaMeteorKi.Pillar(), 27);
                Polygon2D[] rising = new Polygon2D[20], debris = new Polygon2D[14];
                for (int i = 0; i < rising.Length; i++) { rising[i] = (Polygon2D)put(VegetaMeteorKi.Rock(i, 9f + 17f * Hash2(i, 4f)), 28); }
                Sprite2D wave = (Sprite2D)put(VegetaMeteorKi.Wave(), 28);
                for (int i = 0; i < debris.Length; i++) { debris[i] = (Polygon2D)put(VegetaMeteorKi.Rock(i, 8f + 10f * Hash2(i, 5f)), 28); }
                Node2D driven = put(new Node2D(), 28);
                Sprite2D inner = VegetaKiBall.On(driven, VegetaKiBall.Blue);
                Sprite2D blast = (Sprite2D)put(VegetaMeteorKi.Blast(), 28);
                Polygon2D flash = poly(new Color(0.75f, 0.9f, 1f, 0f), false, 28);
                List<Sprite2D> ghosts = new List<Sprite2D>();
                for (int i = 0; i < 3; i++) { ghosts.Add(copy(new Color(0.7f, 0.85f, 1f, 0), 29)); }
                Sprite2D rim = copy(Colors.White, 29);
                ShaderMaterial rimLight = VegetaMeteorKi.Rim();
                rim.Material = rimLight; rim.Visible = false;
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
                HideSprite(model, all);

                Vector2[] now = new Vector2[] { mid };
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
                    now[0] = pos;
                    float swell = Bump(t, 1.05f, 1.55f);
                    if (poses != null) { Show(actor, PoseAt(t) < 0 ? standTex : poses[PoseAt(t)], baseOffset); }
                    if (GodotObject.IsInstanceValid(actor)) { actor.GlobalPosition = pos + toModel; actor.GlobalScale = new Vector2(gscale.X * (1f + 0.06f * swell), gscale.Y * (1f + 0.04f * swell)); }
                    // the light round him: it comes up while he charges and stays through the pillar
                    float shine = t >= Boom ? 0f : (t >= 1.55f ? 0.9f : 0.5f * Win(t, 1.05f, 1.4f));
                    if (GodotObject.IsInstanceValid(rim) && GodotObject.IsInstanceValid(actor))
                    {
                        rim.Visible = shine > 0.01f;
                        rim.Texture = actor.Texture; rim.Offset = actor.Offset; rim.GlobalTransform = actor.GlobalTransform; rimLight.SetShaderParameter("fade", shine);
                        if (rim.Texture != null) { rimLight.SetShaderParameter("px", new Vector2(1f / rim.Texture.GetWidth(), 1f / rim.Texture.GetHeight())); }
                    }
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
                    if (t >= 0.05f && !shook[0]) { shook[0] = true; if (game != null) { game.ScreenShake(ShakeStrength.Weak, ShakeDuration.Short, 180f); } }
                    // ---- three punches + the upward kick
                    for (int i = 0; i < 4; i++)
                    {
                        float t0 = i < 3 ? 0.45f + 0.10f * i : 0.80f;
                        if (t >= t0 && !shook[1 + i]) { shook[1 + i] = true; if (game != null) { game.ScreenShake(i == 2 ? ShakeStrength.Strong : i == 3 ? ShakeStrength.Medium : ShakeStrength.Weak, ShakeDuration.Short, 180f); } }
                    }
                    // the ki inside the enemy: in on contact with the third punch, then swelling with his charge (no streams)
                    float ig = 0f;
                    if (t >= 0.65f)
                    {
                        ig = 0.55f + 0.1f * Mathf.Sin(t * 18f);
                        ig += 0.45f * (1f - Win(t, 0.65f, 0.85f));
                        ig += 0.35f * Win(t, 1.05f, 1.62f) + 0.5f * Win(t, 1.55f, 1.85f);
                    }
                    if (GodotObject.IsInstanceValid(driven)) { driven.GlobalPosition = chest; }
                    VegetaKiBall.Set(inner, t < 0.65f || t >= 1.55f ? 0f : (10f + 22f * ig) * (1f + 0.05f * Mathf.Sin(t * 40f)), Math.Min(ig, 1f) * 0.92f);
                    // ---- the pillar of ki light: huge, engulfing Gogeta too (he is drawn on top), up past the top of the screen
                    float pr = EaseOut(Win(t, 1.55f, 1.70f));
                    bool pon = t >= 1.55f && t < Boom + 0.25f;
                    float pfade = 1f - Win(t, Boom, Boom + 0.25f);
                    float by = floorY + 12f;
                    VegetaMeteorKi.SetPillar(pillar, new Vector2(body.X, by), by - topY, t, pr, pon ? pfade : 0f);
                    for (int i = 0; i < rising.Length; i++)
                    {
                        if (!GodotObject.IsInstanceValid(rising[i])) { continue; }
                        float u = t - 1.55f - 0.2f * Hash2(i, 6f);
                        rising[i].Visible = pon && u >= 0f;
                        rising[i].GlobalPosition = new Vector2(body.X + (Hash2(i, 1f) - 0.5f) * 1000f + Mathf.Sin(t * 6f + i) * 20f, floorY - 12f - 80f * Hash2(i, 2f) - (760f + 520f * Hash2(i, 9f)) * u);
                        rising[i].Rotation = t * 4f + i;
                    }
                    if (pon && t < Boom && t - lastRumble[0] > 0.12f) { lastRumble[0] = t; if (game != null) { game.ScreenShake(ShakeStrength.Weak, ShakeDuration.Short, 180f); } }
                    // ---- the detonation
                    float e2 = t - Boom;
                    bool don = e2 >= 0f;
                    VegetaMeteorKi.SetWave(wave, new Vector2(body.X, by), t, don ? e2 / 0.62f : 0f);
                    for (int i = 0; i < debris.Length; i++)
                    {
                        if (!GodotObject.IsInstanceValid(debris[i])) { continue; }
                        float high = (840f + 520f * Hash2(i, 3f)) * (e2 + 0.06f) - 1800f * e2 * e2;
                        debris[i].Visible = don && high > -40f && gone > 0f;
                        debris[i].GlobalPosition = new Vector2(body.X + ((float)i / debris.Length - 0.5f) * 2200f * (e2 + 0.10f), floorY - high);
                        debris[i].Rotation = t * 5f + i;
                    }
                    VegetaMeteorKi.SetBlast(blast, chest, 70f + 300f * EaseOut(Win(e2, 0f, 0.40f)), t, Math.Max(0f, (e2 - 0.20f) / 0.55f) * 1.5f, don ? 1f - Win(e2, 0.55f, 0.80f) : 0f);
                    if (GodotObject.IsInstanceValid(flash)) { flash.Polygon = Quad(new Vector2(body.X - 3000f, topY - 400f), new Vector2(body.X + 3000f, topY - 400f), new Vector2(body.X + 3000f, floorY + 900f), new Vector2(body.X - 3000f, floorY + 900f)); flash.Color = new Color(0.75f, 0.9f, 1f, don ? 0.45f * (1f - Win(e2, 0f, 0.22f)) : 0f); }
                    if (don && !shook[5]) { shook[5] = true; lastRumble[0] = t; if (game != null) { game.ScreenShake(ShakeStrength.Strong, ShakeDuration.Normal, 180f); } }
                    else if (shook[5] && e2 > 0.6f && t < 2.45f && t - lastRumble[0] > 0.3f) { lastRumble[0] = t; if (game != null) { game.ScreenShake(ShakeStrength.Weak, ShakeDuration.Short, 180f); } }
                }), 0f, Length, Length);
                VegetaMod.VegetaCode.Presentation.VegetaKiGogetaFx.Meteor(layer, model, foeNode, side, mid, model.ToGlobal(new Vector2(model.GetRect().GetCenter().X, model.GetRect().End.Y)), head, chest, now, all);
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
