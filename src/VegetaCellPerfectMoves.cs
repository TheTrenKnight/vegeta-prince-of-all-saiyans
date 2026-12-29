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
    // - Big Bang Impact: he swings that orb down into his palms, leaps (he arcs over to beside the player), dives and slams it down
    //   at 0.80 (blue burst, dust, shake; the damage lands then), rising 1.30, hops home 1.55-1.80.
    // - The Cell Games: arms crossed 0.10, arms spread 0.40 (the Juniors arrive), 0.90, arms crossed 1.25, 1.60, standing 2.00.
    // - Watch the Show: five poses 0.10 / 0.45 / 0.80 / 1.15 / 1.50, standing 1.90.
    // - Finger Beam (Super Perfect): the cannon poses, faster (0.05 / 0.15 / 0.30 / 0.40 fire / 1.05), two thin violet beams at 0.40
    //   and 0.75 from the drawn violet burst.
    public static class VegetaCellPerfectMoves
    {
        private const string Dir = "res://Vegeta/Images/Cell/cell_";
        private static readonly Vector2 Finger = new Vector2(521f, 606f);     // his fingertips on picture 3
        private static readonly Color Gold = new Color(1f, 0.82f, 0.22f);
        private static readonly Color Violet = new Color(0.72f, 0.3f, 1f);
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
        private static float Shot(Node layer, Sprite2D s, Texture2D fire, Vector2 aim, string path, float r0, float r1, float orb, float delay, float grow, float hold, float fade, bool spiral)
        {
            Vector2 tip = VegetaCellSemiMoves.OnPose(s, Finger, fire);
            Vector2 dir = (aim - tip).Normalized();
            if (dir.X > -0.2f) { dir = new Vector2(-1f, 0f); }
            Vector2 from = tip + dir * (orb * 0.7f);
            float left = 0f;
            try { left = layer.GetViewport().GetVisibleRect().Position.X; } catch (Exception __caught1) { VegetaMod.VegetaCode.Characters.VegetaLog.Caught(__caught1, "VegetaCellPerfectMoves"); }
            float total = (from.X - left + 300f) / Math.Abs(dir.X), build = Math.Min(0.4f, delay * 0.6f);
            // the ki gathers at his fingertips, then the beam comes out of it
            VegetaKiBall.Alone(layer, path == VegetaStripBeams.Gold ? VegetaKiBall.Gold : VegetaKiBall.Purple, delay, 30,
                delegate (float t) { return from; },
                delegate (float t) { return GodotObject.IsInstanceValid(s) ? orb * VegetaKiBall.Rise(t, delay - build, delay - 0.05f) : 0f; }, -VegetaStripBeams.Hands);
            VegetaStripBeams.RunSmooth(layer, path, from, dir, total, r0, r1, delay, grow, hold, fade, 25, orb, spiral);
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
                VegetaMod.VegetaCode.Presentation.VegetaKiCellFx.Embers(layer, VegetaMod.VegetaCode.Presentation.VegetaKiCellFx.Unit(s), Target(target), 1.72f, VegetaMod.VegetaCode.Presentation.VegetaKiCellFx.Sun);
                return Shot(layer, s, f[3], Target(target), VegetaStripBeams.Gold, 16f * u, 24f * u, 10f * u, 0.85f, 0.22f, 0.45f, 0.2f, true);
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
                float first = Shot(layer, s, f[3], aim, VegetaStripBeams.Purple, 14f * u, 22f * u, 8.5f * u, 0.40f, 0.16f, 0.1f, 0.1f, false);
                Shot(layer, s, f[3], aim, VegetaStripBeams.Purple, 14f * u, 22f * u, 8.5f * u, 0.75f, 0.16f, 0.1f, 0.1f, false);
                float second = first + 0.35f, unit = VegetaMod.VegetaCode.Presentation.VegetaKiCellFx.Unit(s);
                NCombatRoom room = NCombatRoom.Instance;
                VegetaMod.VegetaCode.Presentation.VegetaKiCellFx.Embers(layer, unit, aim, second + 0.264f, VegetaMod.VegetaCode.Presentation.VegetaKiCellFx.Violet);
                VegetaMod.VegetaCode.Presentation.VegetaKiCellFx.Flinch(layer, unit, room == null || target == null ? null : room.GetCreatureNode(target), 16f, aim.X < s.GlobalPosition.X ? -1f : 1f, first, second);
                return first;
            }
            catch (Exception ex) { GD.PrintErr("[Vegeta][Cell] Finger Beam fx failed: " + ex.Message); return 0.36f; }
        }

        // ------------------------------------------------------------ Big Bang Impact (the caller clears the marker first and deals
        // the damage at ImpactHit)
        public static void BigBangImpact(Creature boss, Creature marked)
        {
            try
            {
                Node layer = Layer(); Sprite2D s = Model(boss); Node2D root = VegetaCellStage.ModelRoot(boss);
                Texture2D[] f = VegetaCellSemiMoves.FramesOf(Dir + "perfect_imp"), up = VegetaCellSemiMoves.FramesOf(Dir + "perfect_bba");
                if (layer == null || s == null || f == null || up == null) { return; }
                // the orb he has charged (VegetaCellOrbHold): still over his head, down into his palms 0.10, off with it 0.30, dive 0.55, slam 0.80, up again 1.30
                VegetaCellSemiMoves.Play(s, new Texture2D[] { up[2], up[4], f[1], f[2], f[3], f[4] }, new float[] { 0f, 0.10f, 0.30f, 0.55f, 0.80f, 1.30f, 1.80f });
                if (marked == null) { return; }
                float h = VegetaCellSemiMoves.ScreenHeight(s);
                Vector2 victim = Target(marked);
                // the leap: over to beside the player and back
                if (root != null)
                {
                    Vector2 home = root.GlobalPosition;
                    float side = victim.X < home.X ? -1f : 1f;
                    float dx = (victim.X - side * 0.36f * h) - home.X;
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
                NCombatRoom room = NCombatRoom.Instance;
                VegetaMod.VegetaCode.Presentation.VegetaKiCellFx.BigBang(layer, s, room == null ? null : room.GetCreatureNode(marked), ImpactHit);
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
