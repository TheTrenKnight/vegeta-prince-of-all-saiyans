using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using VegetaMod.VegetaCode.Cards.Token;
using VegetaMod.VegetaCode.Helpers;
using VegetaMod.VegetaCode.Cards.Ancient;

namespace VegetaMod.VegetaCode.Powers
{
    public sealed class VegetaVegitoPower : VegetaGogetaPower
    {
        public static Task FuseVegito(CardModel card, PlayerChoiceContext ctx)
        {
            return FuseCore(card, ctx, true, delegate (Creature c, CardModel src) { return VegetaPowerCmd.Apply<VegetaVegitoPower>(c, (decimal)Turns, c, src, false); });
        }

        protected override List<CardModel> MakeDeck(ICombatState fight, Player owner)
        {
            List<CardModel> deck = new List<CardModel>();
            for (int i = 0; i < Strikes; i++) { deck.Add(Upgraded(fight.CreateCard<VegetaVegitoStrike>(owner))); }
            for (int i = 0; i < Defends; i++) { deck.Add(Upgraded(fight.CreateCard<VegetaVegitoDefend>(owner))); }
            for (int i = 0; i < ChargeKis; i++) { deck.Add(Upgraded(fight.CreateCard<VegetaVegitoChargeKi>(owner))); }
            for (int i = 0; i < PunisherDrives; i++) { deck.Add(Upgraded(fight.CreateCard<VegetaVegitoBansheeBlast>(owner))); }
            for (int i = 0; i < StardustBreakers; i++) { deck.Add(Upgraded(fight.CreateCard<VegetaVegitoBigBangFlash>(owner))); }
            for (int i = 0; i < SpiritFlares; i++) { deck.Add(Upgraded(fight.CreateCard<VegetaVegitoSaiyanShield>(owner))); }
            for (int i = 0; i < RisingVortexes; i++) { deck.Add(Upgraded(fight.CreateCard<VegetaVegitoSpiritSword>(owner))); }
            for (int i = 0; i < InstantTransmissions; i++) { deck.Add(Upgraded(fight.CreateCard<VegetaVegitoInstantTransmission>(owner))); }
            for (int i = 0; i < PunisherShields; i++) { deck.Add(Upgraded(fight.CreateCard<VegetaVegitoSavageCounter>(owner))); }
            for (int i = 0; i < KeepUps; i++) { deck.Add(Upgraded(fight.CreateCard<VegetaVegitoPressureSign>(owner))); }
            for (int i = 0; i < SuperSaiyanGogetas; i++) { deck.Add(Upgraded(fight.CreateCard<VegetaSuperSaiyanVegito>(owner))); }
            return deck;
        }

        protected override List<CardModel> FormChoices(ICombatState fight, Player player)
        {
            return new List<CardModel> { Upgraded(fight.CreateCard<VegetaSuperSaiyan4Vegito>(player)), Upgraded(fight.CreateCard<VegetaVegitoBlue>(player)) };
        }
    }
}