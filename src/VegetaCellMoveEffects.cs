using System;
using System.Collections.Generic;
using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Vfx;
using MegaCrit.Sts2.Core.Nodes.Vfx.Utilities;
using VegetaMod.VegetaCode.Cards;
using VegetaMod.VegetaCode.Presentation;

namespace VegetaMod.VegetaCode.Monsters.Cell
{
    // The Cell redesign's new effects.
    public static class VegetaCellMoveEffects
    {
        private static GradientTexture2D s_glow;
        private static GradientTexture2D s_ring;

        // the inflation state, so Explode can stop it (one Cell at a time)
        private static Tween s_pulse;

        // ------------------------------------------------------------ shared pieces
        private static Node Layer()
        {
            NCombatRoom room = NCombatRoom.Instance;
            return room == null ? null : room.CombatVfxContainer;
        }

        private static NCreature NodeOf(Creature c)
        {
            NCombatRoom room = NCombatRoom.Instance;
            return room == null || c == null ? null : room.GetCreatureNode(c);
        }

        private static GradientTexture2D Radial(float[] offsets, Color[] colors)
        {
            Gradient g = new Gradient();
            g.Offsets = offsets;
            g.Colors = colors;
            GradientTexture2D t = new GradientTexture2D();
            t.Gradient = g;
            t.Fill = GradientTexture2D.FillEnum.Radial;
            t.FillFrom = new Vector2(0.5f, 0.5f);
            t.FillTo = new Vector2(1f, 0.5f);
            t.Width = 256;
            t.Height = 256;
            return t;
        }

        // one shared additive material

        // a point on Cell's standing picture (centred, 1086 x 1448), as a screen position
        private static Vector2 OnBody(Sprite2D s, float x, float y)
        {
            Vector2 local = new Vector2(s.FlipH ? -x : x, y) + s.Offset;
            return s.ToGlobal(local);
        }

        private static Vector2 BodyCenter(Creature c)
        {
            NCreature n = NodeOf(c);
            return n == null ? Vector2.Zero : n.VfxSpawnPosition;
        }

        // white flash on a sprite: x3 for 0.1 s back to white
        private static void HitFlash(Sprite2D s)
        {
            if (s == null) { return; }
            s.Modulate = new Color(3f, 3f, 3f, s.Modulate.A);
            Tween t = s.CreateTween();
            t.TweenProperty(s, "modulate", new Color(1f, 1f, 1f, s.Modulate.A), 0.1);
        }

        // ------------------------------------------------------------ Tail Drain
        public static void TailDrain(Creature boss, Creature from)
        {
            try
            {
                Node layer = Layer();
                Sprite2D s = VegetaCellStage.ModelSprite(boss);
                if (layer == null || s == null || NodeOf(from) == null) { return; }
                VegetaKiCellFx.Drain(layer, s, BodyCenter(from));
            }
            catch (Exception ex) { GD.PrintErr("[Vegeta][Cell] Tail Drain fx failed: " + ex.Message); }
        }

        // ------------------------------------------------------------ Solar Flare
        public static void SolarFlare(Creature boss)
        {
            try
            {
                Node layer = Layer();
                Sprite2D s = VegetaCellStage.ModelSprite(boss);
                if (layer == null || s == null) { return; }
                VegetaKiCellFx.Flare(layer, s);
            }
            catch (Exception ex) { GD.PrintErr("[Vegeta][Cell] Solar Flare fx failed: " + ex.Message); }
        }

        // ------------------------------------------------------------ Self-Destruct His real sprite is hidden and a stand-in with
        // the inflated picture takes its place: feet on the same spot, 0.72 of his standing height, growing to 1.06x (turn 1) and
        // 1.16x (turn 2) with a hot pulse.
        private const string FatArt = "res://Vegeta/Images/Cell/cell_self_destruct.png";
        private const float FatHeight = 0.72f;
        private static Sprite2D s_fat;
        private static Vector2 s_fatBase = Vector2.Zero;

        public static void Inflate(Creature boss, int stage)
        {
            try
            {
                Node layer = Layer();
                Node2D root = VegetaCellStage.ModelRoot(boss);
                Sprite2D s = VegetaCellStage.ModelSprite(boss);
                Texture2D fatTex = Load(FatArt);
                if (layer == null || root == null || s == null || fatTex == null) { return; }
                if (s_fat == null || !GodotObject.IsInstanceValid(s_fat))
                {
                    // his standing picture's feet, in the model root's space (the sprite is centred)
                    float standH = (s.Texture == null ? 1448f : s.Texture.GetHeight()) * Math.Abs(s.Scale.Y);
                    Vector2 center = s.Position + VegetaCellSemiMoves.RestOffset(s) * s.Scale;
                    float k = standH * FatHeight / fatTex.GetHeight();
                    s_fatBase = new Vector2(k, k);
                    s_fat = new Sprite2D();
                    s_fat.Texture = fatTex;
                    s_fat.Centered = false;
                    s_fat.Offset = new Vector2(-fatTex.GetWidth() / 2f, -fatTex.GetHeight());   // origin = bottom middle, so it grows upward
                    s_fat.ZIndex = s.ZIndex;
                    s_fat.Scale = s_fatBase;
                    root.AddChild(s_fat);
                    s_fat.Position = new Vector2(center.X, center.Y + standH / 2f);
                    s.Visible = false;
                }
                float grow = stage <= 1 ? 1.06f : 1.16f;
                Tween gt = s_fat.CreateTween();
                gt.TweenProperty(s_fat, "scale", s_fatBase * grow, 1.2).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
                // the hot pulse loops until Explode: 3 Hz orange, then 6 Hz red-white
                if (s_pulse != null && s_pulse.IsValid()) { s_pulse.Kill(); }
                float half = stage <= 1 ? 1f / 6f : 1f / 12f;
                Color hot = stage <= 1 ? new Color(1f, 0.72f, 0.5f) : new Color(1.35f, 0.85f, 0.7f);
                s_pulse = s_fat.CreateTween().SetLoops();
                s_pulse.TweenProperty(s_fat, "modulate", hot, half).SetTrans(Tween.TransitionType.Sine);
                s_pulse.TweenProperty(s_fat, "modulate", Colors.White.Lerp(hot, 0.35f), half).SetTrans(Tween.TransitionType.Sine);
                VegetaKiCellFx.Swell(layer, s, s_fat, stage);
            }
            catch (Exception ex) { GD.PrintErr("[Vegeta][Cell] Self-Destruct inflate fx failed: " + ex.Message); }
        }

        public static void Explode(Creature boss)
        {
            try
            {
                Node layer = Layer();
                Sprite2D s = VegetaCellStage.ModelSprite(boss);
                if (s_pulse != null && s_pulse.IsValid()) { s_pulse.Kill(); }
                s_pulse = null;
                VegetaKiCellFx.SwellEnd();
                if (s_fat != null && GodotObject.IsInstanceValid(s_fat)) { s_fat.QueueFreeSafely(); }
                s_fat = null;
                if (s != null) { s.Visible = false; }
                if (layer == null) { return; }
                VegetaKiCellFx.Blast(layer, s);
            }
            catch (Exception ex) { GD.PrintErr("[Vegeta][Cell] Self-Destruct explosion fx failed: " + ex.Message); }
        }

        public static void Reform(Creature boss)
        {
            try
            {
                Node layer = Layer();
                Sprite2D s = VegetaCellStage.ModelSprite(boss);
                if (s_fat != null && GodotObject.IsInstanceValid(s_fat)) { s_fat.QueueFreeSafely(); }
                s_fat = null;
                if (s == null) { return; }
                s.Visible = true;
                s.Modulate = new Color(1f, 1f, 1f, 0f);
                Tween t = s.CreateTween();
                t.TweenProperty(s, "modulate:a", 1f, 0.18);
                if (layer == null) { return; }
                VegetaKiCellFx.Reform(layer, s);
            }
            catch (Exception ex) { GD.PrintErr("[Vegeta][Cell] Self-Destruct reform fx failed: " + ex.Message); }
        }

        // ------------------------------------------------------------ Regeneration
        public static void Regeneration(Creature boss)
        {
            try
            {
                Node layer = Layer();
                Sprite2D s = VegetaCellStage.ModelSprite(boss);
                if (layer == null || s == null) { return; }
                VegetaKiCellFx.Heal(layer, s);
                Tween st = s.CreateTween();
                st.TweenProperty(s, "modulate", Colors.White.Lerp(new Color(0.85f, 1.30f, 0.88f), 0.7f), 0.5).SetTrans(Tween.TransitionType.Sine);
                st.TweenProperty(s, "modulate", Colors.White, 0.5).SetTrans(Tween.TransitionType.Sine);
            }
            catch (Exception ex) { GD.PrintErr("[Vegeta][Cell] Regeneration fx failed: " + ex.Message); }
        }

        // ------------------------------------------------------------ Solar Kamehameha pushed back Cell in his fire pose fires his
        // real Solar Kamehameha picture; each player's beam is the same picture mirrored and recoloured purple.
        private const string FireArt = "res://Vegeta/Images/Cell/cell_kame_fire.png";
        private const float ClashR1 = 150f, ClashOrb = 34f;

        private static Texture2D Load(string path)
        {
            return ResourceLoader.Exists(path, "") ? ResourceLoader.Load<Texture2D>(path, null, ResourceLoader.CacheMode.Reuse) : null;
        }

        private static Node2D ClashBeam(Node layer)
        {
            Node2D b = new Node2D(); b.Name = "VegetaCellClashBeam"; b.ZIndex = 24;
            layer.AddChildSafely(b);
            return b;
        }

        // one side's beam from <from> as far as <to>
        private static void ClashStretch(Node2D b, string path, float t, Vector2 from, Vector2 to, float fade)
        {
            if (!GodotObject.IsInstanceValid(b)) { return; }
            Vector2 way = to - from;
            VegetaStripBeams.Smooth(b, path, t, from, way.LengthSquared() < 1f ? Vector2.Left : way.Normalized(), Math.Max(way.Length(), 1f), 2600f, ClashR1, fade, ClashOrb, VegetaStripBeams.Hands);
        }

        public static void PushBack(Creature boss, IEnumerable<Creature> players)
        {
            try
            {
                Node layer = Layer();
                Node2D root = VegetaCellStage.ModelRoot(boss);
                Sprite2D s = VegetaCellStage.ModelSprite(boss);
                Texture2D fire = Load(FireArt);
                if (layer == null || root == null || s == null || fire == null) { return; }
                List<Vector2> mouths = new List<Vector2>();
                foreach (Creature p in players) { if (p != null && p.IsAlive && NodeOf(p) != null) { mouths.Add(BodyCenter(p) + new Vector2(36f, -12f)); } }
                if (mouths.Count == 0) { return; }
                Vector2 mid = Vector2.Zero;
                foreach (Vector2 m in mouths) { mid += m; }
                mid /= mouths.Count;
                // fire pose for the whole clash, then back to standing
                Texture2D stand = VegetaCellSemiMoves.Standing(s);
                s.Texture = fire;
                Vector2 home = root.Position;
                Node2D cellBeam = ClashBeam(layer);
                List<Node2D> ours = new List<Node2D>();
                foreach (Vector2 m in mouths) { ours.Add(ClashBeam(layer)); }
                ShaderMaterial clashPaint = VegetaChargeOrb.Paint(VegetaKiBall.White, 1.2f);
                Sprite2D clash = VegetaChargeOrb.Make("VegetaCellClash", clashPaint);
                clash.ZIndex = 27;
                VegetaChargeOrb.Rays(clashPaint, 0f);
                layer.AddChildSafely(clash);
                bool flashed = false;
                Tween t = layer.CreateTween();
                t.TweenMethod(Callable.From<float>(delegate (float time)
                {
                    if (!GodotObject.IsInstanceValid(s) || !GodotObject.IsInstanceValid(root)) { return; }
                    float r = Mathf.Clamp((time - 1f) / 0.15f, 0f, 1f);
                    float back = Mathf.Clamp((time - 1.15f) / 0.25f, 0f, 1f);
                    float push = (1f - (1f - r) * (1f - r)) - back * back * (3f - 2f * back);
                    root.Position = home + new Vector2(60f * push, 0f);
                    Vector2 hands = OnBody(s, VegetaStripBeams.HandsAt.X, VegetaStripBeams.HandsAt.Y) + Vector2.Left * (ClashOrb * 0.62f);
                    Vector2 start = mid.Lerp(hands, 0.35f);
                    float u = Mathf.Clamp((time - 0.3f) / 0.7f, 0f, 1f);
                    u = u * u * (3f - 2f * u);
                    Vector2 contact = start.Lerp(hands, u);
                    if (GodotObject.IsInstanceValid(cellBeam))
                    {
                        cellBeam.Visible = time < 1f && hands.DistanceTo(contact) > 8f;
                        ClashStretch(cellBeam, VegetaStripBeams.Blue, time, hands, contact, 1f);
                    }
                    Vector2 reach = time < 1f ? contact : hands;
                    float a = 1f - Mathf.Clamp((time - 1f) / 0.3f, 0f, 1f);
                    for (int i = 0; i < ours.Count; i++)
                    {
                        ClashStretch(ours[i], VegetaStripBeams.Purple, time + 1.7f * i, mouths[i], reach, a);
                    }
                    if (GodotObject.IsInstanceValid(clash))
                    {
                        float left = time < 1f ? 1f : 1f - Mathf.Clamp((time - 1f) / 0.2f, 0f, 1f);
                        clash.Visible = left > 0f;
                        VegetaChargeOrb.Place(clash, clashPaint, contact, 74f * (1f + 0.10f * (float)Math.Sin(time * 40f)), time, 1f, left);
                    }
                    if (!flashed && time >= 1f) { flashed = true; HitFlash(s); }
                }), 0f, 1.7f, 1.7);
                t.TweenCallback(Callable.From(new Action(delegate
                {
                    if (GodotObject.IsInstanceValid(root)) { root.Position = home; }
                    if (GodotObject.IsInstanceValid(s) && s.Texture == fire && stand != null) { s.Texture = stand; }
                    if (GodotObject.IsInstanceValid(cellBeam)) { cellBeam.QueueFreeSafely(); }
                    foreach (Node2D o in ours) { if (GodotObject.IsInstanceValid(o)) { o.QueueFreeSafely(); } }
                    if (GodotObject.IsInstanceValid(clash)) { clash.QueueFreeSafely(); }
                })));
            }
            catch (Exception ex) { GD.PrintErr("[Vegeta][Cell] beam push-back fx failed: " + ex.Message); }
        }
    }
}
