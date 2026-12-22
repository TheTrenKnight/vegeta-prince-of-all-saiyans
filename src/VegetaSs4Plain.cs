using MegaCrit.Sts2.Core.Entities.Players;
using VegetaMod.VegetaCode.Cards;
using VegetaMod.VegetaCode.Patches;

namespace VegetaMod.VegetaCode.Forms
{
    public static class VegetaSs4Plain
    {
        // replaces VegetaSs4Blutz.UpgradeAll
        public static void UpgradeAll(Player player)
        {
            VegetaHookWorks.BlutzUpgradeAllIfSs4(player);
        }
    }
}