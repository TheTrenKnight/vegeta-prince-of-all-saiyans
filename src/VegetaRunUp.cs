using System;
using System.Collections.Generic;
using Godot;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using VegetaMod.VegetaCode.Characters;

namespace VegetaMod.VegetaCode.Presentation
{
    // Only his picture moves (NCreature.Visuals), as VegetaKiHits does it for Combo Extender and the others; the damage and its
    // timing are not touched.
    internal static class VegetaRunUp
    {
        private sealed class Way { public float Hit, Stay, Near; public Way(float hit, float stay, float near) { Hit = hit; Stay = stay; Near = near; } }

        private const float Back = 0.24f, Second = 0.60f;

        private static readonly Dictionary<string, Way> Ways = new Dictionary<string, Way>
        {
            { "VEGETAMOD-VEGETA_STRIKE", new Way(0.115f, 0.36f, 300f) },
            { "VEGETAMOD-VEGETA_DIVE_KICK", new Way(0.115f, 0.42f, 300f) },
            { "VEGETAMOD-VEGETA_DRAGON_THROW", new Way(0.115f, 0.40f, 240f) },
            { "VEGETAMOD-VEGETA_SUPERMASSIVE_UPPERCUT", new Way(0.115f, 0.40f, 170f) },
            { "VEGETAMOD-VEGETA_POWERFUL_OVERHAND_STRIKE", new Way(0.115f, 0.72f, 300f) },   // 3 blows, 0.21 s apart
            { "VEGETAMOD-VEGETA_DIRTY_FIREWORKS", new Way(0.115f, 0.90f, 300f) },            // 4 blows
            { "VEGETAMOD-VEGETA_ALL_OUT_ATTACK", new Way(0.115f, 0.46f, 300f) },
            { "VEGETAMOD-VEGETA_GOGETA_STRIKE", new Way(0.115f, 0.38f, 300f) },
            { "VEGETAMOD-VEGETA_VEGITO_STRIKE", new Way(0.11f, 0.38f, 300f) },
        };

        private sealed class Going { public VegetaKiScene Scene; public float X, T, Leave; public bool Throw; }

        private static readonly Dictionary<ulong, Going> s_going = new Dictionary<ulong, Going>();
        private static Creature s_twice;   // Dragon Throw will throw twice: he waits there for the second one

        // the game resets the fight (VegetaFightReset)
        internal static void ForgetFights() { s_going.Clear(); s_twice = null; }

        // how long his attack picture has to stay up for this card; 0: not one of them
        internal static float Hold(string id) { Way w; return id != null && Ways.TryGetValue(id, out w) ? w.Hit + w.Stay : 0f; }

        internal static void WaitForSecond(Creature me)
        {
            NCombatRoom room = NCombatRoom.Instance;
            NCreature node = room == null || me == null ? null : room.GetCreatureNode(me);
            Going g;
            if (node != null && s_going.TryGetValue(node.GetInstanceId(), out g) && g.Throw && g.T < 0.1f) { g.Leave += Second; s_twice = null; return; }
            s_twice = me;
        }

        // no second throw after all: back now
        internal static void Leave(Creature me)
        {
            s_twice = null;
            NCombatRoom room = NCombatRoom.Instance;
            NCreature node = room == null || me == null ? null : room.GetCreatureNode(me);
            Going g;
            if (node != null && s_going.TryGetValue(node.GetInstanceId(), out g)) { g.Leave = Mathf.Min(g.Leave, g.T + 0.12f); }
        }

        // <lead>: he winds up that long on the way before his blow (Dragon Throw)
        internal static void Go(string id, Creature me, CardPlay play, float lead = 0f)
        {
            try
            {
                Way w;
                Creature target = play == null ? null : play.Target;
                if (id == null || me == null || target == null || target == me || me.IsDead || !Ways.TryGetValue(id, out w)) { return; }
                NCombatRoom room = NCombatRoom.Instance;
                NCreature node = room == null ? null : room.GetCreatureNode(me), foe = room == null ? null : room.GetCreatureNode(target);
                Sprite2D model = node == null || node.Visuals == null ? null : node.Visuals.GetNodeOrNull<Sprite2D>("StaticModel");
                if (model == null || model.Texture == null || foe == null || room.CombatVfxContainer == null) { return; }
                ulong key = node.GetInstanceId();
                Going old; float from = 0f;
                if (s_going.TryGetValue(key, out old))   // the next blow while he is still out there: on from where he is
                {
                    from = old.X;
                    if (old.Scene != null) { old.Scene.Stop(); }   // puts him back; set again below, before anything is drawn
                }
                float g = VegetaKiScene.Unit(model), side = model.FlipH ? -1f : 1f;
                float far = side * Mathf.Max(0f, (foe.VfxSpawnPosition.X - model.ToGlobal(model.GetRect().GetCenter()).X) * side / g - w.Near);
                Going now = new Going();
                now.X = from; now.Leave = lead + w.Hit + w.Stay + (s_twice == me ? Second : 0f); now.Throw = id == VegetaDiveKickPose.Throw;
                s_twice = null;
                s_going[key] = now;
                now.Scene = VegetaKiScene.Run(room.CombatVfxContainer, model, g, 3f, false, delegate (VegetaKiScene s, float t)
                {
                    now.T = t;
                    if (t >= now.Leave + Back) { s.Stop(); return; }
                    now.X = Mathf.Lerp(from, far, VegetaKiPen.Out(VegetaKiPen.Win(t, 0f, lead + w.Hit))) * (1f - VegetaKiPen.Soft(VegetaKiPen.Win(t, now.Leave, now.Leave + Back)));
                    s.Move(node, new Vector2(now.X, 0f));
                });
                if (now.Scene == null) { s_going.Remove(key); return; }
                if (from != 0f) { now.Scene.Move(node, new Vector2(from, 0f)); }
                now.Scene.After = delegate { Going last; if (s_going.TryGetValue(key, out last) && last == now) { s_going.Remove(key); } };
            }
            catch (Exception ex) { VegetaLog.Caught(ex, "VegetaRunUp"); }   // the blow never waits for a picture
        }
    }
}
