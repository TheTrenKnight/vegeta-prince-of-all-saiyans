using System;
using System.Collections.Generic;
using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using VegetaMod.VegetaCode.Cards;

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
                if (s == null || s.Texture == null || !s.Visible) { return; }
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
                Texture2D[] frames = new Texture2D[ends.Length];
                for (int i = 0; i < ends.Length; i++)
                {
                    string p = Dir + "cell_" + set + "_hurt_" + (i + 1) + ".png";
                    if (!ResourceLoader.Exists(p, "")) { return; }
                    frames[i] = ResourceLoader.Load<Texture2D>(p, null, ResourceLoader.CacheMode.Reuse);
                }
                s.SetMeta("vegeta_cell_hurt_stand", stand);
                int run = (s_run.ContainsKey(id) ? s_run[id] : 0) + 1;
                s_run[id] = run;
                Vector2 offset0 = s.HasMeta("vegeta_cell_hurt_offset") ? (Vector2)s.GetMeta("vegeta_cell_hurt_offset") : s.Offset;
                s.SetMeta("vegeta_cell_hurt_offset", offset0);
                float push = (heavy ? 34f : 18f) / Math.Max(0.001f, Math.Abs(s.GlobalScale.X));
                float total = ends[ends.Length - 1];
                float slideFrom = heavy ? 0.3f : 0.07f;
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
                    s.Texture = frames[fi];
                    float k = t < slideFrom ? 1f : 1f - Mathf.Clamp((t - slideFrom) / Math.Max(0.01f, total + 0.15f - slideFrom), 0f, 1f);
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
