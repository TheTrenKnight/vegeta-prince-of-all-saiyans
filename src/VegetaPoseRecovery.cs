using System;
using System.Collections.Generic;
using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Nodes.Combat;

namespace VegetaMod.VegetaCode.Characters
{
    public static class VegetaPoseRecovery
    {
        public static Texture2D RestTexture(Sprite2D sprite, Texture2D remembered)
        {
            try
            {
                if (sprite == null || !GodotObject.IsInstanceValid(sprite)) { return remembered; }
                Node node = sprite;
                while (node != null)
                {
                    NCreature nc = node as NCreature;
                    if (nc != null)
                    {
                        Creature creature = nc.Entity;
                        if (creature == null || creature.IsDead || !VegetaSpriteChooser.IsVegeta(creature)) { return remembered; }
                        string path = VegetaSpriteChooser.IdleSprite(creature);
                        if (string.IsNullOrEmpty(path) || !ResourceLoader.Exists(path, "")) { return remembered; }
                        return ResourceLoader.Load<Texture2D>(path, null, ResourceLoader.CacheMode.Reuse) ?? remembered;
                    }
                    node = node.GetParent();
                }
            }
            catch (Exception ex) { GD.PrintErr("[Vegeta] resting pose lookup failed: " + ex.Message); }
            return remembered;
        }

        // Deadlines use wall-clock milliseconds.
        public static void RestoreIfLatest(Sprite2D sprite, bool crossfade, Dictionary<ulong, ulong> ends, Action<Sprite2D, bool> done)
        {
            if (sprite == null || !GodotObject.IsInstanceValid(sprite)) { return; }
            ulong id = sprite.GetInstanceId();
            ulong end;
            if (ends.TryGetValue(id, out end))
            {
                ulong now = Time.GetTicksMsec();
                if (now + 40 < end && sprite.IsInsideTree())
                {
                    SceneTree tree = sprite.GetTree();
                    if (tree != null)
                    {
                        tree.CreateTimer((end - now) / 1000.0 + 0.02, true, false, true).Timeout += delegate
                        {
                            RestoreIfLatest(sprite, crossfade, ends, done);
                        };
                        return;
                    }
                }
                ends.Remove(id);
            }
            if (done != null) { done(sprite, crossfade); }
        }
    }
}
