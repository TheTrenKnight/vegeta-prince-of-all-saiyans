using MegaCrit.Sts2.Core.Models;
using VegetaMod.VegetaCode.Cards.Token;

namespace VegetaMod.VegetaCode.Cards
{
    public static class VegetaFusionCards
    {
        // the two moves a Super Saiyan 4 fusion gets: Gogeta's Big Bang Kamehameha / Final Shine Kamehameha, Vegito's Final Kamehameha /
        // Galaxy Spirit Sword
        public static bool IsSsj4Move(CardModel c)
        {
            return c is VegetaGogetaBigBangKamehameha || c is VegetaGogetaFinalShineKamehameha
                || c is VegetaVegitoFinalKamehameha || c is VegetaVegitoGalaxySpiritSword;
        }

        // the two moves a Blue fusion gets: Gogeta's Meteor Explosion / Limit Ultra Kamehameha, Vegito's Super Bajit Sword / God Final Kamehameha
        public static bool IsBlueMove(CardModel c)
        {
            return c is VegetaGogetaMeteorExplosion || c is VegetaGogetaLimitUltraKamehameha
                || c is VegetaVegitoSuperBajitSword || c is VegetaVegitoGodFinalKamehameha;
        }

        // the card that makes Stardust Breaker / Big Bang Flash cost 1 less: Gogeta's Punisher Drive, Vegito's Banshee Blast
        public static bool IsPunisherDrive(CardModel c)
        {
            return c is VegetaGogetaPunisherDrive || c is VegetaVegitoBansheeBlast;
        }

        // any card of either fusion's own deck (every Gogeta and Vegito card derives from VegetaGogetaCard)
        public static bool IsFusionCard(CardModel c)
        {
            return c is VegetaGogetaCard;
        }
    }
}
