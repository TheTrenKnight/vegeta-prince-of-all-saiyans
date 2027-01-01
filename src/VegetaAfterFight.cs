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
        private static readonly HashSet<Creature> s_evolved = new HashSet<Creature>();   // his kept Blue is Blue Evolved

        // Blue Evolved, or still shown as it after the win (looks only)
        internal static bool LooksEvolved(Creature me) { return VegetaSuperSaiyanBlueEvolvedPower.IsEvolved(me) || (me != null && s_evolved.Count > 0 && s_evolved.Contains(me)); }

        [HarmonyPatch(typeof(MegaCrit.Sts2.Core.Hooks.Hook), "AfterCombatEnd")]
        public static class WonPatch
        {
            public static void Prefix(MegaCrit.Sts2.Core.Runs.IRunState runState)
            {
                if (runState == null) { return; }
                foreach (Player p in ((MegaCrit.Sts2.Core.Runs.IPlayerCollection)runState).Players)
                {
                    try
                    {
                        Creature me = p == null || !(p.Character is VegetaMod.VegetaCode.Characters.Vegeta) ? null : p.Creature;
                        if (me == null || me.IsDead || VegetaGogetaPower.IsFused(me) || s_kept.ContainsKey(me)) { continue; }
                        bool evolved = VegetaSuperSaiyanBlueEvolvedPower.IsEvolved(me);
                        if (!evolved && !me.HasPower<VegetaSuperSaiyan4Power>() && !me.HasPower<VegetaUltraEgoPower>() && !me.HasPower<VegetaUltraEgoDestroyerPower>() && !me.HasPower<VegetaSuperVegetaPower>()) { continue; }
                        NCreature node = NCombatRoom.Instance == null ? null : NCombatRoom.Instance.GetCreatureNode(me);
                        Sprite2D model = node == null || node.Visuals == null ? null : node.Visuals.GetNodeOrNull<Sprite2D>(new NodePath("StaticModel"));
                        if (!Moving(model)) { continue; }
                        s_kept[me] = VegetaAura.CurrentForm(me);
                        if (evolved) { s_evolved.Add(me); }
                        Later(me, model, true);
                    }
                    catch (Exception ex) { VegetaLog.Caught(ex, "VegetaAfterFight"); }
                }
            }
        }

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
                if (s_kept.ContainsKey(me)) { return; }   // noted by WonPatch
                NCreature node = NCombatRoom.Instance == null ? null : NCombatRoom.Instance.GetCreatureNode(me);
                Sprite2D model = node == null || node.Visuals == null ? null : node.Visuals.GetNodeOrNull<Sprite2D>(new NodePath("StaticModel"));
                if (!Moving(model)) { VegetaFormVisuals.Refresh(me); return; }
                s_kept[me] = __state;
                Later(me, model, false);
            }
            catch (Exception ex) { VegetaLog.Caught(ex, "VegetaAfterFight"); }
        }

        private static bool Moving(Sprite2D model)
        {
            return model != null && GodotObject.IsInstanceValid(model) && model.IsInsideTree() && (VegetaPoseHold.PoseRunning(model) || VegetaFrames.FramesRunning(model));
        }

        // <settle>: his last move's closing picture comes a moment after its pose ends; the form stays until he stands in base (or nothing moved for .4 s)
        private static bool Settling(Creature me, Sprite2D model, ref ulong still)
        {
            if (model == null || !GodotObject.IsInstanceValid(model) || !model.IsInsideTree()) { return false; }
            ulong now = Time.GetTicksMsec();
            if (Moving(model)) { still = now; }
            return now - still < 400 && !(!Moving(model) && model.Texture != null && model.Texture.ResourcePath == VegetaSpriteChooser.IdleSprite(me));
        }

        private static async void Later(Creature me, Sprite2D model, bool settle)
        {
            try
            {
                SceneTree tree = model.GetTree();
                ulong start = Time.GetTicksMsec(), still = start;
                while ((settle ? Settling(me, model, ref still) : Moving(model)) && Time.GetTicksMsec() - start < 3000) { await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame); }
            }
            catch (Exception ex) { VegetaLog.Caught(ex, "VegetaAfterFight"); }
            s_kept.Remove(me);
            s_evolved.Remove(me);
            try { if (GodotObject.IsInstanceValid(model) && model.IsInsideTree() && !me.IsDead) { VegetaFormVisuals.Refresh(me); } }
            catch (Exception ex) { VegetaLog.Caught(ex, "VegetaAfterFight"); }
        }
    }
}
