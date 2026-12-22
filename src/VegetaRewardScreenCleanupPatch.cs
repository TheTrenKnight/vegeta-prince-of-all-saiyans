using System;
using System.Collections.Generic;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Screens;
using MegaCrit.Sts2.Core.Nodes.Screens.CardSelection;
using MegaCrit.Sts2.Core.Nodes.Screens.Overlays;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using VegetaMod.VegetaCode.Presentation;

namespace VegetaMod.VegetaCode.Patches
{
    // Stuck loot fix, narrowed.
    [HarmonyPatch(typeof(RunManager), "EnterRoom")]
    public static class VegetaRewardScreenCleanupPatch
    {
        [HarmonyPriority(800)]
        public static void Prefix(RunManager __instance, AbstractRoom room)
        {
            try
            {
                IRunState run = VegetaGameInternals.RunOf(__instance);
                if (run != null && !VegetaMod.VegetaCode.Events.VegetaEvents.HasVegeta(run)) { return; }
                NOverlayStack stack = NOverlayStack.Instance;
                if (stack == null || room == null) { return; }
                List<IOverlayScreen> all = VegetaGameInternals.Get<List<IOverlayScreen>>(VegetaGameInternals.OverlayStackOverlays, stack);
                if (all == null) { return; }
                foreach (IOverlayScreen screen in new List<IOverlayScreen>(all))
                {
                    if (screen is NRewardsScreen || screen is NCardRewardSelectionScreen)
                    {
                        stack.Remove(screen);
                        Node node = screen as Node;
                        if (node != null && GodotObject.IsInstanceValid(node) && node.IsInsideTree()) { node.QueueFree(); }
                    }
                }
            }
            catch (Exception ex)
            {
                GD.PrintErr("[Vegeta] leftover reward screen clean-up failed: " + ex.Message);
            }
        }
    }
}
