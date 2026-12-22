using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.ExceptionServices;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Random;
using MegaCrit.Sts2.Core.Rewards;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.ValueProps;

namespace VegetaMod.VegetaCode.Compatibility;

public static class VegetaBetaCompat
{
	private const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;

	// the public branch's commands (null on the beta)
	private static readonly Func<AttackCommand, CardModel, AttackCommand> s_fromCard =
		Del<Func<AttackCommand, CardModel, AttackCommand>>(Old(typeof(AttackCommand), "FromCard", typeof(AttackCommand), typeof(CardModel)));
	private static readonly Func<PlayerChoiceContext, CardModel, bool, bool, Task> s_exhaust =
		Del<Func<PlayerChoiceContext, CardModel, bool, bool, Task>>(Old(typeof(CardCmd), "Exhaust", typeof(Task), typeof(PlayerChoiceContext), typeof(CardModel), typeof(bool), typeof(bool)));
	private static readonly Func<PlayerChoiceContext, Creature, decimal, ValueProp, Creature, CardModel, Task<IEnumerable<DamageResult>>> s_damage =
		Del<Func<PlayerChoiceContext, Creature, decimal, ValueProp, Creature, CardModel, Task<IEnumerable<DamageResult>>>>(Old(typeof(CreatureCmd), "Damage", typeof(Task<IEnumerable<DamageResult>>), typeof(PlayerChoiceContext), typeof(Creature), typeof(decimal), typeof(ValueProp), typeof(Creature), typeof(CardModel)));
	private static readonly Func<Creature, decimal, Task> s_loseBlock =
		Del<Func<Creature, decimal, Task>>(Old(typeof(CreatureCmd), "LoseBlock", typeof(Task), typeof(Creature), typeof(decimal)));
	private static readonly Func<PlayerChoiceContext, Creature, decimal, bool, Task> s_loseMaxHp =
		Del<Func<PlayerChoiceContext, Creature, decimal, bool, Task>>(Old(typeof(CreatureCmd), "LoseMaxHp", typeof(Task), typeof(PlayerChoiceContext), typeof(Creature), typeof(decimal), typeof(bool)));
	private static readonly Action<Player, Rng, CombatState> s_populate =
		Del<Action<Player, Rng, CombatState>>(Old(typeof(Player), "PopulateCombatState", typeof(void), typeof(Rng), typeof(CombatState)));
	private static readonly ConstructorInfo s_oldReward = OldCtor(typeof(CardReward), typeof(CardCreationOptions), typeof(int), typeof(Player), typeof(PlayerChoiceSynchronizer));
	// the newer shape of the three commands that v0.111.1 only has in the older one (looked up only when the older one is absent)
	private static readonly MethodInfo s_newLoseMaxHp = s_loseMaxHp != null ? null : Newer(typeof(CreatureCmd), "LoseMaxHp", 4, typeof(PlayerChoiceContext), typeof(Creature), typeof(decimal));
	private static readonly MethodInfo s_newPopulate = s_populate != null ? null : Newer(typeof(Player), "PopulateCombatState", 2, typeof(Rng));
	private static readonly ConstructorInfo s_newReward = s_oldReward != null ? null : NewerCtor(typeof(CardReward), 5, typeof(CardCreationOptions), typeof(int), typeof(Player));
	private static readonly MethodInfo s_oldModifyDamage = Old(typeof(Hook), "ModifyDamage", typeof(decimal), typeof(IRunState), typeof(ICombatState), typeof(Creature), typeof(Creature), typeof(decimal), typeof(ValueProp), typeof(CardModel), typeof(ModifyDamageHookType), typeof(CardPreviewMode), typeof(IEnumerable<AbstractModel>).MakeByRefType());
	private static readonly Action<CardModel> s_upgrade = Del<Action<CardModel>>(Old(typeof(CardModel), "UpgradeInternal", typeof(void)));
	private static readonly Action<CardModel, bool> s_upgradeFlag = s_upgrade != null ? null : Del<Action<CardModel, bool>>(Old(typeof(CardModel), "UpgradeInternal", typeof(void), typeof(bool)));

	/// <summary>One log line at start-up: which game version's commands are in use (all 8 must agree).</summary>
	public static string Report()
	{
		int old = 0;
		foreach (object o in new object[] { s_fromCard, s_exhaust, s_damage, s_loseBlock, s_loseMaxHp, s_populate, s_oldReward, s_oldModifyDamage }) { if (o != null) { old++; } }
		List<string> missing = new List<string>();
		if (s_loseMaxHp == null && s_newLoseMaxHp == null) { missing.Add("LoseMaxHp"); }
		if (s_populate == null && s_newPopulate == null) { missing.Add("PopulateCombatState"); }
		if (s_oldReward == null && s_newReward == null) { missing.Add("CardReward"); }
		if (s_upgrade == null && s_upgradeFlag == null) { missing.Add("UpgradeInternal"); }
		return old + " of 8 game commands in their older shape" + (missing.Count == 0 ? ", none missing" : "; NOT FOUND in either shape: " + string.Join(", ", missing))
			+ "; card upgrade: " + (s_upgrade != null ? "without the silent flag" : s_upgradeFlag != null ? "with the silent flag" : "NOT FOUND");
	}

	/// <summary>The game's CardModel.UpgradeInternal in whichever shape this game version has (the caller still runs FinalizeUpgradeInternal).</summary>
	public static void UpgradeInternal(CardModel card)
	{
		if (s_upgrade != null) { s_upgrade(card); }
		else if (s_upgradeFlag != null) { s_upgradeFlag(card, false); }
		else { throw new InvalidOperationException("Vegeta: the game command UpgradeInternal was not found in this game version"); }
	}

	public static AttackCommand FromVegetaCard(this AttackCommand command, CardModel card, CardPlay cardPlay)
	{
		return s_fromCard != null ? s_fromCard(command, card) : NewFromCard(command, card, cardPlay);
	}

	public static Task Exhaust(PlayerChoiceContext choiceContext, CardModel card, bool causedByEthereal = false, bool skipVisuals = false)
	{
		return s_exhaust != null ? s_exhaust(choiceContext, card, causedByEthereal, skipVisuals) : NewExhaust(choiceContext, card, causedByEthereal, skipVisuals);
	}

	public static Task<IEnumerable<DamageResult>> DamageFromCard(PlayerChoiceContext choiceContext, Creature target, decimal amount, ValueProp props, Creature dealer, CardModel cardSource, CardPlay cardPlay)
	{
		return s_damage != null ? s_damage(choiceContext, target, amount, props, dealer, cardSource) : NewDamage(choiceContext, target, amount, props, dealer, cardSource, cardPlay);
	}

	public static Task LoseBlock(PlayerChoiceContext choiceContext, Creature target, decimal amount, Creature remover = null)
	{
		return s_loseBlock != null ? s_loseBlock(target, amount) : NewLoseBlock(choiceContext, target, amount, remover);
	}

	/// <summary>Max HP loss not caused by a card (the public branch's last argument was false at every call).</summary>
	public static Task LoseMaxHp(PlayerChoiceContext choiceContext, Creature creature, decimal amount)
	{
		return s_loseMaxHp != null ? s_loseMaxHp(choiceContext, creature, amount, false) : (Task)Reflect(s_newLoseMaxHp, "LoseMaxHp", null, choiceContext, creature, amount, null);
	}

	public static void PopulateCombatState(Player player, Rng rng, CombatState state)
	{
		if (s_populate != null) { s_populate(player, rng, state); } else { Reflect(s_newPopulate, "PopulateCombatState", player, rng, state); }
	}

	public static CardReward NewCardReward(CardCreationOptions options, int cardCount, Player player)
	{
		if (s_oldReward == null)
		{
			if (s_newReward == null) { throw new InvalidOperationException("Vegeta: no CardReward constructor this mod knows in this game version"); }
			return (CardReward)Invoke(() => s_newReward.Invoke(new object[] { options, cardCount, player, null, null }));
		}
		return (CardReward)Invoke(() => s_oldReward.Invoke(new object[] { options, cardCount, player, null }));
	}

	/// <summary>Hook.ModifyDamage without a card play (the beta's extra argument is null).</summary>
	public static decimal ModifyDamage(IRunState runState, ICombatState combatState, Creature target, Creature dealer, decimal damage, ValueProp props, CardModel cardSource, ModifyDamageHookType hookType, CardPreviewMode previewMode, out IEnumerable<AbstractModel> modifiers)
	{
		if (s_oldModifyDamage == null) { return NewModifyDamage(runState, combatState, target, dealer, damage, props, cardSource, hookType, previewMode, out modifiers); }
		object[] args = new object[] { runState, combatState, target, dealer, damage, props, cardSource, hookType, previewMode, null };
		decimal result = (decimal)Invoke(() => s_oldModifyDamage.Invoke(null, args));
		modifiers = args[9] as IEnumerable<AbstractModel>;
		return result;
	}

	// ---- the newer shape of the five commands v0.111.1 has, each in its own method so a game without them never compiles the call ----
	[MethodImpl(MethodImplOptions.NoInlining)]
	private static AttackCommand NewFromCard(AttackCommand command, CardModel card, CardPlay cardPlay) { return command.FromCard(card, cardPlay); }

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static Task NewExhaust(PlayerChoiceContext choiceContext, CardModel card, bool causedByEthereal, bool skipVisuals) { return CardCmd.Exhaust(choiceContext, card, causedByEthereal, skipVisuals); }

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static Task<IEnumerable<DamageResult>> NewDamage(PlayerChoiceContext choiceContext, Creature target, decimal amount, ValueProp props, Creature dealer, CardModel cardSource, CardPlay cardPlay) { return CreatureCmd.Damage(choiceContext, target, amount, props, dealer, cardSource, cardPlay); }

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static Task NewLoseBlock(PlayerChoiceContext choiceContext, Creature target, decimal amount, Creature remover) { return CreatureCmd.LoseBlock(choiceContext, target, amount, remover); }

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static decimal NewModifyDamage(IRunState runState, ICombatState combatState, Creature target, Creature dealer, decimal damage, ValueProp props, CardModel cardSource, ModifyDamageHookType hookType, CardPreviewMode previewMode, out IEnumerable<AbstractModel> modifiers)
	{
		return Hook.ModifyDamage(runState, combatState, target, dealer, damage, props, cardSource, null, hookType, previewMode, out modifiers);
	}

	// ---- lookups ----
	private static MethodInfo Old(Type type, string name, Type returnType, params Type[] args)
	{
		try
		{
			MethodInfo m = type.GetMethod(name, Any, null, args, null);
			return (m != null && m.ReturnType == returnType && Exact(m, args)) ? m : null;
		}
		catch (Exception) { return null; }   // a type in the old signature is missing: not the public branch
	}

	// the newer shape of a command: the method with this many parameters whose leading ones are exactly these types and whose extra
	// ones can take null
	private static MethodInfo Newer(Type type, string name, int count, params Type[] leading)
	{
		try
		{
			foreach (MethodInfo m in type.GetMethods(Any)) { if (m.Name == name && Leading(m, count, leading)) { return m; } }
		}
		catch (Exception) { }
		return null;
	}

	private static ConstructorInfo NewerCtor(Type type, int count, params Type[] leading)
	{
		try
		{
			foreach (ConstructorInfo c in type.GetConstructors(Any)) { if (Leading(c, count, leading)) { return c; } }
		}
		catch (Exception) { }
		return null;
	}

	private static bool Leading(MethodBase m, int count, Type[] leading)
	{
		ParameterInfo[] ps = m.GetParameters();
		if (ps.Length != count) { return false; }
		for (int i = 0; i < ps.Length; i++)
		{
			if (i < leading.Length ? ps[i].ParameterType != leading[i] : ps[i].ParameterType.IsValueType) { return false; }
		}
		return true;
	}

	private static object Reflect(MethodInfo m, string name, object instance, params object[] args)
	{
		if (m == null) { throw new InvalidOperationException("Vegeta: the game command " + name + " was not found in this game version"); }
		return Invoke(() => m.Invoke(instance, args));
	}

	private static ConstructorInfo OldCtor(Type type, params Type[] args)
	{
		try
		{
			ConstructorInfo c = type.GetConstructor(Any, null, args, null);
			return (c != null && Exact(c, args)) ? c : null;
		}
		catch (Exception) { return null; }
	}

	// the default lookup also accepts compatible parameter types: only the exact old signature counts
	private static bool Exact(MethodBase m, Type[] args)
	{
		ParameterInfo[] ps = m.GetParameters();
		if (ps.Length != args.Length) { return false; }
		for (int i = 0; i < ps.Length; i++) { if (ps[i].ParameterType != args[i]) { return false; } }
		return true;
	}

	private static T Del<T>(MethodInfo m) where T : Delegate
	{
		return m == null ? null : (T)Delegate.CreateDelegate(typeof(T), m);
	}

	// reflection calls: rethrow the game's own exception, not the reflection wrapper
	private static object Invoke(Func<object> call)
	{
		try { return call(); }
		catch (TargetInvocationException ex) when (ex.InnerException != null)
		{
			ExceptionDispatchInfo.Capture(ex.InnerException).Throw();
			throw;
		}
	}
}
