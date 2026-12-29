using System;
using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Vfx.Utilities;
using VegetaMod.VegetaCode.Powers;
using VegetaMod.VegetaCode.Cards;

namespace VegetaMod.VegetaCode.Monsters.Cell
{
    // Perfect Cell's Full Power Surge.
    public static class VegetaCellFullPower
    {
        private const string Games2 = "res://Vegeta/Images/Cell/cell_perfect_games_2.png";
        private const float Grow = 1.08f;
        private const string Meta = "vegeta_cell_full_power";
        private const string MetaPos = "vegeta_cell_full_power_pos";

        public static void Play(Creature boss)
        {
            try
            {
                Sprite2D s = VegetaCellStage.ModelSprite(boss);
                Node2D root = VegetaCellStage.ModelRoot(boss);
                NCombatRoom room = NCombatRoom.Instance;
                Node layer = room == null ? null : room.CombatVfxContainer;
                if (s == null || root == null || layer == null || !GodotObject.IsInstanceValid(s)) { return; }
                // the pose: arms wide for 1.25 s
                Texture2D arms = ResourceLoader.Exists(Games2, "") ? ResourceLoader.Load<Texture2D>(Games2, null, ResourceLoader.CacheMode.Reuse) : null;
                if (arms != null)
                {
                    Texture2D[] f = new Texture2D[5]; for (int i = 0; i < 5; i++) { f[i] = arms; }
                    VegetaCellSemiMoves.Play(s, f, VegetaCellSemiMoves.Times(0.15f, 0.4f, 0.7f, 1.0f, 1.2f, 1.25f));
                }
                float h = VegetaCellSemiMoves.ScreenHeight(s);
                Vector2 mid = s.GlobalPosition;
                Vector2 feet = mid + new Vector2(0f, h * 0.5f);
                Tween tw = s.CreateTween(); tw.SetParallel(true);
                // shake 0.28-0.75 s
                Vector2 home = s.Position;
                for (int i = 0; i < 14; i++)
                {
                    float amp = h * 0.006f * (1f - i / 14f) * (i % 2 == 0 ? 1f : -1f);
                    tw.TweenProperty(s, "position", home + new Vector2(amp, 0f), 0.03f).SetDelay(0.28f + i * 0.034f);
                }
                tw.TweenProperty(s, "position", home, 0.03f).SetDelay(0.76f);
                if (!root.HasMeta(Meta))
                {
                    root.SetMeta(Meta, new Vector2(root.Scale.X, root.Scale.Y));
                    root.SetMeta(MetaPos, new Vector2(root.Position.X, root.Position.Y));
                    Vector2 origin = root.GlobalPosition;
                    Vector2 keep = origin + (feet - origin) * (1f - Grow);
                    tw.TweenProperty(root, "scale", root.Scale * Grow, 0.25f).SetDelay(0.3f);
                    tw.TweenProperty(root, "global_position", keep, 0.25f).SetDelay(0.3f);
                }
                float[] left = { 1f };
                VegetaMod.VegetaCode.Presentation.VegetaKiCellFx.FullPower(layer, s, delegate { return left[0]; });
                CellFullPowerSurgePower p0 = boss.GetPower<CellFullPowerSurgePower>();
                decimal start = p0 == null ? 1m : Math.Max(1m, p0.Amount);
                Keep(boss, s, root, left, start);
            }
            catch (Exception ex) { GD.PrintErr("[Vegeta][Cell] Full Power Surge fx failed: " + ex.Message); }
        }

        // every 0.25 s: the aura follows him and fades with the surge's Strength; when the surge is gone (or he is), size and aura go
        private static void Keep(Creature boss, Sprite2D s, Node2D root, float[] left, decimal start)
        {
            SceneTree tree = Engine.GetMainLoop() as SceneTree;
            if (tree == null) { return; }
            tree.CreateTimer(0.25, true, false, false).Timeout += delegate
            {
                try
                {
                    bool valid = s != null && GodotObject.IsInstanceValid(s);
                    CellFullPowerSurgePower p = boss == null || boss.IsDead ? null : boss.GetPower<CellFullPowerSurgePower>();
                    if (!valid || p == null || p.Amount <= 0m)
                    {
                        left[0] = 0f;
                        // his size and place back
                        if (root != null && GodotObject.IsInstanceValid(root) && root.HasMeta(Meta))
                        {
                            Vector2 sc = (Vector2)root.GetMeta(Meta);
                            Vector2 pos = root.HasMeta(MetaPos) ? (Vector2)root.GetMeta(MetaPos) : root.Position;
                            root.RemoveMeta(Meta);
                            if (root.HasMeta(MetaPos)) { root.RemoveMeta(MetaPos); }
                            Tween back = root.CreateTween(); back.SetParallel(true);
                            back.TweenProperty(root, "scale", sc, 0.3f);
                            back.TweenProperty(root, "position", pos, 0.3f);
                        }
                        return;
                    }
                    left[0] = Math.Max(0.01f, (float)(p.Amount / start));
                    Keep(boss, s, root, left, start);
                }
                catch (Exception ex) { GD.PrintErr("[Vegeta][Cell] Full Power aura: " + ex.Message); left[0] = 0f; }
            };
        }

    }
}
