using System;
using System.Threading.Tasks;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes;

namespace VegetaMod.VegetaCode.Patches
{
    [HarmonyPatch(typeof(NTransition), "FadeOut")]
    public static class VegetaPodIntroFadeOutPatch
    {
        public static void Postfix(NTransition __instance, string transitionPath, ref Task __result)
        {
            try
            {
                __result = VegetaPodIntro.Wrap(__result, __instance, transitionPath);
            }
            catch (Exception ex)
            {
                GD.PrintErr("[Vegeta] pod intro skipped: " + ex.Message);
            }
        }
    }
}
