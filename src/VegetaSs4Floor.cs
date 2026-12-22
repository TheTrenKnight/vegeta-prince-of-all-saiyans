using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models;
using VegetaMod.VegetaCode.Cards;

namespace VegetaMod.VegetaCode.Forms
{
    // Super Saiyan 4 discount, final form: cards in your hand (or being played) that cost 2+ Energy cost 1 less - never below 1, so
    // no card becomes free (no Charge Ki loop) and no per-turn limit is needed.
    public static class VegetaSs4Floor
    {
        public const int MinCost = 1;

        // replaces VegetaSs4Limit.Ss4Discount
        public static bool Ss4Discount(PowerModel power, CardModel card, decimal cost, out decimal newCost)
        {
            newCost = cost;
            Creature mine = card.Owner != null ? card.Owner.Creature : null;
            if (mine == null || mine != power.Owner || card.Pile == null || (card.Pile.Type != PileType.Hand && card.Pile.Type != PileType.Play) || card.EnergyCost.CostsX || cost <= MinCost)
            {
                return false;
            }
            newCost = cost - 1m;
            return true;
        }
    }
}