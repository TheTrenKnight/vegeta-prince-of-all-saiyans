using System;
using System.Collections.Generic;
using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Vfx.Utilities;
using VegetaMod.VegetaCode.Cards;
using VegetaMod.VegetaCode.Presentation;

namespace VegetaMod.VegetaCode.Monsters.Cell
{
    // Perfect Cell's moves posed + Super Perfect Cell's Finger Beam.
    // - Special Beam Cannon: hand up 0.10, arm out 0.35, spark 0.60, fire 0.85 (the thin gold beam + spiral from the drawn burst at
    //   his fingertip, aimed at the player), recovery 1.60, standing 1.85.
    // - Big Bang Attack: arms out 0.10, the blue ball at his chest 0.35, overhead 0.70, thrown 1.00, follow-through 1.20, standing
    //   1.55; the ball arcs over (1.20-1.55) to the marked player and lands on the ball drawn in the game's spinning target marker,
    //   which appears then.
    // - Big Bang Impact: crouch 0.10, leap 0.30 (he arcs over to beside the player), spin-dive 0.55, crash 0.80 as the ball comes
    //   down out of the marker onto the player (blue burst, dust, shake; the damage lands then), rising 1.30, hops home 1.55-1.80.
    // - The Cell Games: arms crossed 0.10, arms spread 0.40 (the Juniors arrive), 0.90, arms crossed 1.25, 1.60, standing 2.00.
    // - Watch the Show: five poses 0.10 / 0.45 / 0.80 / 1.15 / 1.50, standing 1.90.
    // - Finger Beam (Super Perfect): the cannon poses, faster (0.05 / 0.15 / 0.30 / 0.40 fire / 1.05), two thin violet beams at 0.40
    //   and 0.75 from the drawn violet burst.
    public static class VegetaCellPerfectMoves
    {
        private const string Dir = "res://Vegeta/Images/Cell/cell_";
        private static readonly Vector2 Finger = new Vector2(600f, 661f);     // the burst at his fingertip on the fire pose (2172 canvas)
        private static readonly Color Gold = new Color(1f, 0.82f, 0.22f);
        private static readonly Color Violet = new Color(0.72f, 0.3f, 1f);
        private static readonly Color Ki = new Color(0.45f, 0.95f, 1.2f);
        public const float BallLands = 1.55f;
        public const float ImpactHit = 0.80f;

        private static Sprite2D Model(Creature boss) { return VegetaCellStage.ModelSprite(boss); }

        private static Node Layer()
        {
            NCombatRoom room = NCombatRoom.Instance;
            return room == null ? null : room.CombatVfxContainer;
        }

        private static Vector2 Target(Creature c)
        {
            NCombatRoom room = NCombatRoom.Instance;
            NCreature n = room == null || c == null ? null : room.GetCreatureNode(c);
            return n == null ? Vector2.Zero : n.VfxSpawnPosition;
        }

        // a strip beam from the fingertip at the target and on off screen; returns when it reaches the target
        private static float Shot(Node layer, Sprite2D s, Texture2D fire, Vector2 aim, string slicePath, float r0, float r1, float delay, float grow, float hold, float fade, Color col, bool spiral)
        {
            Vector2 from = VegetaCellSemiMoves.OnPose(s, Finger, fire);
            Vector2 dir = (aim - from).Normalized();
            if (dir.X > -0.2f) { dir = new Vector2(-1f, 0f); }
            float left = 0f;
            try { left = layer.GetViewport().GetVisibleRect().Position.X; } catch (Exception __caught1) { VegetaMod.VegetaCode.Characters.VegetaLog.Caught(__caught1, "VegetaCellPerfectMoves"); }
            float total = (from.X - left + 300f) / Math.Abs(dir.X);
            Texture2D slice = VegetaStripBeams.Slice(slicePath);
            if (slice != null) { VegetaStripBeams.Run(layer, from, dir, total, slice, r0, r1, delay, grow, hold, fade, 25, col, spiral); }
            VegetaCellStage.Burst(layer, aim, col, 1.4f, delay + grow * 0.6f);
            return delay + grow * Mathf.Sqrt(Mathf.Clamp(Math.Abs(from.X - aim.X) / Math.Max(1f, total), 0f, 1f));
        }

        // ------------------------------------------------------------ Special Beam Cannon
        public static float SpecialBeamCannon(Creature boss, Creature target)
        {
            try
            {
                Node layer = Layer(); Sprite2D s = Model(boss);
                Texture2D[] f = VegetaCellSemiMoves.FramesOf(Dir + "perfect_sbc");
                if (layer == null || s == null || f == null) { return 0.36f; }
                VegetaCellSemiMoves.Play(s, f, VegetaCellSemiMoves.Times(0.10f, 0.35f, 0.60f, 0.85f, 1.60f, 1.85f));
                float u = VegetaCellSemiMoves.ScreenHeight(s) / 290f;
                return Shot(layer, s, f[3], Target(target), VegetaStripBeams.Gold, 14f * u, 22f * u, 0.85f, 0.22f, 0.45f, 0.2f, Gold, true);
            }
            catch (Exception ex) { GD.PrintErr("[Vegeta][Cell] Special Beam Cannon fx failed: " + ex.Message); return 0.36f; }
        }

        // ------------------------------------------------------------ Finger Beam (Super Perfect)
        public static float FingerBeam(Creature boss, Creature target)
        {
            try
            {
                Node layer = Layer(); Sprite2D s = Model(boss);
                Texture2D[] f = VegetaCellSemiMoves.FramesOf(Dir + "superperfect_finger");
                if (layer == null || s == null || f == null) { return 0.36f; }
                VegetaCellSemiMoves.Play(s, f, VegetaCellSemiMoves.Times(0.05f, 0.15f, 0.30f, 0.40f, 1.05f, 1.30f));
                float u = VegetaCellSemiMoves.ScreenHeight(s) / 290f;
                Vector2 aim = Target(target);
                float first = Shot(layer, s, f[3], aim, VegetaStripBeams.Purple, 9f * u, 13f * u, 0.40f, 0.16f, 0.1f, 0.1f, Violet, false);
                Shot(layer, s, f[3], aim, VegetaStripBeams.Purple, 9f * u, 13f * u, 0.75f, 0.16f, 0.1f, 0.1f, Violet, false);
                return first;
            }
            catch (Exception ex) { GD.PrintErr("[Vegeta][Cell] Finger Beam fx failed: " + ex.Message); return 0.36f; }
        }

        // ------------------------------------------------------------ Big Bang Attack (the caller plants the marker at BallLands)
        public static void BigBangAttack(Creature boss, Creature marked)
        {
            try
            {
                Node layer = Layer(); Sprite2D s = Model(boss);
                Texture2D[] f = VegetaCellSemiMoves.FramesOf(Dir + "perfect_bba");
                if (layer == null || s == null || f == null) { return; }
                VegetaCellSemiMoves.Play(s, f, VegetaCellSemiMoves.Times(0.10f, 0.35f, 0.70f, 1.00f, 1.20f, 1.55f));
                Texture2D art = VegetaStripBeams.Slice("res://Vegeta/Images/Cell/big_bang_vfx.png");
                if (art == null || marked == null) { return; }
                float h = VegetaCellSemiMoves.ScreenHeight(s);
                // from his throwing hand (the follow-through picture) to the ball drawn in the marker (planted at rotation 0:
                // VfxSpawnPosition + (0, -35), its ball at (338, -282) x 0.14 from the centre)
                Vector2 from = s.GlobalPosition + new Vector2(-0.45f * h * (s.FlipH ? -1f : 1f), -0.27f * h);
                Vector2 to = Target(marked) + new Vector2(0f, -35f) + new Vector2(338f, -282f) * 0.14f;
                Sprite2D ball = new Sprite2D(); ball.Texture = art; ball.ZIndex = 39; ball.Modulate = new Color(1, 1, 1, 0);
                layer.AddChildSafely(ball);
                ball.GlobalPosition = from;
                float s0 = 0.075f * h / 290f, s1 = 0.05f * h / 290f;
                Tween t = ball.CreateTween();
                t.TweenInterval(1.20f);
                t.TweenMethod(Callable.From<float>(delegate (float k)
                {
                    if (!GodotObject.IsInstanceValid(ball)) { return; }
                    float e = 1f - (1f - k) * (1f - k);
                    ball.GlobalPosition = from.Lerp(to, e) + new Vector2(0f, -0.31f * h * Mathf.Sin(k * Mathf.Pi));
                    ball.Scale = Vector2.One * Mathf.Lerp(s0, s1, e);
                    ball.Rotation = k * 8f;
                    ball.Modulate = new Color(1, 1, 1, 1);
                }), 0f, 1f, BallLands - 1.20f);
                t.TweenProperty(ball, "modulate:a", 0f, 0.12);
                t.TweenCallback(Callable.From(new Action(ball.QueueFreeSafely)));
            }
            catch (Exception ex) { GD.PrintErr("[Vegeta][Cell] Big Bang Attack fx failed: " + ex.Message); }
        }

        // ------------------------------------------------------------ Big Bang Impact (the caller clears the marker first and deals
        // the damage at ImpactHit)
        public static void BigBangImpact(Creature boss, Creature marked)
        {
            try
            {
                Node layer = Layer(); Sprite2D s = Model(boss); Node2D root = VegetaCellStage.ModelRoot(boss);
                Texture2D[] f = VegetaCellSemiMoves.FramesOf(Dir + "perfect_imp");
                if (layer == null || s == null || f == null) { return; }
                VegetaCellSemiMoves.Play(s, f, VegetaCellSemiMoves.Times(0.10f, 0.30f, 0.55f, 0.80f, 1.30f, 1.80f));
                if (marked == null) { return; }
                float h = VegetaCellSemiMoves.ScreenHeight(s);
                Vector2 victim = Target(marked);
                // the leap: over to beside the player and back
                if (root != null)
                {
                    Vector2 home = root.GlobalPosition;
                    float side = victim.X < home.X ? -1f : 1f;
                    float dx = (victim.X - side * 0.41f * h) - home.X;
                    Tween lt = root.CreateTween();
                    lt.TweenMethod(Callable.From<float>(delegate (float t)
                    {
                        if (!GodotObject.IsInstanceValid(root)) { return; }
                        float x = 0f, y = 0f;
                        if (t >= 0.30f && t < 0.80f) { float k = (t - 0.30f) / 0.5f; x = dx * (1f - (1f - k) * (1f - k)); y = -0.41f * h * Mathf.Sin(k * Mathf.Pi); }
                        else if (t >= 0.80f && t < 1.55f) { x = dx; }
                        else if (t >= 1.55f) { float k = Mathf.Clamp((t - 1.55f) / 0.25f, 0f, 1f); x = dx * (1f - k) * (1f - k); y = -0.1f * h * Mathf.Sin(k * Mathf.Pi); }
                        root.GlobalPosition = home + new Vector2(x, y);
                    }), 0f, 1.85f, 1.85);
                    lt.TweenCallback(Callable.From(new Action(delegate { if (GodotObject.IsInstanceValid(root)) { root.GlobalPosition = home; } })));
                }
                // the ball comes down out of the marker
                Texture2D art = VegetaStripBeams.Slice("res://Vegeta/Images/Cell/big_bang_vfx.png");
                if (art != null)
                {
                    Vector2 top = victim + new Vector2(0f, -35f);
                    Sprite2D ball = new Sprite2D(); ball.Texture = art; ball.ZIndex = 39;
                    layer.AddChildSafely(ball);
                    ball.GlobalPosition = top; ball.Scale = Vector2.One * 0.05f * h / 290f;
                    Tween bt = ball.CreateTween();
                    bt.TweenInterval(0.55f);
                    bt.TweenMethod(Callable.From<float>(delegate (float k)
                    {
                        if (!GodotObject.IsInstanceValid(ball)) { return; }
                        ball.GlobalPosition = top.Lerp(victim + new Vector2(0f, 0.05f * h), k * k);
                        ball.Scale = Vector2.One * (0.05f + 0.02f * k) * h / 290f; ball.Rotation = k * 6f;
                    }), 0f, 1f, ImpactHit - 0.55f);
                    bt.TweenCallback(Callable.From(new Action(ball.QueueFreeSafely)));
                }
                VegetaCellStage.Burst(layer, victim, new Color(0.5f, 0.9f, 1.3f), 2.2f, ImpactHit);
                // dust and a shake at the crash
                for (int i = 0; i < 8; i++)
                {
                    Sprite2D d = new Sprite2D(); d.Texture = VegetaMod.VegetaCode.Characters.VegetaFxKit.KiGlow(); d.ZIndex = 38;
                    d.Modulate = new Color(0.62f, 0.55f, 0.48f, 0f);
                    layer.AddChildSafely(d);
                    float k = i / 7f;
                    Vector2 at = victim + new Vector2(Mathf.Lerp(-0.25f, 0.6f, k) * h, 0.35f * h);
                    d.GlobalPosition = at; d.Scale = new Vector2(1.4f, 0.8f) * (0.3f * h / 128f);
                    Tween dt = d.CreateTween();
                    dt.TweenInterval(ImpactHit);
                    dt.SetParallel(true);
                    dt.Chain().TweenProperty(d, "modulate:a", 0.55f, 0.08);
                    dt.TweenProperty(d, "scale", d.Scale * 2.5f, 0.8);
                    dt.TweenProperty(d, "global_position", at + new Vector2(0f, -0.15f * h), 0.8);
                    dt.Chain().TweenProperty(d, "modulate:a", 0f, 0.4);
                    dt.Chain().TweenCallback(Callable.From(new Action(d.QueueFreeSafely)));
                }
                SceneTree tree = s.GetTree();
                if (tree != null)
                {
                    tree.CreateTimer(ImpactHit, false, false, false).Timeout += delegate
                    {
                        NGame game = NGame.Instance;
                        if (game != null) { game.ScreenShake(ShakeStrength.Strong, ShakeDuration.Short, 180f); }
                    };
                }
            }
            catch (Exception ex) { GD.PrintErr("[Vegeta][Cell] Big Bang Impact fx failed: " + ex.Message); }
        }

        // ------------------------------------------------------------ The Cell Games / Watch the Show (poses only)
        public static void CellGames(Creature boss)
        {
            try
            {
                Sprite2D s = Model(boss); Texture2D[] f = VegetaCellSemiMoves.FramesOf(Dir + "perfect_games");
                if (s != null && f != null) { VegetaCellSemiMoves.Play(s, f, VegetaCellSemiMoves.Times(0.10f, 0.40f, 0.90f, 1.25f, 1.60f, 2.00f)); }
            }
            catch (Exception ex) { GD.PrintErr("[Vegeta][Cell] Cell Games pose failed: " + ex.Message); }
        }

        public static void WatchTheShow(Creature boss)
        {
            try
            {
                Sprite2D s = Model(boss); Texture2D[] f = VegetaCellSemiMoves.FramesOf(Dir + "perfect_watch");
                if (s != null && f != null) { VegetaCellSemiMoves.Play(s, f, VegetaCellSemiMoves.Times(0.10f, 0.45f, 0.80f, 1.15f, 1.50f, 1.90f)); }
            }
            catch (Exception ex) { GD.PrintErr("[Vegeta][Cell] Watch the Show pose failed: " + ex.Message); }
        }
    }
}
