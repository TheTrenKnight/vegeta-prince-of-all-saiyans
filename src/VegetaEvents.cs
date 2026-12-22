using System;
using VegetaMod.VegetaCode.Compatibility;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rewards;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using VegetaMod.VegetaCode.Characters;
using VegetaMod.VegetaCode.Encounters;
using VegetaMod.VegetaCode.Events;
using VegetaMod.VegetaCode.Cards;
using VegetaMod.VegetaCode.Presentation;
using VegetaMod.VegetaCode.Forms;
using VegetaMod.VegetaCode.Relics;

namespace VegetaMod.VegetaCode.Events
{
	public static class VegetaEvents
	{
		private static EventOption Option(EventModel ev, Func<Task> action, string key)
		{
			return VegetaEventModel.Option(ev, action, key);
		}

		private static void Finish(EventModel ev, string page)
		{
			VegetaEventModel.Of(ev).FinishOn(page);
		}

		public static IReadOnlyList<EventOption> TaleOptions(EventModel ev)
		{
			int num;
			if (ev.Owner != null)
			{
				IReadOnlyList<CardModel> cards = ev.Owner.Deck.Cards;
				num = (cards.Any((CardModel c) => c.IsRemovable) ? 1 : 0);
			}
			else
			{
				num = 0;
			}
			bool flag = (byte)num != 0;
			List<EventOption> list = new List<EventOption>();
			list.Add(Option(ev, () => VegetaUltraEgoHakaiAndArrival.TaleArrival(ev), "ARRIVAL_ON_EARTH"));
			list.Add(flag ? Option(ev, () => TaleGoodbye(ev), "FAREWELL_NAPPA").ThatDecreasesMaxHp(5m) : Option(ev, null, "FAREWELL_NAPPA_LOCKED"));
			return list;
		}

		private static async Task TaleGoodbye(EventModel ev)
		{
			Player owner = ev.Owner;
			await VegetaBetaCompat.LoseMaxHp((PlayerChoiceContext)new ThrowingPlayerChoiceContext(), owner.Creature, 5m);
			await CardPileCmd.RemoveFromDeck((IReadOnlyList<CardModel>)(await CardSelectCmd.FromDeckForRemoval(owner, new CardSelectorPrefs(CardSelectorPrefs.RemoveSelectionPrompt, 1), (Func<CardModel, bool>)null)).ToList(), true);
			Finish(ev, "FAREWELL_NAPPA");
		}

		public static IReadOnlyList<EventOption> KorinOptions(EventModel ev)
		{
			bool flag = ev.Owner != null && (decimal)ev.Owner.Gold >= 50m;
			List<EventOption> list = new List<EventOption>();
			list.Add(Option(ev, () => VegetaRadarCapsuleAndEvents.KorinHomeMeal(ev), "HOME_COOKED_MEAL"));
			list.Add(flag ? Option(ev, () => VegetaPoseEventAndVfxFixes.KorinTakeout(ev), "TAKEOUT") : Option(ev, null, "TAKEOUT_LOCKED"));
			return list;
		}

		public static IReadOnlyList<EventOption> CellOptions(EventModel ev)
		{
			CellGames challenge = (CellGames)(object)ev;
			List<EventOption> list = new List<EventOption>();
			list.Add(Option(ev, () => CellAccept(ev), "ACCEPT"));
			list.Add(Option(ev, () => challenge.ScheduleEnterArchitect(), "DECLINE"));
			return list;
		}

		public static async Task CellAccept(EventModel ev)
		{
			Player owner = ev.Owner;
			if (owner == null)
			{
				return;
			}
			if (LocalContext.IsMe(owner))
			{
				IReadOnlyList<Player> players = ((IPlayerCollection)owner.RunState).Players;
				foreach (Player p in players.Where((Player x) => true).ToList())
				{
					await CreatureCmd.Heal(p.Creature, (decimal)(p.Creature.MaxHp - p.Creature.CurrentHp), true);
				}
				RunManager run = RunManager.Instance;
				if (run.CombatReplayWriter.IsEnabled && !run.CombatReplayWriter.IsRecordingReplay)
				{
					run.CombatReplayWriter.RecordInitialState(run.ToSave((AbstractRoom)null));
				}
			}
			VegetaEventModel.Of(ev).EnterFight<CellBossEncounter>(new Reward[0], true);
		}

		public static bool HasVegeta(IRunState runState)
		{
			foreach (Player player in ((IPlayerCollection)runState).Players)
			{
				if (player.Character is VegetaMod.VegetaCode.Characters.Vegeta)
				{
					return true;
				}
				string text = ((player.Character != null && ((AbstractModel)player.Character).Id != (ModelId)null) ? ((AbstractModel)player.Character).Id.Entry : null);
				if (!string.IsNullOrWhiteSpace(text) && text.IndexOf("VEGETAMOD-", StringComparison.OrdinalIgnoreCase) >= 0)
				{
					return true;
				}
			}
			return false;
		}
	}
}
