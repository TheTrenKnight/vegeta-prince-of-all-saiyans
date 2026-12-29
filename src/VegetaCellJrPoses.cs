using System;
using System.Collections.Generic;
using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using VegetaMod.VegetaCode.Cards;

namespace VegetaMod.VegetaCode.Monsters.Cell
{
    // Pictures res://Vegeta/Images/Cell/cell_junior_<rush|kick>_<1..4>.png, cell_junior_hurt_<1..3>.png (3 built: hurt 1 tipped back
    // up), cell_junior_death_<1..3>.png (3 built: death 2 settled flat); flipped to face the players, 2048x1536 canvases centred
    // like his 1024x1536 picture. Poses via VegetaCellSemiMoves.Play.
    public static class VegetaCellJrPoses
    {
        private const string Dir = "res://Vegeta/Images/Cell/cell_junior_";
        public const float Strike = 0.40f;

        private static Texture2D[] Load(string move, int count)
        {
            Texture2D[] t = new Texture2D[5];
            for (int i = 0; i < 5; i++)
            {
                string p = Dir + move + "_" + Math.Min(i + 1, count) + ".png";
                if (!ResourceLoader.Exists(p, "")) { return null; }
                t[i] = ResourceLoader.Load<Texture2D>(p, null, ResourceLoader.CacheMode.Reuse);
            }
            return t;
        }

        private static Creature Prey(Creature jr)
        {
            try
            {
                foreach (Player p in jr.CombatState.Players) { if (p.Creature != null && p.Creature.IsAlive) { return p.Creature; } }
            }
            catch (Exception __caught1) { VegetaMod.VegetaCode.Characters.VegetaLog.Caught(__caught1, "VegetaCellJrPoses"); }
            return null;
        }

        // the pose sequence plus the dash to the player and back
        private static float Attack(Creature jr, string move, float[] starts, float inA, float inB, float outB)
        {
            try
            {
                Sprite2D s = VegetaCellStage.ModelSprite(jr);
                Node2D root = VegetaCellStage.ModelRoot(jr);
                Texture2D[] f = Load(move, 4);
                if (s == null || f == null) { return 0f; }
                VegetaCellSemiMoves.Play(s, f, starts);
                NCombatRoom room = NCombatRoom.Instance;
                Creature prey = Prey(jr);
                NCreature pn = room == null || prey == null ? null : room.GetCreatureNode(prey);
                if (root == null || pn == null) { return Strike; }
                Vector2 home = root.GlobalPosition;
                float h = 1536f * Math.Abs(s.GlobalScale.Y);
                float side = pn.VfxSpawnPosition.X < home.X ? -1f : 1f;
                float dx = (pn.VfxSpawnPosition.X - side * (move == "kick" ? 0.57f : 0.53f) * h) - home.X;
                if (dx * side <= 0f) { return Strike; }
                Tween tw = root.CreateTween();
                tw.TweenMethod(Callable.From<float>(delegate (float t)
                {
                    if (!GodotObject.IsInstanceValid(root)) { return; }
                    float k = 0f;
                    if (t >= inA && t < inB) { float a = (t - inA) / (inB - inA); k = 1f - (1f - a) * (1f - a); }
                    else if (t >= inB && t < starts[3]) { k = 1f; }
                    else if (t >= starts[3] && t < outB) { float a = (t - starts[3]) / (outB - starts[3]); k = (1f - a) * (1f - a); }
                    root.GlobalPosition = new Vector2(home.X + dx * k, home.Y);
                }), 0f, outB, outB);
                tw.TweenCallback(Callable.From(new Action(delegate { if (GodotObject.IsInstanceValid(root)) { root.GlobalPosition = home; } })));
            }
            catch (Exception ex) { GD.PrintErr("[Vegeta][Cell] Cell Jr. " + move + " pose failed: " + ex.Message); }
            return Strike;
        }

        public static float Rush(Creature jr) { return Attack(jr, "rush", VegetaCellSemiMoves.Times(0f, 0.15f, 0.35f, 0.55f, 0.85f, 0.85f), 0.15f, 0.35f, 0.85f); }

        public static float Kick(Creature jr) { return Attack(jr, "kick", VegetaCellSemiMoves.Times(0f, 0.15f, 0.40f, 0.60f, 0.90f, 0.90f), 0.15f, 0.40f, 0.90f); }

        public static void Hit(Creature jr, bool killed)
        {
            try
            {
                Sprite2D s = VegetaCellStage.ModelSprite(jr);
                if (s == null) { return; }
                Texture2D[] hurt = Load("hurt", 3);
                if (killed)
                {
                    Texture2D[] death = Load("death", 3);
                    if (hurt == null || death == null) { return; }
                    Texture2D[] seq = new Texture2D[5];
                    seq[0] = hurt[0]; seq[1] = death[0]; seq[2] = death[1]; seq[3] = death[2]; seq[4] = death[2];
                    VegetaCellSemiMoves.Play(s, seq, VegetaCellSemiMoves.Times(0f, 0.08f, 0.30f, 0.55f, 9f, 9f));
                    return;
                }
                if (hurt == null) { return; }
                VegetaCellSemiMoves.Play(s, hurt, VegetaCellSemiMoves.Times(0f, 0.08f, 0.22f, 0.42f, 0.42f, 0.42f));
                // its resting offset, kept once
                if (!s.HasMeta("vegeta_cell_jr_offset")) { s.SetMeta("vegeta_cell_jr_offset", s.Offset); }
                Vector2 o0 = (Vector2)s.GetMeta("vegeta_cell_jr_offset");
                float push = 22f / Math.Max(0.001f, Math.Abs(s.GlobalScale.X));
                Tween tw = s.CreateTween();
                tw.TweenMethod(Callable.From<float>(delegate (float t)
                {
                    if (!GodotObject.IsInstanceValid(s)) { return; }
                    s.Offset = o0 + new Vector2(push * (t < 0.08f ? 1f : 1f - Mathf.Clamp((t - 0.08f) / 0.52f, 0f, 1f)), 0f);
                }), 0f, 0.6f, 0.6);
            }
            catch (Exception ex) { GD.PrintErr("[Vegeta][Cell] Cell Jr. hurt pose failed: " + ex.Message); }
        }
    }
}
