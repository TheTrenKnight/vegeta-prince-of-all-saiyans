using System;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Models;
using VegetaMod.VegetaCode.Events;
using VegetaMod.VegetaCode.Relics;

namespace VegetaMod.VegetaCode.Patches
{
    // Each saved ID is read by ModelId.Deserialize; this hands back the current ID for an old one (Watcher does the same for its
    // cards).
    [HarmonyPatch(typeof(ModelId), "Deserialize")]
    public static class VegetaLegacyIdPatch
    {
        public static void Postfix(ref ModelId __result)
        {
            try
            {
                if (__result == null || __result.Entry == null) { return; }
                if (__result.Category == "RELIC" && __result.Entry == "VEGETAMOD-SAIYAN_SCOUTER")
                {
                    __result = ((AbstractModel)ModelDb.Relic<VegetaSaiyanScouter>()).Id;
                }
                else if (__result.Category == "EVENT" && __result.Entry == "VEGETA_STORY_OF_CONQUEST")
                {
                    __result = ((AbstractModel)ModelDb.Event<VegetaMemoriesOfCruelty>()).Id;
                }
            }
            catch (Exception ex)
            {
                GD.PrintErr("[Vegeta] old save ID not carried over: " + ex.Message);
            }
        }
    }
}
