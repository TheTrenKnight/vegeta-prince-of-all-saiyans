using System;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Screens.CharacterSelect;

namespace VegetaMod.VegetaCode.Patches
{
    // Saiyan-pod intro in co-op: arms the intro when a new multiplayer run starts from character select, on the host and on every
    // client (each peer's BeginRun -> StartNewMultiplayerRun plays its own transition).
    [HarmonyPatch(typeof(NCharacterSelectScreen), "StartNewMultiplayerRun")]
    public static class VegetaPodIntroArmMpPatch
    {
        public static void Prefix()
        {
            try
            {
                VegetaPodIntro.Arm();
            }
            catch (Exception ex)
            {
                GD.PrintErr("[Vegeta] pod intro (co-op) arm skipped: " + ex.Message);
            }
        }
    }
}
