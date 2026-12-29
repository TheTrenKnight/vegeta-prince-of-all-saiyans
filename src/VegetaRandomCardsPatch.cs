// VegetaRandomCardsPatch: cards that never belong in a deck stay out of the cards the game rolls.

using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;
using VegetaMod.VegetaCode.Cards;

namespace VegetaMod.VegetaCode.Patches
{
    [HarmonyPatch(typeof(CardCreationOptions), "GetPossibleCards")]
    public static class VegetaRandomCardsPatch
    {
        public static void Postfix(ref IEnumerable<CardModel> __result)
        {
            if (__result != null) { __result = __result.Where(c => !Never(c)); }
        }

        internal static bool Never(CardModel c)
        {
            return c is VegetaCard && (c.Rarity == CardRarity.Token || c.Rarity == CardRarity.Event || c.Rarity == CardRarity.Status || c.Rarity == CardRarity.Curse);
        }
    }
}
