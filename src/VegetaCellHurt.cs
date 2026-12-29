using System;
using System.Collections.Generic;
using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using VegetaMod.VegetaCode.Cards;
using VegetaMod.VegetaCode.Presentation;

namespace VegetaMod.VegetaCode.Monsters.Cell
{
    // Cell's hurt animation.
    // Called from VegetaCellBossBrain.AfterDamageReceivedLate whenever Cell loses HP. His picture (a still sprite: the game's own
    // hit reaction needs a Spine body) swaps through the frames
    // res://Vegeta/Images/Cell/cell_<semi|perfect|superperfect>_hurt_<1..7>.png, each the same canvas as his standing picture, so
    // nothing moves but the drawing:
    // - light hit: 1 (impact) 0.07 s, 2 (head thrown back) 0.13 s, 3 (recovering) 0.12 s, then standing; knocked back 18 px, sliding
    //   home.
    // - heavy hit: all 7 frames - impact, thrown back, recovering, staggering, down on one knee, crouched, getting up with a hand to
    //   his head - about 1.5 s, knocked back 34 px.
    // Only while he shows his standing picture of the phase (never over a Kamehameha pose, the Self-Destruct stand-in or a form
    // change); his picture is put back only if nothing else changed it meanwhile.
    public static class VegetaCellHurt
    {
        private const string Dir = "res://Vegeta/Images/Cell/";
        public const int HeavyDamage = 40;
        private static readonly float[] Light = MakeLight();
        private static readonly float[] Heavy = MakeHeavy();
        private static readonly Dictionary<ulong, int> s_run = new Dictionary<ulong, int>();

        public const float FallSeconds = 1.1f;
        internal const string Fallen = "vegeta_cell_fallen";

        internal const string Down = "vegeta_cell_down";
        private const float Lands = 0.68f;            // both forms hit the floor at that moment
        private const float Lying = 3600f;
        private const float RiseA = 0.18f, RiseB = 0.53f;

        private static bool Waits(Creature cell)
        {
            CellBoss b = cell == null ? null : cell.Monster as CellBoss;
            return b != null && b.Phase == 1 && (b.PhaseTransitionPending || cell.CurrentHp <= 1);
        }

        // up on one knee, a hand to his head, standing. Returns how long that takes; 0 when he is not lying there.
        public static float GetUp(Creature cell)
        {
            try
            {
                Sprite2D s = VegetaCellStage.ModelSprite(cell);
                if (s == null || !GodotObject.IsInstanceValid(s) || !s.HasMeta(Down)) { return 0f; }
                Stop(s);
                if (s.HasMeta(Down)) { s.RemoveMeta(Down); }
                Texture2D a = Picture("semi_hurt_6"), b = Picture("semi_hurt_7");
                if (a == null || b == null) { return 0f; }
                float[] t = new float[3];
                t[0] = 0f; t[1] = RiseA; t[2] = RiseB;
                VegetaCellSemiMoves.Play(s, new Texture2D[] { a, b }, t);
                return RiseB;
            }
            catch (Exception ex) { GD.PrintErr("[Vegeta][Cell] getting up skipped: " + ex.Message); return 0f; }
        }

        // the thud of the last fall, and the way back should he live after all (nothing in the game does that; another mod could)
        private static void Landing(Creature cell, Sprite2D s)
        {
            bool landed = false;
            Tween tw = s.CreateTween();
            tw.TweenMethod(Callable.From<float>(delegate (float t)
            {
                if (!landed && t >= Lands) { landed = true; VegetaKiSfx.PlayFree("cell_fall"); }
            }), 0f, 4f, 4f);
            tw.TweenCallback(Callable.From(new Action(delegate
            {
                if (!GodotObject.IsInstanceValid(s) || cell == null || !cell.IsAlive || !s.HasMeta(Fallen)) { return; }
                s.RemoveMeta(Fallen);
                Texture2D stand = VegetaCellSemiMoves.Standing(s);
                float[] now = new float[2];
                now[0] = 0f; now[1] = 0.02f;
                VegetaCellSemiMoves.Play(s, new Texture2D[] { stand }, now);
            })));
        }
        private static int s_next;

        private static string[] DownNames()
        {
            string[] n = new string[7];
            n[0] = "semi_hurt_1"; n[1] = "semi_hurt_2"; n[2] = "semi_hurt_4"; n[3] = "semi_hurt_6"; n[4] = "semi_down_1";
            n[5] = "semi_down_2"; n[6] = "semi_down_3";
            return n;
        }

        private static float[] MakeDown()
        {
            float[] t = new float[7];
            t[0] = 0.07f; t[1] = 0.22f; t[2] = 0.40f; t[3] = 0.54f; t[4] = 0.62f; t[5] = Lands; t[6] = Lying;
            return t;
        }

        private static Texture2D Picture(string name)
        {
            string p = Dir + "cell_" + name + ".png";
            return ResourceLoader.Exists(p, "") ? ResourceLoader.Load<Texture2D>(p, null, ResourceLoader.CacheMode.Reuse) : null;
        }

        // ends a hit animation at once: his standing picture, back on his spot
        public static void Stop(Sprite2D s)
        {
            if (s == null || !GodotObject.IsInstanceValid(s)) { return; }
            ulong id = s.GetInstanceId();
            if (!s_run.ContainsKey(id)) { return; }
            if (s.HasMeta("vegeta_cell_hurt_stand")) { s.Texture = (Texture2D)s.GetMeta("vegeta_cell_hurt_stand"); }
            Clear(s, id, s.HasMeta("vegeta_cell_hurt_offset") ? (Vector2)s.GetMeta("vegeta_cell_hurt_offset") : s.Offset);
        }

        // the killing hit on Super Perfect Cell
        public static void Fall(Creature cell)
        {
            try
            {
                Sprite2D s = VegetaCellStage.ModelSprite(cell);
                if (s == null || s.Texture == null || s.HasMeta(Fallen)) { return; }
                Texture2D[] f = new Texture2D[7];
                f[0] = Picture("superperfect_hurt_1"); f[1] = Picture("superperfect_hurt_2"); f[2] = Picture("superperfect_hurt_4"); f[3] = Picture("superperfect_hurt_6");
                f[4] = Picture("superperfect_death_1"); f[5] = Picture("superperfect_death_2"); f[6] = Picture("superperfect_death_3");
                for (int i = 0; i < f.Length; i++) { if (f[i] == null) { return; } }
                Stop(s);
                float[] t = new float[8];
                t[0] = 0f; t[1] = 0.07f; t[2] = 0.22f; t[3] = 0.40f; t[4] = 0.54f; t[5] = 0.62f; t[6] = 0.68f; t[7] = 30f;
                VegetaCellSemiMoves.Play(s, f, t);
                s.SetMeta(Fallen, true);   // nothing takes his picture from here on, and his aura goes out (VegetaKiCellFx.Standing)
                Landing(cell, s);
            }
            catch (Exception ex) { GD.PrintErr("[Vegeta][Cell] fall skipped: " + ex.Message); }
        }

        // the game resets the fight: the old fight's sprites are let go
        public static void ForgetSprites() { s_run.Clear(); }

        // frame end times (s); spelled out element by element
        private static float[] MakeLight() { float[] t = new float[3]; t[0] = 0.07f; t[1] = 0.20f; t[2] = 0.32f; return t; }
        private static float[] MakeHeavy()
        {
            float[] t = new float[7];
            t[0] = 0.07f; t[1] = 0.20f; t[2] = 0.32f; t[3] = 0.52f; t[4] = 0.78f; t[5] = 1.15f; t[6] = 1.55f;
            return t;
        }

        private static string Set(string standingPath)
        {
            if (standingPath == Dir + "perfect_cell.png") { return "semi"; }          // phase 1 (the picture named perfect_cell is Semi-Perfect)
            if (standingPath == Dir + "full_power_cell.png") { return "perfect"; }
            if (standingPath == Dir + "super_perfect_cell.png") { return "superperfect"; }
            return null;
        }

        private static bool Current(ulong id, int run) { int v; return s_run.TryGetValue(id, out v) && v == run; }

        private static void Clear(Sprite2D s, ulong id, Vector2 offset0)
        {
            s.Offset = offset0;
            s_run.Remove(id);
            if (s.HasMeta("vegeta_cell_hurt_stand")) { s.RemoveMeta("vegeta_cell_hurt_stand"); }
            if (s.HasMeta("vegeta_cell_hurt_offset")) { s.RemoveMeta("vegeta_cell_hurt_offset"); }
            if (s.HasMeta(Down)) { s.RemoveMeta(Down); }
        }

        public static void Hit(Creature cell, int unblocked, bool phaseEnds)
        {
            try
            {
                if (cell == null || unblocked <= 0) { return; }
                NCombatRoom room = NCombatRoom.Instance;
                NCreature node = room == null ? null : room.GetCreatureNode(cell);
                Sprite2D s = node == null || node.Visuals == null ? null : node.Visuals.GetNodeOrNull<Sprite2D>(new NodePath("Visuals/StaticModel"));
                if (s == null) { s = VegetaCellStage.ModelSprite(cell); }
                if (s == null || s.Texture == null || !s.Visible || s.HasMeta(Fallen)) { return; }
                if (s.HasMeta(Down) && Waits(cell)) { return; }
                if (phaseEnds) { VegetaCellOrbHold.Knocked(s); }   // he drops the orb; any smaller hit does not break the pose he charges in
                ulong id = s.GetInstanceId();
                Texture2D stand;
                if (s_run.ContainsKey(id) && s.HasMeta("vegeta_cell_hurt_stand"))
                {
                    stand = (Texture2D)s.GetMeta("vegeta_cell_hurt_stand");     // a new hit while still flinching: start over
                }
                else
                {
                    stand = s.Texture;
                }
                string set = Set(stand.ResourcePath);
                if (set == null) { return; }
                bool heavy = phaseEnds || unblocked >= HeavyDamage;
                float[] ends = heavy ? Heavy : Light;
                string[] names = null;
                if (phaseEnds && set == "semi" && Waits(cell) && Picture("semi_down_1") != null && Picture("semi_down_2") != null && Picture("semi_down_3") != null)
                {
                    names = DownNames();
                    ends = MakeDown();
                }
                Texture2D[] frames = new Texture2D[ends.Length];
                for (int i = 0; i < ends.Length; i++)
                {
                    string p = Dir + "cell_" + (names != null ? names[i] : set + "_hurt_" + (i + 1)) + ".png";
                    if (!ResourceLoader.Exists(p, "")) { return; }
                    frames[i] = ResourceLoader.Load<Texture2D>(p, null, ResourceLoader.CacheMode.Reuse);
                }
                s.SetMeta("vegeta_cell_hurt_stand", stand);
                int run = ++s_next;   // never used twice: an animation that was stopped cannot come back to life
                s_run[id] = run;
                Vector2 offset0 = s.HasMeta("vegeta_cell_hurt_offset") ? (Vector2)s.GetMeta("vegeta_cell_hurt_offset") : s.Offset;
                s.SetMeta("vegeta_cell_hurt_offset", offset0);
                float push = (heavy ? 34f : 18f) / Math.Max(0.001f, Math.Abs(s.GlobalScale.X));
                bool down = names != null, landed = false;
                if (down) { s.SetMeta(Down, true); }
                float total = ends[ends.Length - 1], home = down ? 0.9f : total + 0.15f;
                float slideFrom = heavy ? 0.3f : 0.07f;
                s.Texture = frames[0];   // at once: no single frame of him standing between the charge and the blow
                Tween tw = s.CreateTween();
                tw.TweenMethod(Callable.From<float>(delegate (float t)
                {
                    if (!GodotObject.IsInstanceValid(s) || !Current(id, run)) { return; }
                    int fi = ends.Length - 1;
                    for (int i = 0; i < ends.Length; i++) { if (t < ends[i]) { fi = i; break; } }
                    // stop if something else (a pose, a form change) took the picture
                    bool ours = s.Texture == stand;
                    for (int i = 0; i < frames.Length && !ours; i++) { if (s.Texture == frames[i]) { ours = true; } }
                    if (!ours) { Clear(s, id, offset0); return; }
                    if (down && !Waits(cell)) { Stop(s); return; }
                    if (down && !landed && t >= Lands) { landed = true; VegetaKiSfx.PlayFree("cell_fall"); }
                    s.Texture = frames[fi];
                    float k = t < slideFrom ? 1f : 1f - Mathf.Clamp((t - slideFrom) / Math.Max(0.01f, home - slideFrom), 0f, 1f);
                    s.Offset = offset0 + new Vector2(push * k, 0f);
                }), 0f, total, total);
                tw.TweenCallback(Callable.From(new Action(delegate
                {
                    if (!GodotObject.IsInstanceValid(s) || !Current(id, run)) { return; }
                    for (int i = 0; i < frames.Length; i++) { if (s.Texture == frames[i]) { s.Texture = stand; break; } }
                    Clear(s, id, offset0);
                })));
            }
            catch (Exception ex)
            {
                GD.PrintErr("[Vegeta][Cell] hurt animation skipped: " + ex.Message);
            }
        }
    }
}
