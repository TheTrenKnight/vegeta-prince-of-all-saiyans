using MegaCrit.Sts2.Core.Entities.Creatures;
using VegetaMod.VegetaCode.Powers;
using VegetaMod.VegetaCode.Cards;

namespace VegetaMod.VegetaCode.Ego
{
    // Plating per Ego card: the first copy 2 (upgraded 3), each further copy 1 (upgraded 2). With n copies and u of them upgraded
    // that is 1 + n + u (the hidden bonus power holds u). Temporary Strength stays 1 per copy.
    public static class VegetaEgoStacking
    {
        public static decimal PlatingPerEgoCard(VegetaPowerOfEgoPower power)
        {
            int copies = power.Amount < 0 ? 0 : power.Amount;
            if (copies == 0)
            {
                return 0m;
            }
            VegetaPowerOfEgoBonusPlatingPower bonus = power.Owner.GetPower<VegetaPowerOfEgoBonusPlatingPower>();
            int upgraded = bonus == null ? 0 : bonus.Amount;
            return 1 + copies + upgraded;
        }
    }
}
