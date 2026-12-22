using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Combat;
using VegetaMod.VegetaCode.Cards;

namespace VegetaMod.VegetaCode.Presentation
{
    // Dragon Ball Energy counter: stars follow the Energy after each RefreshLabel (see VegetaDragonBall).
    [HarmonyPatch(typeof(NEnergyCounter), "RefreshLabel")]
    public static class VegetaDragonBallRefreshPatch
    {
        public static void Postfix(NEnergyCounter __instance)
        {
            VegetaDragonBall.Apply(__instance);
        }
    }
}
