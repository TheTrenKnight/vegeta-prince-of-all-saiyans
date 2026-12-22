using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Events;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using VegetaMod.VegetaCode.Characters;
using VegetaMod.VegetaCode.Config;
using VegetaMod.VegetaCode.Events;
using VegetaMod.VegetaCode.Cards;
using VegetaMod.VegetaCode.Patches;

namespace VegetaMod.VegetaCode.Events
{
	public static class VegetaFriezaChain
	{
		private static bool s_ready;

		private static bool s_logged;

		private static Type s_friezaEvent;

		private static Type s_friezaCharacter;

		private static PropertyInfo s_friezaForAll;

		private delegate bool GatePrefix(ref bool __result);

		private delegate bool GateVoidPrefix();

		// the types of the loaded mod that has the Frieza event, which also sets s_friezaEvent; null without one
		private static Type[] FriezaModTypes()
		{
			Assembly own = typeof(VegetaFriezaChain).Assembly;
			foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
			{
				if (assembly == own || assembly.IsDynamic)
				{
					continue;
				}
				Type[] types = AccessTools.GetTypesFromAssembly(assembly);
				foreach (Type type in types)
				{
					if (type != null && type.Name == "FriezaChallenge" && typeof(EventModel).IsAssignableFrom(type))
					{
						s_friezaEvent = type;
						return types;
					}
				}
			}
			return null;
		}

		private static void Ready()
		{
			if (s_ready)
			{
				return;
			}
			s_ready = true;
			try
			{
				Type[] types = FriezaModTypes();
				if (types == null)
				{
					return;
				}
				MethodInfo methodInfo = null;
				foreach (Type type in types)
				{
					if (type == null)
					{
						continue;
					}
					if (s_friezaCharacter == null && !type.IsAbstract && typeof(CharacterModel).IsAssignableFrom(type))
					{
						s_friezaCharacter = type;
					}
					if (s_friezaForAll == null)
					{
						s_friezaForAll = type.GetProperty("FriezaForAllCharacters", BindingFlags.Static | BindingFlags.Public);
					}
					if (methodInfo == null && type.Name == "FriezaChallengeEntryPatch")
					{
						methodInfo = type.GetMethod("Prefix", BindingFlags.Static | BindingFlags.Public);
					}
				}
				if (methodInfo != null)
				{
					PatchFriezaGate(methodInfo);
					GD.Print("[Vegeta] Frieza event found: when Frieza takes the Architect's room (a Frieza player, or his for-all setting), Cell follows right after him.");
				}
			}
			catch (Exception ex)
			{
				GD.PrintErr("[Vegeta] Frieza chain setup failed: " + ex.Message);
			}
		}

		private static bool IsEvent(AbstractRoom room, Type eventType)
		{
			EventRoom val = (EventRoom)(object)((room is EventRoom) ? room : null);
			if (val != null && eventType != null && val.CanonicalEvent != null)
			{
				return eventType.IsInstanceOfType(val.CanonicalEvent);
			}
			return false;
		}

		private static bool FriezaTakesArchitect(RunState state)
		{
			if (s_friezaEvent == null)
			{
				return false;
			}
			bool flag = false;
			try
			{
				flag = s_friezaForAll != null && (bool)s_friezaForAll.GetValue(null, null);
			}
			catch (Exception __caught1) { VegetaMod.VegetaCode.Characters.VegetaLog.Caught(__caught1, "VegetaFriezaChain");
			}
			bool flag2 = flag && RunManager.Instance.IsSingleplayerOrFakeMultiplayer;
			int num;
			if (s_friezaCharacter != null)
			{
				IReadOnlyList<Player> players = state.Players;
				num = (players.Any((Player p) => p.Character != null && s_friezaCharacter.IsInstanceOfType(p.Character)) ? 1 : 0);
			}
			else
			{
				num = 0;
			}
			bool result = (byte)num != 0;
			if (!flag2)
			{
				return result;
			}
			return true;
		}

		public static bool FriezaGatePrefix(ref bool __result)
		{
			return VegetaRunAndUiHooks.FriezaGatePrefix(ref __result);
		}

		// the gate for the void form of Kakarot's prefix (see GateVoidPrefix): no result to set, the skip is the whole job
		public static bool FriezaGateVoidPrefix()
		{
			bool unused = true;
			return VegetaRunAndUiHooks.FriezaGatePrefix(ref unused);
		}

		// puts our gate on Kakarot's Frieza entry prefix, in the form that matches it
		public static void PatchFriezaGate(MethodInfo kakarotPrefix)
		{
			HarmonyMethod gate = (kakarotPrefix.ReturnType == typeof(void))
				? new HarmonyMethod(new GateVoidPrefix(FriezaGateVoidPrefix).Method)
				: new HarmonyMethod(new GatePrefix(FriezaGatePrefix).Method);
			new Harmony("vegetamod.frieza-chain").Patch((MethodBase)kakarotPrefix, gate, (HarmonyMethod)null, (HarmonyMethod)null, (HarmonyMethod)null);
		}

		public static bool CellGate(AbstractRoom room, RunManager run, ref Task result)
		{
			if (!s_logged)
			{
				s_logged = true;
				GD.Print("[Vegeta] CellGate: patch alive (first EnterRoom seen).");
				Ready();
			}
			EventRoom val = (EventRoom)(object)((room is EventRoom) ? room : null);
			if (val == null || !(val.CanonicalEvent is TheArchitect))
			{
				return true;
			}
			RunState val2 = VegetaRunAndUiHooks.CurrentRun();
			if (val2 == null)
			{
				GD.Print("[Vegeta] CellGate: architect room reached -> SKIP(runState-null)");
				return true;
			}
			if (IsEvent(val2.CurrentRoom, typeof(CellGames)))
			{
				GD.Print("[Vegeta] CellGate: architect room reached -> SKIP(already-in-cell)");
				return true;
			}
			bool cellForAllCharacters = VegetaModConfig.CellForAllCharacters;
			bool flag = cellForAllCharacters && RunManager.Instance.IsSingleplayerOrFakeMultiplayer;
			IReadOnlyList<Player> players = val2.Players;
			bool flag2 = players.Any((Player p) => p.Character is VegetaMod.VegetaCode.Characters.Vegeta);
			GD.Print("[Vegeta] CellGate: architect room reached | cfg.CellForAllCharacters=" + cellForAllCharacters + " openToAll=" + flag + " hasVegetaInParty=" + flag2 + " players=" + val2.Players.Count);
			if (!flag && !flag2)
			{
				GD.Print("[Vegeta] CellGate: -> SKIP(no-vegeta-in-party-and-not-open-to-all)");
				return true;
			}
			bool flag3 = IsEvent(val2.CurrentRoom, s_friezaEvent);
			if (!flag3 && FriezaTakesArchitect(val2))
			{
				GD.Print("[Vegeta] CellGate: -> WAIT(Frieza goes first; Cell follows it)");
				return true;
			}
			GD.Print("[Vegeta] CellGate: -> SWAP(taking over EnterRoom with Cell challenge" + (flag3 ? ", right after Frieza)" : ")"));
			result = run.EnterRoom((AbstractRoom)new EventRoom((EventModel)(object)ModelDb.Event<CellGames>()));
			return false;
		}
	}
}
