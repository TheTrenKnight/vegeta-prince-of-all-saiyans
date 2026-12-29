using System;
using System.Collections.Generic;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using VegetaMod.VegetaCode.Cards;
using VegetaMod.VegetaCode.Characters;
using VegetaMod.VegetaCode.Powers;
using VegetaMod.VegetaCode.Presentation;

namespace VegetaMod.VegetaCode.Patches
{
    [HarmonyPatch(typeof(Player), "AfterCombatEnd")]
    public static class VegetaAfterFight
    {
        private static readonly Dictionary<Creature, VegetaAuraForm> s_kept = new Dictionary<Creature, VegetaAuraForm>();

        // the form he still shows after the win (VegetaLookCraft.CurrentForm)
        internal static bool Kept(Creature me, out VegetaAuraForm form)
        {
            form = VegetaAuraForm.Base;
            return me != null && s_kept.Count > 0 && s_kept.TryGetValue(me, out form);
        }

        public static void Prefix(Player __instance, out VegetaAuraForm __state)
        {
            __state = VegetaAuraForm.Base;
            try
            {
                if (__instance != null && __instance.Character is VegetaMod.VegetaCode.Characters.Vegeta && __instance.Creature != null && !__instance.Creature.IsDead && !VegetaGogetaPower.IsFused(__instance.Creature))
                {
                    __state = VegetaAura.CurrentForm(__instance.Creature);
                }
            }
            catch (Exception ex) { VegetaLog.Caught(ex, "VegetaAfterFight"); }
        }

        public static void Postfix(Player __instance, VegetaAuraForm __state)
        {
            if (__state == VegetaAuraForm.Base) { return; }
            try
            {
                Creature me = __instance.Creature;
                NCreature node = NCombatRoom.Instance == null ? null : NCombatRoom.Instance.GetCreatureNode(me);
                Sprite2D model = node == null || node.Visuals == null ? null : node.Visuals.GetNodeOrNull<Sprite2D>(new NodePath("StaticModel"));
                if (!Moving(model)) { VegetaFormVisuals.Refresh(me); return; }
                s_kept[me] = __state;
                Later(me, model);
            }
            catch (Exception ex) { VegetaLog.Caught(ex, "VegetaAfterFight"); }
        }

        private static bool Moving(Sprite2D model)
        {
            return model != null && GodotObject.IsInstanceValid(model) && model.IsInsideTree() && (VegetaPoseHold.PoseRunning(model) || VegetaFrames.FramesRunning(model));
        }

        private static async void Later(Creature me, Sprite2D model)
        {
            try
            {
                SceneTree tree = model.GetTree();
                ulong start = Time.GetTicksMsec();
                while (Moving(model) && Time.GetTicksMsec() - start < 3000) { await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame); }
            }
            catch (Exception ex) { VegetaLog.Caught(ex, "VegetaAfterFight"); }
            s_kept.Remove(me);
            try { if (GodotObject.IsInstanceValid(model) && model.IsInsideTree() && !me.IsDead) { VegetaFormVisuals.Refresh(me); } }
            catch (Exception ex) { VegetaLog.Caught(ex, "VegetaAfterFight"); }
        }
    }
}
