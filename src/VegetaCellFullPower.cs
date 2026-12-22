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
        private static readonly Color Green = new Color(0.55f, 1f, 0.35f);
        private static readonly Color Gold = new Color(1f, 0.9f, 0.35f);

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
                // flash + aura burst at 0.28 s
                Sprite2D flash = VegetaCellSemiMoves.Glow(layer, mid, h * 0.8f, 5);
                Sprite2D aura = VegetaCellSemiMoves.Glow(layer, mid, h * 0.55f, -1);
                Sprite2D aura2 = VegetaCellSemiMoves.Glow(layer, mid - new Vector2(0f, h * 0.05f), h * 0.45f, -1);
                flash.Modulate = new Color(1f, 1f, 0.9f, 0f);
                aura.Modulate = new Color(Green.R, Green.G, Green.B, 0f);
                aura2.Modulate = new Color(Gold.R, Gold.G, Gold.B, 0f);
                aura.Scale = new Vector2(aura.Scale.X * 0.75f, aura.Scale.Y * 1.25f);
                aura2.Scale = new Vector2(aura2.Scale.X * 0.7f, aura2.Scale.Y * 1.25f);
                tw.TweenProperty(flash, "modulate:a", 0.9f, 0.04f).SetDelay(0.27f);
                tw.TweenProperty(flash, "modulate:a", 0f, 0.3f).SetDelay(0.31f);
                tw.TweenProperty(aura, "modulate:a", 0.85f, 0.1f).SetDelay(0.28f);
                tw.TweenProperty(aura2, "modulate:a", 0.6f, 0.1f).SetDelay(0.28f);
                tw.TweenProperty(aura, "scale", aura.Scale * 1.25f, 0.3f).SetDelay(0.28f);
                tw.TweenProperty(aura, "modulate:a", 0f, 0.6f).SetDelay(0.6f);
                tw.TweenProperty(aura2, "modulate:a", 0f, 0.6f).SetDelay(0.6f);
                tw.TweenCallback(Callable.From(() => { Free(flash); Free(aura); Free(aura2); })).SetDelay(1.3f);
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
                // shockwave ring + dust along the floor
                Line2D ring = new Line2D(); ring.Width = h * 0.012f; ring.DefaultColor = new Color(0.8f, 1f, 0.6f, 0f); ring.ZIndex = -1;
                layer.AddChildSafely(ring);
                Tween rt = ring.CreateTween();
                rt.TweenMethod(Callable.From<float>(delegate (float u)
                {
                    if (!GodotObject.IsInstanceValid(ring)) { return; }
                    ring.ClearPoints();
                    for (int k = 0; k <= 40; k++)
                    {
                        float a = Mathf.Tau * k / 40f;
                        ring.AddPoint(feet + new Vector2(Mathf.Cos(a) * h * (0.1f + 0.55f * u), Mathf.Sin(a) * h * (0.025f + 0.12f * u)));
                    }
                    ring.DefaultColor = new Color(0.8f, 1f, 0.6f, 0.8f * (1f - u));
                }), 0f, 1f, 0.6f).SetDelay(0.3f);
                rt.TweenCallback(Callable.From(() => Free(ring)));
                for (int i = 0; i < 12; i++)
                {
                    float side = i % 2 == 0 ? -1f : 1f;
                    Sprite2D d = VegetaCellSemiMoves.Glow(layer, feet, h * 0.04f, -1);
                    d.Material = null;
                    d.Modulate = new Color(0.75f, 0.68f, 0.55f, 0f);
                    float st = 0.32f + 0.01f * i;
                    Vector2 to = feet + new Vector2(side * h * (0.25f + 0.04f * i), -h * (0.03f + 0.005f * i));
                    tw.TweenProperty(d, "modulate:a", 0.55f, 0.05f).SetDelay(st);
                    tw.TweenProperty(d, "global_position", to, 0.9f).SetDelay(st);
                    tw.TweenProperty(d, "scale", d.Scale * 3f, 0.9f).SetDelay(st);
                    tw.TweenProperty(d, "modulate:a", 0f, 0.8f).SetDelay(st + 0.1f);
                    tw.TweenCallback(Callable.From(() => Free(d))).SetDelay(st + 0.95f);
                }
                // ki lightning around him 0.3-1.2 s, re-drawn every 0.1 s
                Line2D[] bolts = new Line2D[6];
                for (int i = 0; i < bolts.Length; i++)
                {
                    bolts[i] = new Line2D(); bolts[i].Width = h * 0.005f; bolts[i].DefaultColor = new Color(0.85f, 1f, 0.55f, 0.9f);
                    bolts[i].Material = VegetaMod.VegetaCode.Characters.VegetaFxKit.Additive(); bolts[i].ZIndex = 5;
                    layer.AddChildSafely(bolts[i]);
                }
                RandomNumberGenerator rng = new RandomNumberGenerator();
                Tween bt = s.CreateTween();
                bt.TweenInterval(0.3f);
                for (int step = 0; step < 9; step++)
                {
                    int st2 = step;
                    bt.TweenCallback(Callable.From(() =>
                    {
                        for (int i = 0; i < bolts.Length; i++)
                        {
                            Line2D b = bolts[i];
                            if (!GodotObject.IsInstanceValid(b)) { continue; }
                            b.ClearPoints();
                            if ((st2 + i) % 3 == 0) { continue; }
                            Vector2 p = mid + new Vector2(rng.RandfRange(-0.25f, 0.25f) * h, rng.RandfRange(-0.45f, 0.4f) * h);
                            for (int k = 0; k < 6; k++) { b.AddPoint(p); p += new Vector2(rng.RandfRange(-0.06f, 0.06f) * h, rng.RandfRange(-0.07f, 0.07f) * h); }
                        }
                    }));
                    bt.TweenInterval(0.1f);
                }
                bt.TweenCallback(Callable.From(() => { foreach (Line2D b in bolts) { Free(b); } }));
                // the lasting aura while the surge lasts
                Sprite2D linger = VegetaCellSemiMoves.Glow(layer, mid, h * 0.5f, -1);
                linger.Modulate = new Color(Green.R * 0.9f + Gold.R * 0.1f, Green.G, Green.B * 0.8f + Gold.B * 0.2f, 0f);
                linger.Scale = new Vector2(linger.Scale.X * 0.75f, linger.Scale.Y * 1.3f);
                CellFullPowerSurgePower p0 = boss.GetPower<CellFullPowerSurgePower>();
                decimal start = p0 == null ? 1m : Math.Max(1m, p0.Amount);
                Keep(boss, s, root, linger, start, 0.6f);
            }
            catch (Exception ex) { GD.PrintErr("[Vegeta][Cell] Full Power Surge fx failed: " + ex.Message); }
        }

        // every 0.25 s: the aura follows him and fades with the surge's Strength; when the surge is gone (or he is), size and aura go
        private static void Keep(Creature boss, Sprite2D s, Node2D root, Sprite2D linger, decimal start, float t)
        {
            SceneTree tree = Engine.GetMainLoop() as SceneTree;
            if (tree == null) { return; }
            tree.CreateTimer(0.25, true, false, false).Timeout += delegate
            {
                try
                {
                    bool valid = s != null && GodotObject.IsInstanceValid(s) && linger != null && GodotObject.IsInstanceValid(linger);
                    CellFullPowerSurgePower p = boss == null || boss.IsDead ? null : boss.GetPower<CellFullPowerSurgePower>();
                    if (!valid || p == null || p.Amount <= 0m)
                    {
                        Free(linger);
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
                    float share = (float)(p.Amount / start);
                    float pulse = 0.28f + 0.1f * Mathf.Sin(t * 9f);
                    float rise = Mathf.Clamp(t / 0.4f, 0f, 1f);
                    linger.GlobalPosition = s.GlobalPosition;
                    linger.Modulate = new Color(linger.Modulate.R, linger.Modulate.G, linger.Modulate.B, pulse * rise * Mathf.Clamp(share, 0.25f, 1f));
                    Keep(boss, s, root, linger, start, t + 0.25f);
                }
                catch (Exception ex) { GD.PrintErr("[Vegeta][Cell] Full Power aura: " + ex.Message); Free(linger); }
            };
        }

        private static void Free(Node n)
        {
            if (n != null && GodotObject.IsInstanceValid(n)) { n.QueueFree(); }
        }
    }
}
