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
    // Semi-Perfect Cell's three moves posed.
    // - Kamehameha: hip charge 0.10 (1), 0.50 (2) with a growing blue glow, thrust 0.75 (3), fire 0.85 (4): a blue strip beam from
    //   his palms, recovery 1.90 (5), standing 2.15.
    // - Tail Drain: wind-up 0.10, whip 0.25 while he dashes in (0.20-0.36, his tail is short), stab 0.40 (the two hits), coiled 0.85
    //   (drinking), tail back 1.45 while he hops home (1.45-1.65), standing 1.65. Returns when the stab lands.
    // - Solar Flare: hands to the face 0.10 / 0.30, palms out 0.65, the flash 0.75 (the caller starts the white flash at 0.60, it
    //   peaks 0.15 s later), recovery 1.30, standing 1.55.
    public static class VegetaCellSemiMoves
    {
        private const string Dir = "res://Vegeta/Images/Cell/cell_semi_";
        private static readonly Vector2 Palm = new Vector2(480f, 657f);
        private static readonly Vector2 Ball = new Vector2(1420f, 707f);
        private static readonly Color Ki = new Color(0.45f, 0.95f, 1.2f);
        private static readonly Dictionary<ulong, int> s_run = new Dictionary<ulong, int>();

        // the game resets the fight: the old fight's sprites are let go
        public static void ForgetSprites() { s_run.Clear(); }

        private static Texture2D[] Frames(string move) { return FramesOf(Dir + move); }

        // res://Vegeta/Images/Cell/cell_<form>_<move>_<1..5>.png (also used by VegetaCellPerfectMoves)
        public static Texture2D[] FramesOf(string stem)
        {
            Texture2D[] t = new Texture2D[5];
            for (int i = 0; i < 5; i++)
            {
                string p = stem + "_" + (i + 1) + ".png";
                if (!ResourceLoader.Exists(p, "")) { return null; }
                t[i] = ResourceLoader.Load<Texture2D>(p, null, ResourceLoader.CacheMode.Reuse);
            }
            return t;
        }

        public static float[] Times(float a, float b, float c, float d, float e, float f)
        {
            float[] t = new float[6]; t[0] = a; t[1] = b; t[2] = c; t[3] = d; t[4] = e; t[5] = f; return t;
        }

        public static bool IsStanding(Texture2D tex)
        {
            if (tex == null) { return false; }
            string p = tex.ResourcePath;
            return p == "res://Vegeta/Images/Cell/perfect_cell.png" || p == "res://Vegeta/Images/Cell/full_power_cell.png"
                || p == "res://Vegeta/Images/Cell/super_perfect_cell.png" || p == "res://Vegeta/Images/Cell/cell_junior.png";
        }

        public static Texture2D Standing(Sprite2D s)
        {
            if (s == null) { return null; }
            if (IsStanding(s.Texture)) { return s.Texture; }
            if (s.HasMeta("vegeta_cell_hurt_stand")) { Texture2D h = s.GetMeta("vegeta_cell_hurt_stand").As<Texture2D>(); if (IsStanding(h)) { return h; } }
            if (s.HasMeta("vegeta_cell_semi_stand")) { Texture2D m = s.GetMeta("vegeta_cell_semi_stand").As<Texture2D>(); if (IsStanding(m)) { return m; } }
            return s.Texture;
        }

        // his sprite's resting offset (a flinch pushes it back for a moment)
        public static Vector2 RestOffset(Sprite2D s)
        {
            if (s.HasMeta("vegeta_cell_hurt_offset")) { return (Vector2)s.GetMeta("vegeta_cell_hurt_offset"); }
            if (s.HasMeta("vegeta_cell_jr_offset")) { return (Vector2)s.GetMeta("vegeta_cell_jr_offset"); }
            return s.Offset;
        }

        public static void Play(Sprite2D s, Texture2D[] frames, float[] starts)
        {
            if (s == null || frames == null || s.Texture == null) { return; }
            Texture2D stand = Standing(s);
            if (IsStanding(stand)) { s.SetMeta("vegeta_cell_semi_stand", stand); }
            ulong id = s.GetInstanceId();
            int run = (s_run.ContainsKey(id) ? s_run[id] : 0) + 1;
            s_run[id] = run;
            // its first frame shows at once: a sequence started while another one's frame showed (a Cell Jr. hit by Thorns in the
            // middle of its Rush / Kick) saw that foreign frame on its first tick, gave up, and the Junior stayed frozen in the
            // move's frame for the rest of the fight (a sequence that starts later shows his standing picture until then, which the
            // tick also accepts)
            s.Texture = starts[0] <= 0f ? frames[0] : stand;
            float end = starts[5];
            Tween tw = s.CreateTween();
            tw.TweenMethod(Callable.From<float>(delegate (float t)
            {
                int v;
                if (!GodotObject.IsInstanceValid(s) || !s_run.TryGetValue(id, out v) || v != run) { return; }
                bool ours = s.Texture == stand;
                for (int i = 0; i < frames.Length && !ours; i++) { if (s.Texture == frames[i]) { ours = true; } }
                if (!ours) { s_run.Remove(id); return; }
                int fi = -1;
                for (int i = 0; i < 5; i++) { if (t >= starts[i] && t < starts[i + 1]) { fi = i; } }
                s.Texture = fi < 0 ? stand : frames[fi];
            }), 0f, end, end);
            tw.TweenCallback(Callable.From(new Action(delegate
            {
                int v;
                if (!GodotObject.IsInstanceValid(s) || !s_run.TryGetValue(id, out v) || v != run) { return; }
                for (int i = 0; i < frames.Length; i++) { if (s.Texture == frames[i]) { s.Texture = stand; break; } }
                s_run.Remove(id);
            })));
        }

        public static Vector2 OnPose(Sprite2D s, Vector2 canvas, Texture2D tex)
        {
            Vector2 local = canvas - new Vector2(tex.GetWidth(), tex.GetHeight()) / 2f;
            if (s.FlipH) { local.X = -local.X; }
            return s.ToGlobal(local + s.Offset);
        }

        public static float ScreenHeight(Sprite2D s)
        {
            return 1448f * Math.Abs(s.GlobalScale.Y);
        }

        // ------------------------------------------------------------ Kamehameha
        public static float Kamehameha(Creature boss, IEnumerable<Creature> targets)
        {
            float due = 1.1f;
            try
            {
                NCombatRoom room = NCombatRoom.Instance;
                Node layer = room == null ? null : room.CombatVfxContainer;
                Sprite2D s = VegetaCellStage.ModelSprite(boss);
                Texture2D[] f = Frames("kame");
                if (layer == null || s == null || f == null) { return 0.36f; }
                Play(s, f, Times(0.10f, 0.50f, 0.75f, 0.85f, 1.90f, 2.15f));
                float u = ScreenHeight(s) / 290f;
                Vector2 ball = OnPose(s, Ball, f[0]);
                Vector2 palm = OnPose(s, Palm, f[3]);
                // the blue glow: on the drawn ball while he charges, at his palms while he fires
                Sprite2D glow = Glow(layer, ball, 30f * u, 30);
                Tween gt = glow.CreateTween();
                gt.TweenInterval(0.10);
                gt.TweenMethod(Callable.From<float>(delegate (float t)
                {
                    if (!GodotObject.IsInstanceValid(glow)) { return; }
                    glow.GlobalPosition = t < 0.65f ? ball : palm;
                    float c = Mathf.Clamp(t / 0.75f, 0f, 1f);
                    glow.Scale = Vector2.One * (0.4f + 0.8f * c) * (1f + 0.06f * Mathf.Sin(t * 30f)) * (30f * u * 2f / 128f);
                    glow.Modulate = new Color(Ki.R, Ki.G, Ki.B, t > 1.55f ? 0.8f * (1f - Mathf.Clamp((t - 1.55f) / 0.25f, 0f, 1f)) : 0.8f);
                }), 0f, 1.8f, 1.8);
                gt.TweenCallback(Callable.From(new Action(glow.QueueFreeSafely)));
                // the beam
                Vector2 aim = palm + new Vector2(-1f, 0f);
                List<Vector2> hits = new List<Vector2>();
                if (targets != null) { foreach (Creature c in targets) { NCreature n = room.GetCreatureNode(c); if (n != null) { hits.Add(n.VfxSpawnPosition); } } }
                if (hits.Count > 0) { aim = hits[0]; }
                Vector2 dir = (aim - palm).Normalized();
                if (dir.X > -0.2f) { dir = new Vector2(-1f, 0f); }
                float left = 0f;
                try { left = layer.GetViewport().GetVisibleRect().Position.X; } catch (Exception __caught1) { VegetaMod.VegetaCode.Characters.VegetaLog.Caught(__caught1, "VegetaCellSemiMoves"); }
                float total = (palm.X - left + 300f) / Math.Abs(dir.X);
                Texture2D slice = VegetaStripBeams.Slice(VegetaStripBeams.Blue);
                if (slice != null) { VegetaStripBeams.Run(layer, palm, dir, total, slice, 40f * u, 180f * u, 0.85f, 0.3f, 0.5f, 0.25f, 25, Ki, false); }
                foreach (Vector2 h in hits) { VegetaCellStage.Burst(layer, h, new Color(0.5f, 0.9f, 1.3f), 1.55f, 1.05f); }
                if (hits.Count > 0) { due = 0.85f + 0.3f * Mathf.Sqrt(Mathf.Clamp(Math.Abs(palm.X - hits[0].X) / total, 0f, 1f)); }
            }
            catch (Exception ex)
            {
                GD.PrintErr("[Vegeta][Cell] Semi Kamehameha fx failed: " + ex.Message);
            }
            return due;
        }

        // ------------------------------------------------------------ Tail Drain
        public static float TailDrain(Creature boss, Creature target)
        {
            float due = 0.42f;
            try
            {
                NCombatRoom room = NCombatRoom.Instance;
                Sprite2D s = VegetaCellStage.ModelSprite(boss);
                Node2D root = VegetaCellStage.ModelRoot(boss);
                Texture2D[] f = Frames("tail");
                if (room == null || s == null || f == null) { return 0.3f; }
                Play(s, f, Times(0.10f, 0.25f, 0.40f, 0.85f, 1.45f, 1.65f));
                NCreature tn = target == null ? null : room.GetCreatureNode(target);
                if (root == null || tn == null) { return due; }
                Vector2 home = root.GlobalPosition;
                float side = tn.VfxSpawnPosition.X < home.X ? -1f : 1f;
                float closeX = tn.VfxSpawnPosition.X - side * 0.43f * ScreenHeight(s);
                float dx = closeX - home.X;
                if (dx * side <= 0f) { return due; }                       // already close enough
                Tween tw = root.CreateTween();
                tw.TweenMethod(Callable.From<float>(delegate (float t)
                {
                    if (!GodotObject.IsInstanceValid(root)) { return; }
                    float k = 0f;
                    if (t >= 0.2f && t < 1.45f) { float a = Mathf.Clamp((t - 0.2f) / 0.16f, 0f, 1f); k = 1f - (1f - a) * (1f - a); }
                    else if (t >= 1.45f) { float a = Mathf.Clamp((t - 1.45f) / 0.2f, 0f, 1f); k = (1f - a) * (1f - a); }
                    float stab = t >= 0.4f && t < 0.75f ? -12f * side * Mathf.Sin((t - 0.4f) / 0.35f * Mathf.Pi) : 0f;
                    root.GlobalPosition = new Vector2(home.X + dx * k + stab, home.Y);
                }), 0f, 1.7f, 1.7);
                tw.TweenCallback(Callable.From(new Action(delegate { if (GodotObject.IsInstanceValid(root)) { root.GlobalPosition = home; } })));
            }
            catch (Exception ex)
            {
                GD.PrintErr("[Vegeta][Cell] Semi Tail Drain fx failed: " + ex.Message);
            }
            return due;
        }

        // ------------------------------------------------------------ Solar Flare (the caller fires VegetaCellMoveEffects.SolarFlare at FlareFlashAt)
        public static void SolarFlare(Creature boss)
        {
            try
            {
                Sprite2D s = VegetaCellStage.ModelSprite(boss);
                Texture2D[] f = Frames("flare");
                if (s == null || f == null) { return; }
                Play(s, f, Times(0.10f, 0.30f, 0.65f, 0.75f, 1.30f, 1.55f));
            }
            catch (Exception ex)
            {
                GD.PrintErr("[Vegeta][Cell] Semi Solar Flare fx failed: " + ex.Message);
            }
        }

        public static Sprite2D Glow(Node layer, Vector2 at, float radius, int z)
        {
            Sprite2D g = new Sprite2D();
            g.Texture = VegetaFxKitGlow();
            g.Material = VegetaMod.VegetaCode.Characters.VegetaFxKit.Additive();
            g.Modulate = new Color(Ki.R, Ki.G, Ki.B, 0f);
            g.ZIndex = z;
            layer.AddChildSafely(g);
            g.GlobalPosition = at;
            g.Scale = Vector2.One * radius * 2f / 128f;
            return g;
        }

        private static Texture2D VegetaFxKitGlow() { return VegetaMod.VegetaCode.Characters.VegetaFxKit.KiGlow(); }
    }
}
