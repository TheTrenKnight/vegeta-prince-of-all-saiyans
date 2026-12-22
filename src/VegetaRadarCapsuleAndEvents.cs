using System;
using VegetaMod.VegetaCode.Compatibility;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rewards;
using MegaCrit.Sts2.Core.Rooms;
using VegetaMod.VegetaCode.Cards.Rare;
using VegetaMod.VegetaCode.Helpers;
using VegetaMod.VegetaCode.Potions;
using VegetaMod.VegetaCode.Powers;
using VegetaMod.VegetaCode.Relics;
using VegetaMod.VegetaCode.Cards;
using VegetaMod.VegetaCode.Patches;

namespace VegetaMod.VegetaCode.Relics
{
	public static class VegetaRadarCapsuleAndEvents
	{

		public static Task RadarCombatEnd(RelicModel relic, CombatRoom room)
		{
			return VegetaRunAndUiHooks.RadarCombatEnd(relic, room);
		}

		public static int RadarDisplay(RelicModel relic)
		{
			return Math.Min(RadarCombats(relic), 7);
		}

		public static bool RadarShowCounter(RelicModel relic)
		{
			return RadarCombats(relic) < 7;
		}

		public static bool RadarUsedUp(RelicModel relic)
		{
			return RadarCombats(relic) >= 7;
		}

		public static Task CapsuleRoom(RelicModel relic, AbstractRoom room)
		{
			return VegetaRunAndUiHooks.CapsuleRoom(relic, room);
		}

		public static async Task CapsuleEnergy(RelicModel relic, Player player)
		{
			if (relic.Owner == player && CapsuleCharged(relic))
			{
				relic.Flash();
				await PlayerCmd.GainEnergy(1m, player);
				SetCapsuleCharged(relic, false);
				relic.Status = (RelicStatus)0;
			}
		}

		public static IEnumerable<CardKeyword> NoKeywords()
		{
			return (IEnumerable<CardKeyword>)(object)new CardKeyword[0];
		}

		public static async Task ImmortalityPlay(CardModel card, PlayerChoiceContext ctx, CardPlay cardPlay)
		{
			Creature me = ((card.Owner != null) ? card.Owner.Creature : null);
			if (me != null)
			{
				await VegetaPowerCmd.Apply<VegetaImmortalityPower>(ctx, me, card.DynamicVars["Turns"].BaseValue, me, card, false);
			}
		}

		public static async Task SaibamenPlay(CardModel card, PlayerChoiceContext ctx, CardPlay cardPlay)
		{
			if (card.Owner != null)
			{
				await CardPileCmd.Draw(ctx, card.DynamicVars["Cards"].BaseValue, card.Owner, false);
			}
		}

		public static async Task KorinHomeMeal(EventModel ev)
		{
			Player owner = ev.Owner;
			await CreatureCmd.Heal(owner.Creature, 5m, true);
			await RewardsCmd.OfferCustom(owner, new List<Reward> { (Reward)new PotionReward(((PotionModel)ModelDb.Potion<VegetaSenzuBeanBag>()).ToMutable(), owner) });
			Finish(ev, "HOME_COOKED_MEAL");
		}

		public static IReadOnlyList<EventOption> RitualOptions(EventModel ev)
		{
			VegetaMod.VegetaCode.Events.VegetaShenronDragonRitual ritual = (VegetaMod.VegetaCode.Events.VegetaShenronDragonRitual)ev;
			EventOption item = VegetaMod.VegetaCode.Events.VegetaEventModel.Option(ev, ritual.AmbitionsOfImmortality, "AMBITIONS_OF_IMMORTALITY", HoverTipFactory.FromCard<VegetaDragonBallWishImmortality>(false));
			EventOption val = VegetaMod.VegetaCode.Events.VegetaEventModel.Option(ev, ritual.Greed, "GREED");
			EventOption item2 = VegetaMod.VegetaCode.Events.VegetaEventModel.Option(ev, ritual.Leave, "LEAVE");
			List<EventOption> list = new List<EventOption>();
			list.Add(item);
			list.Add(val.ThatDecreasesMaxHp(10m));
			list.Add(item2);
			return list;
		}

		public static async Task RitualGreed(EventModel ev)
		{
			Player owner = ev.Owner;
			await VegetaBetaCompat.LoseMaxHp((PlayerChoiceContext)new ThrowingPlayerChoiceContext(), owner.Creature, 10m);
			await PlayerCmd.GainGold(500m, owner, false);
			Finish(ev, "GREED");
		}

		private static void Finish(EventModel ev, string page)
		{
			VegetaMod.VegetaCode.Events.VegetaEventModel.Of(ev).FinishOn(page);
		}

		public static int RadarCombats(RelicModel relic)
		{
			VegetaDragonRadar radar = relic as VegetaDragonRadar;
			return (radar == null) ? 0 : radar.VegetaRadarCombats;
		}

		public static void SetRadarCombats(RelicModel relic, int n)
		{
			VegetaDragonRadar radar = relic as VegetaDragonRadar;
			if (radar != null)
			{
				radar.VegetaRadarCombats = n;
			}
		}

		public static bool CapsuleCharged(RelicModel relic)
		{
			VegetaCapsuleCorpSpaceShip ship = relic as VegetaCapsuleCorpSpaceShip;
			return ship != null && ship.VegetaCapsuleEnergy;
		}

		public static void SetCapsuleCharged(RelicModel relic, bool on)
		{
			VegetaCapsuleCorpSpaceShip ship = relic as VegetaCapsuleCorpSpaceShip;
			if (ship != null)
			{
				ship.VegetaCapsuleEnergy = on;
			}
		}
	}
}
