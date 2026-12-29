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
using VegetaMod.VegetaCode.Presentation;

namespace VegetaMod.VegetaCode.Cards.Token
{
    public class VegetaGogetaSpiritFlare : VegetaGogetaCard
    {
        private const float Rise = 0.25f;
        private const float FadeA = 0.90f;
        private const float FadeB = 1.25f;
        private const float WaveT = 0.6f;
        private const float Length = 1.5f;
        private static Texture2D s_radial;
        private static Texture2D[] s_rocks;

        protected override IEnumerable<DynamicVar> CanonicalVars
        {
            get { return new DynamicVar[] { new DynamicVar("Stars", 4m), new BlockVar(6m, ValueProp.Move) }; }
        }

        public VegetaGogetaSpiritFlare()
            : base(1, CardType.Skill, TargetType.Self)
        {
        }

        protected override void OnUpgrade()
        {
        }

        protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
        {
            Creature me = Owner == null ? null : Owner.Creature;
            if (me == null) { return; }
            // his block pose while the pillar burns
            BlockPose(me, 0.85f);
            Play(me);
            await Wait(0.3f);
            await CommonActions.CardBlock(this, cardPlay);
            await PlayerCmd.GainStars(DynamicVars["Stars"].BaseValue, Owner);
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

        // a jagged rock (48 px): an irregular 7-9 corner polygon, dark brown, a dark outline and a lighter top edge
        private static Texture2D Rock(int seed)
        {
            if (s_rocks == null) { s_rocks = new Texture2D[3]; }
            int slot = seed % 3;
            if (s_rocks[slot] != null) { return s_rocks[slot]; }
            RandomNumberGenerator rng = new RandomNumberGenerator();
            rng.Seed = (ulong)seed;
            int n = rng.RandiRange(7, 9);
            Vector2[] pts = new Vector2[n];
            for (int i = 0; i < n; i++)
            {
                float ang = Mathf.Tau * i / n + rng.RandfRange(-0.25f, 0.25f);
                pts[i] = new Vector2(24, 24) + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * rng.RandfRange(12f, 22f);
            }
            Image img = Image.CreateEmpty(48, 48, false, Image.Format.Rgba8);
            img.Fill(new Color(0, 0, 0, 0));
            for (int y = 0; y < 48; y++)
            {
                for (int x = 0; x < 48; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                    if (!Geometry2D.IsPointInPolygon(p, pts)) { continue; }
                    bool edge = !Geometry2D.IsPointInPolygon(p + new Vector2(1.6f, 0), pts) || !Geometry2D.IsPointInPolygon(p - new Vector2(1.6f, 0), pts)
                        || !Geometry2D.IsPointInPolygon(p + new Vector2(0, 1.6f), pts) || !Geometry2D.IsPointInPolygon(p - new Vector2(0, 1.6f), pts);
                    bool top = !Geometry2D.IsPointInPolygon(p - new Vector2(0, 4f), pts);
                    Color c = edge ? new Color(0.08f, 0.05f, 0.04f) : top ? new Color(0.62f, 0.47f, 0.32f) : new Color(0.30f, 0.20f, 0.13f);
                    img.SetPixel(x, y, c);
                }
            }
            s_rocks[slot] = ImageTexture.CreateFromImage(img);
            return s_rocks[slot];
        }

        // ------------------------------------------------------------ the animation

        // one shared additive material
        private static CanvasItemMaterial s_additive;

        private static CanvasItemMaterial Additive()
        {
            if (s_additive == null) { s_additive = new CanvasItemMaterial(); s_additive.BlendMode = CanvasItemMaterial.BlendModeEnum.Add; }
            return s_additive;
        }

        private static float EaseOut(float x) { x = Mathf.Clamp(x, 0f, 1f); return 1f - (1f - x) * (1f - x); }
        private static float Win(float t, float a, float b) { return Mathf.Clamp((t - a) / (b - a), 0f, 1f); }
        private static float Frac(float x) { return x - Mathf.Floor(x); }

        private static Sprite2D Make(Texture2D tex, bool additive, Color col)
        {
            Sprite2D s = new Sprite2D();
            s.Texture = tex;
            if (additive) { s.Material = Additive(); }
            s.Modulate = col;
            return s;
        }

        private static void Play(Creature me)
        {
            try
            {
                NCombatRoom room = NCombatRoom.Instance;
                NCreature node = room == null ? null : room.GetCreatureNode(me);
                NCreatureVisuals visuals = node == null ? null : node.Visuals;
                Sprite2D model = visuals == null ? null : visuals.GetNodeOrNull<Sprite2D>(new NodePath("StaticModel"));
                Node front = room == null ? null : room.CombatVfxContainer;
                if (model == null || model.Texture == null || front == null) { return; }
                Node behind = model.GetParent();
                if (behind == null) { return; }
                VegetaKiSfx.Play(me, "gogeta_spirit_flare");
                Rect2 r = model.GetRect();
                Vector2 feet = model.ToGlobal(new Vector2(r.GetCenter().X, r.End.Y)) + new Vector2(0, -8f);

                List<Node2D> all = new List<Node2D>();
                // behind Gogeta, back to front: the light on everything, the ki waves along the floor, the flames, the rocks
                Func<Node2D, Node2D> under = delegate (Node2D n) { behind.AddChild(n); behind.MoveChild(n, model.GetIndex()); all.Add(n); return n; };
                Sprite2D light = (Sprite2D)under(Make(Radial(), true, new Color(1f, 0.45f, 0.06f, 0)));
                Sprite2D[] waves = new Sprite2D[3];
                for (int i = 0; i < 3; i++) { waves[i] = (Sprite2D)under(VegetaKiMoves.Ring(null, VegetaKiMoves.Fire)); }
                Sprite2D flames = (Sprite2D)under(VegetaKiMoves.Flames(null));
                List<Sprite2D> rocks = new List<Sprite2D>();
                for (int i = 0; i < 8; i++) { rocks.Add((Sprite2D)under(Make(Rock(7 + i % 3), false, new Color(1, 1, 1, 0)))); }
                // in front: the gold flash
                Sprite2D flash = Make(Radial(), true, new Color(1f, 0.9f, 0.6f, 0));
                flash.ZIndex = 45;
                front.AddChildSafely(flash);
                all.Add(flash);

                bool[] shook = new bool[3];
                Tween tw = behind.CreateTween();
                tw.TweenMethod(Callable.From<float>(delegate (float t)
                {
                    float rise = EaseOut(Win(t, 0f, Rise));
                    float on = 1f - Win(t, FadeA, FadeB);
                    float fl = Win(t, 0f, 0.3f);
                    if (GodotObject.IsInstanceValid(flash)) { flash.GlobalPosition = feet + new Vector2(0, -180f); flash.GlobalScale = Vector2.One * Mathf.Lerp(0.5f, 3f, EaseOut(fl)) * 2f; flash.Modulate = new Color(1f, 0.9f, 0.6f, 0.9f * (1f - fl)); }
                    if (GodotObject.IsInstanceValid(light)) { light.GlobalPosition = feet + new Vector2(0, -150f); light.GlobalScale = Vector2.One * 12f; light.Modulate = new Color(1f, 0.45f, 0.06f, 0.30f * on * rise); }
                    VegetaKiMoves.SetFlames(flames, feet + new Vector2(0, 14f), t, rise, on);
                    for (int i = 0; i < waves.Length; i++)
                    {
                        float t0 = 0.15f + i * 0.2f;
                        float p = Win(t, t0, t0 + WaveT);
                        bool alive = t >= t0 && p < 1f;
                        if (alive && !shook[i]) { shook[i] = true; NGame game = NGame.Instance; if (game != null) { game.ScreenShake(ShakeStrength.Weak, ShakeDuration.Short, 180f); } }
                        float r2 = 77f + 1270f * EaseOut(p);
                        VegetaKiMoves.SetRing(waves[i], feet, new Vector2(r2, r2 * 0.2f), t + t0, alive ? Mathf.Pow(1f - p, 0.7f) : 0f, 1.1f);
                    }
                    for (int i = 0; i < rocks.Count; i++)
                    {
                        Sprite2D rk = rocks[i];
                        if (!GodotObject.IsInstanceValid(rk)) { continue; }
                        float k = (float)i / rocks.Count;
                        float u = t - (0.1f + k * 0.3f);
                        float x = feet.X + (k - 0.5f) * 600f + (i % 2 == 0 ? 80f : -80f);
                        rk.GlobalPosition = new Vector2(x + Mathf.Sin(u * 2f + i) * 12f, feet.Y - 4f - Mathf.Max(u, 0f) * 2f * (110f + 80f * Frac(k * 7f)));
                        float sz = (0.5f + 0.6f * Frac(k * 3.7f)) * 2f;
                        rk.GlobalScale = Vector2.One * sz;
                        rk.Rotation = i * 0.9f + Mathf.Max(u, 0f) * (i % 2 == 0 ? 1.2f : -1.5f);
                        rk.Modulate = new Color(1, 1, 1, u < 0f ? 0f : 0.95f * (1f - Win(t, FadeA, FadeB + 0.2f)));
                    }
                }), 0f, Length, Length);
                tw.TweenCallback(Callable.From(new Action(delegate { foreach (Node2D n in all) { if (GodotObject.IsInstanceValid(n)) { n.QueueFreeSafely(); } } })));
            }
            catch (Exception ex) { GD.PrintErr("[Vegeta] Spirit Flare fx skipped: " + ex.Message); }
        }
    }
}
