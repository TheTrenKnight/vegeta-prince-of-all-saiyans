using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using VegetaMod.VegetaCode.Cards.Token;
using VegetaMod.VegetaCode.Cards.Ancient;
using VegetaMod.VegetaCode.Cards.Basic;
using VegetaMod.VegetaCode.Cards.Common;
using VegetaMod.VegetaCode.Cards.Rare;
using VegetaMod.VegetaCode.Cards.Uncommon;
using VegetaMod.VegetaCode.Powers;
using VegetaMod.VegetaCode.Relics;
using VegetaMod.VegetaCode.Cards;

namespace VegetaMod.VegetaCode.Forms
{
    public static class VegetaUltraEgoHakaiAndArrival
    {
        public static async Task TaleArrival(EventModel ev)
        {
            Player owner = ev.Owner;
            List<CardModel> upgraded = PileTypeExtensions.GetPile(PileType.Deck, owner).Cards.Where(c => c.IsUpgraded).ToList();
            List<CardModel> downgraded = new List<CardModel>();
            for (int i = 0; i < 2 && upgraded.Count > 0; i++)
            {
                CardModel c = ev.Rng.NextItem<CardModel>(upgraded);
                upgraded.Remove(c);
                downgraded.Add(c);
                CardCmd.Downgrade(c);
                CardCmd.Preview(c, 1.2f, CardPreviewStyle.MessyLayout);
                await Cmd.CustomScaledWait(0.3f, 0.5f);
            }
            List<CardModel> upgradable = PileTypeExtensions.GetPile(PileType.Deck, owner).Cards.Where(c => c.IsUpgradable && !downgraded.Contains(c)).ToList();
            for (int i = 0; i < 3 && upgradable.Count > 0; i++)
            {
                CardModel c = ev.Rng.NextItem<CardModel>(upgradable);
                upgradable.Remove(c);
                CardCmd.Upgrade(c, CardPreviewStyle.MessyLayout);
                await Cmd.CustomScaledWait(0.3f, 0.5f);
            }
            await Cmd.CustomScaledWait(0.6f, 1.2f);
            if (owner.GetRelic<VegetaSaibamenSet>() == null)
            {
                await RelicCmd.Obtain(ModelDb.Relic<VegetaSaibamenSet>().ToMutable(), owner, -1);
            }
            VegetaMod.VegetaCode.Events.VegetaEventModel.Of(ev).FinishOn("ARRIVAL_ON_EARTH");
        }

        // replaces VegetaUltraEgoAndApeEnds.UltraEgoEndEgoAddHakai in VegetaUltraEgo.OnPlay (same signature)
        public static async Task<CardPileAddResult> UltraEgoHakai(CardModel unused, PileType pile, Player player, CardPilePosition position)
        {
            Creature creature = player.Creature;
            CardModel existing = null;
            CardPile where = null;
            try
            {
                PlayerCombatState pcs = player.PlayerCombatState;
                if (pcs != null)
                {
                    foreach (CardPile p in new CardPile[] { pcs.Hand, pcs.DrawPile, pcs.DiscardPile, pcs.ExhaustPile })
                    {
                        CardModel h = (p != null) ? p.Cards.FirstOrDefault(c => c is VegetaHakai) : null;
                        if (h != null)
                        {
                            existing = h;
                            where = p;
                            break;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                GD.PrintErr("[Vegeta] Ultra Ego HAKAI! check failed: " + ex.Message);
            }
            if (existing == null)
            {
                return await VegetaUltraEgoAndApeEnds.UltraEgoEndEgoAddHakai(unused, pile, player, position);
            }
            await PowerCmd.Remove<VegetaEgoPower>(creature);
            await PowerCmd.Remove<VegetaInsightUltraEgoPower>(creature);
            if (where != player.PlayerCombatState.Hand)
            {
                return await CardPileCmd.Add(existing, PileType.Hand, CardPilePosition.Top, null, false);
            }
            return default(CardPileAddResult);
        }
    }
}
