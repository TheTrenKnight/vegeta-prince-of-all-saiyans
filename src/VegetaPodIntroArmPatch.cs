using System;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Screens.CharacterSelect;

namespace VegetaMod.VegetaCode.Patches
{
    [HarmonyPatch(typeof(NCharacterSelectScreen), "StartNewSingleplayerRun")]
    public static class VegetaPodIntroArmPatch
    {
        public static void Prefix()
        {
            try
            {
                VegetaPodIntro.Arm();
            }
            catch (Exception ex)
            {
                GD.PrintErr("[Vegeta] pod intro arm skipped: " + ex.Message);
            }
        }
    }
}
