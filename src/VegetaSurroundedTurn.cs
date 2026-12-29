using System;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using VegetaMod.VegetaCode.Characters;

namespace VegetaMod.VegetaCode.Presentation
{
    [HarmonyPatch(typeof(SurroundedPower), "FaceDirection")]
    public static class VegetaSurroundedTurn
    {
        // the new side is set before the routine first waits, so it is known here
        public static void Postfix(SurroundedPower __instance)
        {
            try
            {
                Creature me = __instance.Owner;
                if (me == null || me.IsDead || !VegetaSpriteChooser.IsVegeta(me)) { return; }
                NCombatRoom room = NCombatRoom.Instance;
                NCreature node = room == null ? null : room.GetCreatureNode(me);
                Sprite2D model = node == null || node.Visuals == null ? null : node.Visuals.GetNodeOrNull<Sprite2D>(new NodePath("StaticModel"));
                if (model == null) { return; }
                if (VegetaPoseHold.PoseRunning(model)) { VegetaPoseGuard.ShowAfterPose(model); }
                else { VegetaSpriteChooser.FaceNearest(me, model); }
            }
            catch (Exception ex) { VegetaLog.Caught(ex, "VegetaSurroundedTurn"); }
        }
    }
}
