using System;
using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using VegetaMod.VegetaCode.Characters;
using VegetaMod.VegetaCode.Presentation;

namespace VegetaMod.VegetaCode.Monsters.Cell
{
    // Nothing else ever sets or takes away this pose. Every frame it asks whether Impact is still what he does next
    // (ChargesBigBang); a stun, a broken form or his death make him drop it (Drop), and after a stun he raises it again on the turn
    // before Impact. When he stops, or when the effect ends in any other way (an error, the room closing), Release puts his standing
    // picture and his intent back. A picture that somebody else has set is never touched.
    public static class VegetaCellOrbHold
    {
        private const string Dir = "res://Vegeta/Images/Cell/";
        private const float Gap = 26f;
        internal const float Grown = 1.35f;

        private static VegetaKiScene s_scene;
        private static Sprite2D s_him;
        private static Control s_icon;
        private static Vector2 s_rest, s_put;
        private static int s_z;
        internal static Vector2 Middle;                    // where the orb is on the screen, and how big it is there
        internal static float Wide;

        internal static float Reached;                     // the orb's radius now, for Big Bang Impact

        // the game resets the fight (VegetaFightReset)
        public static void ForgetSprites() { s_scene = null; s_him = null; s_icon = null; Reached = 0f; }

        public static bool Holding(Sprite2D s) { return s != null && s_scene != null && s_scene.Alive && s_him == s; }

        public static void Begin(CellBoss boss)
        {
            try
            {
                NCombatRoom room = NCombatRoom.Instance;
                Sprite2D s = VegetaCellStage.ModelSprite(boss.Creature);
                Node layer = room == null ? null : room.CombatVfxContainer;
                if (s == null || layer == null || Holding(s) || !VegetaCellBossBrain.ChargesBigBang(boss)) { return; }
                End();
                Texture2D[] f = VegetaCellSemiMoves.FramesOf(Dir + "cell_perfect_bba");
                if (f == null) { return; }
                Texture2D arms = f[0], over = f[2];
                bool broken = false;
                NCreature node = room.GetCreatureNode(boss.Creature);
                s_him = s; Reached = 0f;
                VegetaKiScene mine = null;
                mine = VegetaKiCellFx.OrbCharge(layer, s, delegate (float t)
                {
                    if (!VegetaCellBossBrain.ChargesBigBang(boss)) { broken = true; return -1f; }
                    Texture2D pose = t < 0.10f ? null : t < 0.35f ? arms : over;
                    if (pose != null && s.Texture != pose && (s.Texture == arms || s.Texture == over || IsPerfect(s.Texture))) { s.Texture = pose; }
                    Aside(node, VegetaKiPen.Soft(VegetaKiPen.Win(t, 0.35f, 0.90f)));
                    return t;
                }, delegate
                {
                    if (s_him == s) { s_scene = null; s_him = null; }
                    Release(s, arms, over);
                    if (broken) { Drop(boss.Creature, s); }
                });
                s_scene = mine;
                if (mine == null) { s_him = null; }
            }
            catch (Exception ex) { GD.PrintErr("[Vegeta][Cell] Big Bang charge failed: " + ex.Message); End(); }
        }

        public static void End()
        {
            VegetaKiScene q = s_scene;
            s_scene = null; s_him = null;
            if (q != null) { q.Stop(); }
        }

        // stunned, killed, or his form is broken: the orb bursts and he is thrown back (his heavy hurt pictures); from there he stands, he does not go back to the charge
        private static void Drop(Creature me, Sprite2D s)
        {
            if (s == null || !GodotObject.IsInstanceValid(s) || !s.IsInsideTree()) { return; }
            NCombatRoom room = NCombatRoom.Instance;
            if (room != null) { VegetaKiCellFx.OrbBreak(room.CombatVfxContainer, s, Reached); }
            VegetaCellHurt.Hit(me, VegetaCellHurt.HeavyDamage, false);
        }

        // the hit that ends his form, before the next frame could see it: Hit itself throws him back
        internal static void Knocked(Sprite2D s)
        {
            if (!Holding(s)) { return; }
            End();
            NCombatRoom room = NCombatRoom.Instance;
            if (room != null) { VegetaKiCellFx.OrbBreak(room.CombatVfxContainer, s, Reached); }
        }

        private static bool IsPerfect(Texture2D t) { return t != null && t.ResourcePath == Dir + "full_power_cell.png"; }

        private static void Release(Sprite2D s, Texture2D arms, Texture2D over)
        {
            Lower();
            if (s == null || !GodotObject.IsInstanceValid(s) || (s.Texture != arms && s.Texture != over)) { return; }
            Texture2D stand = VegetaCellSemiMoves.Standing(s);
            if (!VegetaCellSemiMoves.IsStanding(stand)) { stand = ResourceLoader.Load<Texture2D>(Dir + "full_power_cell.png", null, ResourceLoader.CacheMode.Reuse); }
            if (stand != null) { s.Texture = stand; }
        }

        private static void Aside(NCreature n, float part)
        {
            Control c = n == null || !GodotObject.IsInstanceValid(n) ? null : n.IntentContainer;
            if (c == null || !GodotObject.IsInstanceValid(c)) { return; }
            if (s_icon != c) { Lower(); s_icon = c; s_rest = c.Position; s_z = c.ZIndex; }
            else if (c.Position.DistanceTo(s_put) > 0.5f) { s_rest = c.Position; }   // the game has placed it anew
            CanvasItem holder = c.GetParent() as CanvasItem;
            if (holder == null || Wide <= 0f) { return; }
            Transform2D here = holder.GetGlobalTransform().AffineInverse();
            float half = 0f;
            foreach (Node one in c.GetChildren()) { Control icon = one as Control; if (icon != null) { half = Math.Max(half, icon.Size.X * 0.5f); } }
            Vector2 middle = here * Middle, size = c.Size * c.Scale;
            Vector2 to = new Vector2(middle.X - Wide * here.Scale.X - Gap - Math.Max(half, 40f) - size.X * 0.5f, middle.Y - size.Y * 0.5f);
            s_put = s_rest.Lerp(to, part);
            c.Position = s_put;
            c.ZIndex = Math.Max(s_z, 45);      // over the ki that streams into the orb
        }

        private static void Lower()
        {
            Control c = s_icon;
            s_icon = null;
            if (c == null || !GodotObject.IsInstanceValid(c)) { return; }
            c.ZIndex = s_z;
            if (c.Position.DistanceTo(s_put) <= 0.5f) { c.Position = s_rest; }
        }
    }
}
