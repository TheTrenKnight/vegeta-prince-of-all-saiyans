using System;
using System.Threading;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Vfx.Utilities;
using MegaCrit.Sts2.Core.ValueProps;
using VegetaMod.VegetaCode.Powers;
using VegetaMod.VegetaCode.Cards;

namespace VegetaMod.VegetaCode.Presentation
{
    // The Great Ape transformation.
    public static class VegetaGreatApeTransform
    {
        private const float Length = 2.3f;
        private const float Reveal = 1.45f;
        // from another form the old form's removal (its Wears Off texts) can outlast the overlay: the reveal then showed his OLD
        // form for ~0.4 s before the Great Ape.
        private const float MaxWait = 2.5f;
        private const string ApePath = "res://Vegeta/Images/Charui/vegeta_combat_model_great_ape.png";
        private static GradientTexture2D s_moon, s_moonGlow, s_red, s_ring, s_flash, s_dust;
        private static CanvasItemMaterial s_add;

        public static async Task FormPlay(CardModel card, PlayerChoiceContext ctx, CardPlay cardPlay)
        {
            Creature me = card == null || card.Owner == null ? null : card.Owner.Creature;
            bool wasApe = me != null && me.HasPower<VegetaGreatApePower>();
            ulong began = Time.GetTicksMsec();
            bool moon = !wasApe && me != null && !me.IsDead && VegetaTransformScene.Begin(me, VegetaTransformScene.Card);
            Run run = moon || wasApe || me == null || me.IsDead ? null : Start(me);
            // the full moon's sound starts in the scene itself (VegetaTransformScene.ApeClock)
            if (run != null) { VegetaMod.VegetaCode.Presentation.VegetaKiSfx.Play(me, "vegeta_great_ape_form"); }
            await VegetaCardsFearPowerBallGreatApe.GreatApePlay(card, ctx, cardPlay);
            if (me != null && !me.IsDead && me.HasPower<VegetaGreatApePower>())
            {
                await CreatureCmd.GainBlock(me, 2m, ValueProp.Unpowered, null, false);
            }
            if (moon && (me.IsDead || !me.HasPower<VegetaGreatApePower>())) { VegetaTransformScene.Cut(me); return; }
            if (run == null && !moon) { return; }
            if (me == null || me.IsDead || !me.HasPower<VegetaGreatApePower>()) { Cancel(run); return; }
            float left = Reveal + 0.05f - (Time.GetTicksMsec() - began) / 1000f;
            if (left > 0f) { await Cmd.CustomScaledWait(left, left, false, default(CancellationToken)); }
        }

        private sealed class Run
        {
            public ulong Started;
            public Sprite2D Real;
            public Creature Me;
            public float Held;
            public Node2D Root;
            public Sprite2D Veg, Ape, Moon, MoonGlow, Eyes, Ring, Flash;
            public Sprite2D[] Dust;
            public Vector2 Feet;
            public float S, F, Side;
            public bool Done, Shook;
        }

        private static float[] F3(float a, float b, float c) { float[] r = new float[3]; r[0] = a; r[1] = b; r[2] = c; return r; }
        private static float[] F4(float a, float b, float c, float d) { float[] r = new float[4]; r[0] = a; r[1] = b; r[2] = c; r[3] = d; return r; }

        private static GradientTexture2D Grad(float[] at, Color[] cols)
        {
            Gradient g = new Gradient();
            g.Offsets = at; g.Colors = cols;
            GradientTexture2D t = new GradientTexture2D();
            t.Gradient = g; t.Fill = GradientTexture2D.FillEnum.Radial;
            t.FillFrom = new Vector2(0.5f, 0.5f); t.FillTo = new Vector2(1f, 0.5f); t.Width = 256; t.Height = 256;
            return t;
        }

        private static void Textures()
        {
            if (s_moon != null) { return; }
            s_moonGlow = Grad(F3(0f, 0.3f, 1f), new Color[] { new Color(0.85f, 0.92f, 1f, 0.7f), new Color(0.7f, 0.8f, 1f, 0.25f), new Color(0.6f, 0.7f, 1f, 0f) });
            s_moon = Grad(F4(0f, 0.82f, 0.9f, 1f), new Color[] { new Color(1f, 1f, 1f, 1f), new Color(0.86f, 0.92f, 1f, 1f), new Color(0.8f, 0.88f, 1f, 0.5f), new Color(0.8f, 0.88f, 1f, 0f) });
            s_dust = Grad(F3(0f, 0.5f, 1f), new Color[] { new Color(0.75f, 0.68f, 0.58f, 0.8f), new Color(0.7f, 0.62f, 0.52f, 0.4f), new Color(0.7f, 0.62f, 0.52f, 0f) });
            s_red = Grad(F3(0f, 0.4f, 1f), new Color[] { new Color(1f, 0.3f, 0.2f, 1f), new Color(1f, 0.1f, 0.05f, 0.6f), new Color(1f, 0f, 0f, 0f) });
            s_ring = Grad(F4(0f, 0.7f, 0.85f, 1f), new Color[] { new Color(1f, 0.3f, 0.2f, 0f), new Color(1f, 0.3f, 0.2f, 0f), new Color(1f, 0.55f, 0.4f, 1f), new Color(1f, 0.3f, 0.2f, 0f) });
            s_flash = Grad(F3(0f, 0.5f, 1f), new Color[] { new Color(1f, 0.95f, 0.9f, 1f), new Color(1f, 0.5f, 0.4f, 0.5f), new Color(1f, 0.3f, 0.2f, 0f) });
            s_add = new CanvasItemMaterial(); s_add.BlendMode = CanvasItemMaterial.BlendModeEnum.Add;
        }

        private static Sprite2D Add(Node2D root, Texture2D tex, bool additive, int z)
        {
            Sprite2D s = new Sprite2D(); s.Texture = tex; s.ZIndex = z; s.Visible = false;
            s.TextureFilter = CanvasItem.TextureFilterEnum.LinearWithMipmaps;
            if (additive) { s.Material = s_add; }
            root.AddChild(s);
            return s;
        }

        private static Run Start(Creature me)
        {
            try
            {
                NCombatRoom room = NCombatRoom.Instance;
                NCreature node = room == null ? null : room.GetCreatureNode(me);
                Sprite2D model = node == null || node.Visuals == null ? null : node.Visuals.GetNodeOrNull<Sprite2D>(new NodePath("StaticModel"));
                Node layer = room == null ? null : room.CombatVfxContainer;
                if (model == null || model.Texture == null || layer == null || !ResourceLoader.Exists(ApePath, "")) { return null; }
                Textures();
                Run r = new Run();
                r.Started = Time.GetTicksMsec();
                r.Real = model;
                r.Me = me;
                r.S = Mathf.Abs(model.GlobalScale.Y);
                r.F = r.S / 0.176f * 2f;
                r.Side = model.GlobalScale.X < 0f != model.FlipH ? -1f : 1f;
                r.Feet = model.ToGlobal(model.Offset + new Vector2(0f, model.Texture.GetHeight() / 2f));
                r.Root = new Node2D(); r.Root.ZIndex = 30; layer.AddChildSafely(r.Root);
                r.MoonGlow = Add(r.Root, s_moonGlow, true, 0);
                r.Moon = Add(r.Root, s_moon, false, 1);
                r.Veg = Add(r.Root, model.Texture, false, 2); r.Veg.FlipH = model.FlipH;
                r.Ape = Add(r.Root, ResourceLoader.Load<Texture2D>(ApePath, null, ResourceLoader.CacheMode.Reuse), false, 3); r.Ape.FlipH = model.FlipH;
                r.Dust = new Sprite2D[8];
                for (int i = 0; i < 8; i++) { r.Dust[i] = Add(r.Root, s_dust, false, 4); }
                r.Eyes = Add(r.Root, s_red, true, 5);
                r.Ring = Add(r.Root, s_ring, true, 6);
                r.Flash = Add(r.Root, s_flash, true, 7);
                model.Modulate = new Color(model.Modulate.R, model.Modulate.G, model.Modulate.B, 0f);
                Tween tw = r.Root.CreateTween();
                tw.TweenMethod(Callable.From<float>(delegate (float t) { Draw(r, t); }), 0f, Length + MaxWait, Length + MaxWait);
                tw.TweenCallback(Callable.From(new Action(delegate { Finish(r); })));
                // safety net: his sprite comes back even if the tween never finishes
                SceneTree tree = Engine.GetMainLoop() as SceneTree;
                if (tree != null) { tree.CreateTimer(Length + MaxWait + 3f, true, false, false).Timeout += delegate { Finish(r); }; }
                return r;
            }
            catch (Exception ex)
            {
                GD.PrintErr("[Vegeta] Great Ape transformation skipped: " + ex.Message);
                return null;
            }
        }

        private static float Win(float t, float a, float b) { return Mathf.Clamp((t - a) / (b - a), 0f, 1f); }
        private static float Bump(float t, float a, float b) { return Mathf.Sin(Win(t, a, b) * Mathf.Pi); }
        private static float EaseOut(float x) { x = Mathf.Clamp(x, 0f, 1f); return 1f - (1f - x) * (1f - x); }

        // one of his 2048 px pictures at k x his size, feet on his feet (the overlay is in screen space)
        private static void Stand(Run r, Sprite2D s, float k)
        {
            s.GlobalScale = new Vector2(r.S * k * (r.Real.GlobalScale.X < 0f ? -1f : 1f), r.S * k);
            s.GlobalPosition = r.Feet - new Vector2(0f, s.Texture.GetHeight() / 2f * r.S * k);
        }

        private static void Glow(Sprite2D s, Vector2 at, float scale, float alpha)
        {
            s.Visible = alpha > 0.001f;
            s.GlobalPosition = at; s.GlobalScale = Vector2.One * scale;
            s.Modulate = new Color(1f, 1f, 1f, alpha);
        }

        private static bool Ready(Run r)
        {
            // the power alone is not enough: his sprite is swapped a moment after it arrives, so wait for the Great Ape picture
            // itself on his real sprite
            if (r.Me == null || r.Me.IsDead) { return true; }
            if (!r.Me.HasPower<VegetaGreatApePower>()) { return false; }
            Texture2D tex = GodotObject.IsInstanceValid(r.Real) ? r.Real.Texture : null;
            return tex != null && tex.ResourcePath == ApePath;
        }

        private static void Draw(Run r, float tRaw)
        {
            if (r.Done || !GodotObject.IsInstanceValid(r.Root) || !GodotObject.IsInstanceValid(r.Real)) { return; }
            try
            {
                float t = tRaw - r.Held;
                if (t > Reveal - 0.02f && r.Held < MaxWait && !Ready(r)) { r.Held = tRaw - (Reveal - 0.02f); t = Reveal - 0.02f; }
                if (t >= Length) { Finish(r); return; }
                float F = r.F;
                float amp = 0f;
                // the moon
                float mo = Win(t, 0f, 0.3f) * (1f - Win(t, 1.6f, 2.2f));
                Vector2 moonAt = r.Feet + new Vector2(120f * r.Side, -360f) * F;
                Glow(r.MoonGlow, moonAt, (1.1f + 0.08f * Mathf.Sin(t * 9f)) * F, mo);
                Glow(r.Moon, moonAt, 0.22f * F, mo);
                // Vegeta: heartbeats, swelling, darkening
                float beat = 0f;
                for (int b = 0; b < 3; b++) { beat = Math.Max(beat, Bump(t, 0.30f + 0.2f * b, 0.42f + 0.2f * b)); }
                float k = 1f;
                if (t >= 0.3f) { k = Mathf.Lerp(1f, 1.15f, EaseOut(Win(t, 0.3f, 0.9f))); }
                if (t >= 0.9f) { k = Mathf.Lerp(1.15f, 1.35f, EaseOut(Win(t, 0.9f, 1.3f))); }
                float dark = Win(t, 0.9f, 1.25f);
                r.Veg.Visible = t < 1.32f;
                Stand(r, r.Veg, k);
                Color vc = new Color(1f + 1.3f * beat, 1f - 0.5f * beat, 1f - 0.55f * beat, 1f).Lerp(new Color(0.16f, 0.09f, 0.05f, 1f), dark);
                vc.A = 1f - Win(t, 1.15f, 1.32f);
                r.Veg.Modulate = vc;
                // the Great Ape over him, then handing over to his real sprite
                float ak = Mathf.Lerp(1.35f, 1.5f, EaseOut(Win(t, 1.3f, 1.45f)));
                r.Ape.Visible = t >= 1.0f;
                Stand(r, r.Ape, ak);
                Color ac = t < 1.3f ? new Color(0.16f, 0.09f, 0.05f).Lerp(new Color(1f, 1f, 1f), Win(t, 1.12f, 1.3f)) : new Color(1f, 1f, 1f);
                ac.A = Win(t, 1.0f, 1.12f) * (1f - Win(t, Reveal, Reveal + 0.2f));
                r.Ape.Modulate = ac;
                float real = Win(t, Reveal, Reveal + 0.2f);
                r.Real.Modulate = new Color(r.Real.Modulate.R, r.Real.Modulate.G, r.Real.Modulate.B, real);
                // red eyes
                Vector2 head = t < 1.3f ? r.Feet + new Vector2(6f * k * r.Side * F, -2048f * r.S * k * 0.79f) : r.Feet + new Vector2(14f * r.Side * F, -2048f * r.S * ak * 0.72f);
                Glow(r.Eyes, head, (0.045f + 0.04f * beat + 0.05f * Win(t, 0.9f, 1.3f)) * F, Win(t, 0.35f, 0.5f) * (1f - Win(t, 1.6f, 2.0f)));
                // tremble, dust, the roar
                if (t >= 0.3f && t < 1.3f) { amp = (1.5f + 4f * Win(t, 0.3f, 1.3f)) * F * 0.5f; }
                r.Root.Position = new Vector2(Mathf.Sin(t * 70f), Mathf.Cos(t * 53f)) * amp;
                for (int i = 0; i < r.Dust.Length; i++)
                {
                    float side = i % 2 == 0 ? -1f : 1f;
                    float u = Win(t, 0.95f + 0.04f * i, 1.7f + 0.04f * i);
                    Glow(r.Dust[i], r.Feet + new Vector2(side * (30f + 90f * u + 10f * i), -6f - 18f * u) * F, (0.15f + 0.35f * u) * F, u <= 0f || u >= 1f ? 0f : 0.85f * (1f - u));
                }
                float rr = Win(t, 1.3f, 1.75f);
                Glow(r.Ring, head, (0.3f + 2.6f * rr) * F, rr <= 0f || rr >= 1f ? 0f : 1f - rr);
                float f = Bump(t, 1.25f, 1.55f);
                Glow(r.Flash, r.Feet + new Vector2(0f, -120f) * F, (0.8f + 0.9f * f) * F, 0.85f * f);
                if (t >= 1.3f && !r.Shook)
                {
                    r.Shook = true;
                    NGame game = NGame.Instance;
                    if (game != null) { game.ScreenShake(ShakeStrength.Strong, ShakeDuration.Short, 180f); }
                }
            }
            catch (Exception ex)
            {
                GD.PrintErr("[Vegeta] Great Ape transformation frame failed: " + ex.Message);
                Finish(r);
            }
        }

        private static void Finish(Run r)
        {
            if (r == null || r.Done) { return; }
            r.Done = true;
            if (GodotObject.IsInstanceValid(r.Real)) { r.Real.Modulate = new Color(r.Real.Modulate.R, r.Real.Modulate.G, r.Real.Modulate.B, 1f); }
            if (GodotObject.IsInstanceValid(r.Root)) { r.Root.QueueFreeSafely(); }
        }

        private static void Cancel(Run r) { Finish(r); }
    }
}