using System;
using System.Threading.Tasks;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Models.Powers;

namespace VegetaMod.VegetaCode.Powers
{
    [HarmonyPatch(typeof(VigorPower), "AfterAttack")]
    public static class VegetaVigorPausePatch
    {
        internal static bool Quick;

        public static void Prefix(VigorPower __instance)
        {
            Quick = __instance != null && __instance.Owner != null && VegetaGogetaPower.IsFused(__instance.Owner);
        }

        // the removal runs through before the call comes back (nothing in it waits but these pauses); switched off again in any case
        public static Exception Finalizer(Exception __exception)
        {
            Quick = false;
            return __exception;
        }
    }

    [HarmonyPatch(typeof(Cmd), "CustomScaledWait")]
    public static class VegetaVigorPauseWaitPatch
    {
        public static bool Prefix(ref Task __result)
        {
            if (!VegetaVigorPausePatch.Quick) { return true; }
            __result = Task.CompletedTask;
            return false;
        }
    }
}
