using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using MegaCrit.Sts2.Core.Factories;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.CardPools;
using VegetaMod.VegetaCode.Cards.Curse;

namespace VegetaMod.VegetaCode.Patches
{
    [HarmonyPatch(typeof(CardFactory), "GetDefaultTransformationOptions")]
    public static class VegetaClownsGrinTransformPatch
    {
        internal static readonly MethodInfo Filter = AccessTools.Method(typeof(CardFactory), "GetFilteredTransformationOptions");   // the game's own rules

        public static bool Prefix(ref IEnumerable<CardModel> __result, CardModel original, bool isInCombat)
        {
            if (!(original is VegetaClownsGrin) || Filter == null) { return true; }
            IEnumerable<CardModel> curses = ModelDb.CardPool<CurseCardPool>().GetUnlockedCards(original.Owner.UnlockState, original.RunState.CardMultiplayerConstraint);
            __result = (IEnumerable<CardModel>)Filter.Invoke(null, new object[] { original, curses, isInCombat });
            return false;
        }
    }
}
