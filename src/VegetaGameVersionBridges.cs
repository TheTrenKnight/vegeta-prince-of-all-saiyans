// VegetaGameVersionBridges: the overrides whose game signatures changed in the Steam public-beta v0.113.0, working on both game
// versions.
// - result pile: the 11 cards that go back to the hand or exhaust after a play (IVegetaResultPile). Public branch: prefix on
//   GetResultPileTypeForCardPlay; beta: prefix on GetResultLocationForCardPlay (VegetaBetaPileBridge, beta-only types).
// - damage modifiers (public branch only): ModifyDamageAdditive / ModifyDamageMultiplicative gained a CardPlay argument; the old
//   5-argument method runs the mod's 6-argument one (card play null).
// - AfterDeath (public branch only): gained the source card; the old 4-argument method runs the mod's 5-argument one (source null).

using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using VegetaMod.VegetaCode.Monsters.Cell;

namespace VegetaMod.VegetaCode.Compatibility;

/// <summary>A card that always goes to this pile after it is played (was an override of GetResultPileTypeForCardPlay).</summary>
public interface IVegetaResultPile
{
	PileType VegetaResultPile { get; }
}

public static class VegetaGameVersionBridges
{
	private const BindingFlags Inst = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;

	private static readonly Type[] OldDamageArgs = { typeof(Creature), typeof(decimal), typeof(ValueProp), typeof(Creature), typeof(CardModel) };
	private static readonly Type[] NewDamageArgs = { typeof(Creature), typeof(decimal), typeof(ValueProp), typeof(Creature), typeof(CardModel), typeof(CardPlay) };
	private static readonly Type[] OldDeathArgs = { typeof(PlayerChoiceContext), typeof(Creature), typeof(bool), typeof(float) };
	private static readonly Type[] NewDeathArgs = { typeof(PlayerChoiceContext), typeof(Creature), typeof(CardModel), typeof(bool), typeof(float) };

	// mod class -> its method with the signature this game does not have, per method name; and whether the game's own is the short (old) one
	private static readonly Dictionary<string, Dictionary<Type, MethodInfo>> s_ours = new Dictionary<string, Dictionary<Type, MethodInfo>>();
	private static readonly Dictionary<string, bool> s_gameOld = new Dictionary<string, bool>();

	/// <summary>Patches what this game version needs; returns one line for the log.</summary>
	public static string Apply(Harmony harmony)
	{
		Type[] mine = AccessTools.GetTypesFromAssembly(typeof(VegetaGameVersionBridges).Assembly).Where(t => t.IsClass && !t.IsAbstract).ToArray();
		List<string> done = new List<string>();

		// result pile
		done.Add(Step("result pile", delegate
		{
			Type[] piles = mine.Where(t => typeof(IVegetaResultPile).IsAssignableFrom(t)).ToArray();
			bool oldPile = typeof(CardModel).GetMethod("GetResultPileTypeForCardPlay", Inst, null, Type.EmptyTypes, null) != null;
			HarmonyMethod pilePrefix = oldPile ? new HarmonyMethod(typeof(VegetaGameVersionBridges), nameof(OldPilePrefix)) : VegetaBetaPileBridge.Prefix();
			int pileTargets = PatchEach(harmony, piles.Select(t => t.GetMethod(oldPile ? "GetResultPileTypeForCardPlay" : "GetResultLocationForCardPlay", Inst, null, Type.EmptyTypes, null)), pilePrefix);
			return piles.Length + " result-pile cards (" + (oldPile ? "public branch" : "beta") + ", " + pileTargets + " patched)";
		}));

		// damage modifiers and AfterDeath: only where the game still has the old signature
		foreach (string name in new[] { "ModifyDamageAdditive", "ModifyDamageMultiplicative" })
		{
			string prefix = name == "ModifyDamageAdditive" ? nameof(AdditivePrefix) : nameof(MultiplicativePrefix);
			done.Add(Step(name, () => Bridge(harmony, mine, name, OldDamageArgs, NewDamageArgs, prefix)));
		}
		done.Add(Step("AfterDeath", () => Bridge(harmony, mine, "AfterDeath", OldDeathArgs, NewDeathArgs, nameof(AfterDeathPrefix))));
		done.Add(Step("ModifyHpLostAfterOsty", () => HpLostBridge(harmony)));
		return string.Join("; ", done);
	}

	private static readonly Type[] HpLostArgs = { typeof(Creature), typeof(decimal), typeof(ValueProp), typeof(Creature), typeof(CardModel) };

	private static string HpLostBridge(Harmony harmony)
	{
		const string name = "ModifyHpLostAfterOsty";
		MethodInfo[] game = typeof(AbstractModel).GetMethods(Inst | BindingFlags.DeclaredOnly).Where(m => m.Name == name).ToArray();
		if (game.Length != 1)
		{
			return name + ": NOT FOUND in this game (" + game.Length + " methods of that name)";
		}
		Type[] args = game[0].GetParameters().Select(p => p.ParameterType).ToArray();
		if (game[0].ReturnType != typeof(decimal) || args.Length < HpLostArgs.Length || !args.Take(HpLostArgs.Length).SequenceEqual(HpLostArgs))
		{
			return name + ": NOT BRIDGED, unknown shape (" + string.Join(", ", args.Select(t => t.Name)) + ")";
		}
		harmony.Patch(game[0], new HarmonyMethod(typeof(VegetaGameVersionBridges), nameof(HpLostPrefix)));
		return name + ": " + args.Length + " arguments, Cell's limit bridged";
	}

	private static bool HpLostPrefix(AbstractModel __instance, Creature __0, decimal __1, ValueProp __2, Creature __3, CardModel __4, ref decimal __result)
	{
		if (!(__instance is CellBoss cell)) { return true; }
		__result = VegetaCellMind.ModifyHpLostAfterOsty(cell, __0, __1, __2, __3, __4);
		return false;
	}

	private static string Bridge(Harmony harmony, Type[] mine, string name, Type[] oldArgs, Type[] newArgs, string prefix)
	{
		bool gameOld = Exact(typeof(AbstractModel), name, oldArgs) != null;
		if (!gameOld && Exact(typeof(AbstractModel), name, newArgs) == null)
		{
			return name + ": NOT FOUND in this game (neither signature)";
		}
		Type[] gameArgs = gameOld ? oldArgs : newArgs, otherArgs = gameOld ? newArgs : oldArgs;
		Dictionary<Type, MethodInfo> ours = new Dictionary<Type, MethodInfo>();
		int direct = 0;
		foreach (Type t in mine)
		{
			if (Exact(t, name, gameArgs, true) != null) { direct++; }
			MethodInfo m = Exact(t, name, otherArgs, true);
			if (m != null) { ours[t] = m; }
		}
		string kind = gameOld ? "short signature" : "long signature";
		if (ours.Count == 0)
		{
			return name + ": " + kind + ", " + direct + " overrides direct";
		}
		s_ours[name] = ours;
		s_gameOld[name] = gameOld;
		int n = PatchEach(harmony, ours.Keys.Select(t => t.GetMethod(name, Inst, null, gameArgs, null)), new HarmonyMethod(typeof(VegetaGameVersionBridges), prefix));
		return name + ": " + kind + ", " + direct + " overrides direct, " + ours.Count + " bridged (" + n + " patched)";
	}

	// the method with exactly these parameter types (GetMethod alone also accepts types that merely convert)
	private static MethodInfo Exact(Type t, string name, Type[] args, bool declaredOnly = false)
	{
		MethodInfo m = t.GetMethod(name, declaredOnly ? Inst | BindingFlags.DeclaredOnly : Inst, null, args, null);
		return m != null && m.GetParameters().Select(p => p.ParameterType).SequenceEqual(args) ? m : null;
	}

	private static int PatchEach(Harmony harmony, IEnumerable<MethodInfo> targets, HarmonyMethod prefix)
	{
		int n = 0;
		// Harmony patches only a method as its own class declares it; the declared form also merges the cards that share one game
		// method
		foreach (MethodBase target in targets.Where(m => m != null).Select(m => MethodBase.GetMethodFromHandle(m.MethodHandle, m.DeclaringType.TypeHandle)).Distinct())
		{
			harmony.Patch(target, prefix);
			n++;
		}
		return n;
	}

	private static string Step(string name, Func<string> step)
	{
		try { return step(); }
		catch (Exception ex)
		{
			VegetaMod.VegetaCode.Characters.VegetaLog.Caught(ex, "VegetaGameVersionBridges (" + name + ")");
			return name + ": FAILED (" + ex.Message + ")";
		}
	}

	private static MethodInfo Ours(string name, object instance)
	{
		if (instance == null || !s_ours.TryGetValue(name, out Dictionary<Type, MethodInfo> ours)) { return null; }
		for (Type t = instance.GetType(); t != null; t = t.BaseType)
		{
			if (ours.TryGetValue(t, out MethodInfo m)) { return m; }
		}
		return null;
	}

	private static object Call(MethodInfo m, object instance, object[] args)
	{
		try { return m.Invoke(instance, args); }
		catch (TargetInvocationException ex) when (ex.InnerException != null)
		{
			System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(ex.InnerException).Throw();
			throw;
		}
	}

	// ---- public-branch prefixes ----
	private static bool OldPilePrefix(CardModel __instance, ref PileType __result)
	{
		if (__instance is IVegetaResultPile pile) { __result = pile.VegetaResultPile; return false; }
		return true;
	}

	private static bool AdditivePrefix(object __instance, object[] __args, ref decimal __result) { return Damage("ModifyDamageAdditive", __instance, __args, ref __result); }

	private static bool MultiplicativePrefix(object __instance, object[] __args, ref decimal __result) { return Damage("ModifyDamageMultiplicative", __instance, __args, ref __result); }

	private static bool Damage(string name, object instance, object[] args, ref decimal result)
	{
		MethodInfo m = Ours(name, instance);
		if (m == null) { return true; }
		// game short (5 arguments) -> ours long: the card play is unknown (null); game long (6) -> ours short: the card play is dropped
		result = (decimal)Call(m, instance, s_gameOld[name] ? new object[] { args[0], args[1], args[2], args[3], args[4], null } : new object[] { args[0], args[1], args[2], args[3], args[4] });
		return false;
	}

	private static bool AfterDeathPrefix(object __instance, object[] __args, ref Task __result)
	{
		MethodInfo m = Ours("AfterDeath", __instance);
		if (m == null) { return true; }
		// game short (4 arguments) -> ours long: the source card is unknown (null); game long (5) -> ours short: the source card is dropped
		__result = (Task)Call(m, __instance, s_gameOld["AfterDeath"] ? new object[] { __args[0], __args[1], null, __args[2], __args[3] } : new object[] { __args[0], __args[1], __args[3], __args[4] });
		return false;
	}
}
