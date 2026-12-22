// VegetaGravityRoom: the Capsule Corp Gravity Training Room's rules, run from Vegeta's Saiyan Scouter.
// - enemies deal more attack damage to Vegeta (only hits on a Vegeta are raised, so co-op teammates are not hit harder; enemy Max HP
//   is in VegetaGravityMonsterHpPatch and its two sister patches, and is shared by nature)
// - rewards: gold, Max HP per combat won, Ki at combat start, the heal after each fight; at rest sites Meditate
//   (VegetaMeditateRestSiteOption), a free extra action; at 1000x one killing blow per combat is survived with 1 HP.
// VegetaSaiyanScouter forwards its hooks here. The 6-argument damage modifiers are bridged to older game versions by
// VegetaGameVersionBridges (it finds them on the Scouter class).

using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.RestSite;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.ValueProps;
using VegetaMod.VegetaCode.Helpers;
using VegetaMod.VegetaCode.Relics;

namespace VegetaMod.VegetaCode.Gravity;

public static class VegetaGravityRoom
{
	private static bool InCombat(VegetaSaiyanScouter relic)
	{
		return relic.GravityActive && relic.Owner.Creature != null && relic.Owner.Creature.CombatState != null;
	}

	/// <summary>The upgraded Scouter takes over the old one's gravity rank (Royal Pedigree replacing the Saiyan Scouter), and where
	/// Meditate stands for this act.</summary>
	public static void CarryOver(RelicModel from, RelicModel to)
	{
		VegetaSaiyanScouter old = from as VegetaSaiyanScouter, next = to as VegetaSaiyanScouter;
		if (old == null || next == null || old == next || old.GravityRank <= 0 || next.GravityRank > 0) { return; }
		next.VegetaGravityRank = old.GravityRank;
		next.VegetaGravityMeditateSite = old.VegetaGravityMeditateSite;
		next.VegetaGravityMeditateUsedSite = old.VegetaGravityMeditateUsedSite;
		next.VegetaGravityTrainedStrength = old.VegetaGravityTrainedStrength;
		next.VegetaGravityTrainedDexterity = old.VegetaGravityTrainedDexterity;
		next.VegetaGravityDexterityAct = old.VegetaGravityDexterityAct;
	}

	private static int SiteNumber(Player player)
	{
		return (player.RunState.CurrentActIndex + 1) * 1000 + player.RunState.ActFloor;
	}

	/// <summary>Adds Train at every rest site from 10x gravity, and Meditate at the first rest site reached in each act, from 400x
	/// gravity, until it has been used there.</summary>
	public static bool RestOptions(VegetaSaiyanScouter relic, Player player, ICollection<RestSiteOption> options)
	{
		if (player != relic.Owner || !relic.GravityActive) { return false; }
		bool added = false;
		if (VegetaGravity.Train(relic.GravityRank))
		{
			options.Add(new VegetaTrainRestSiteOption(player));
			added = true;
		}
		if (!VegetaGravity.Meditate(relic.GravityRank)) { return added; }
		int site = SiteNumber(player);
		if (relic.VegetaGravityMeditateSite / 1000 != site / 1000)
		{
			relic.VegetaGravityMeditateSite = site;   // the first rest site of this act: Meditate belongs to it
		}
		if (relic.VegetaGravityMeditateSite != site || relic.VegetaGravityMeditateUsedSite == site) { return added; }
		options.Add(new VegetaMeditateRestSiteOption(player));
		return true;
	}

	// <summary>Train was taken: 1 more Strength or Dexterity for the rest of the run (it shows in the next fight, see NetStrength).
	// Strength has no limit per run: its price is the rest site's action.
	public static void Trained(VegetaSaiyanScouter relic, bool strength)
	{
		if (relic == null) { return; }
		if (strength) { relic.VegetaGravityTrainedStrength++; }
		else
		{
			relic.VegetaGravityTrainedDexterity++;
			relic.VegetaGravityDexterityAct = relic.Owner.RunState.CurrentActIndex + 1;
		}
		relic.Flash();
		Godot.GD.Print("[Vegeta] Gravity Room: trained " + (strength ? "Strength" : "Dexterity") + "; now +" + relic.VegetaGravityTrainedStrength + " Strength, +" + relic.VegetaGravityTrainedDexterity + " Dexterity.");
	}

	/// <summary>Dexterity can still be trained in this act (once per act).</summary>
	public static bool CanTrainDexterity(VegetaSaiyanScouter relic)
	{
		return relic != null && relic.Owner != null && relic.VegetaGravityDexterityAct != relic.Owner.RunState.CurrentActIndex + 1;
	}

	// <summary>Gravity's Strength and Dexterity on Vegeta in a fight: what Train has won minus what the level takes, ONE number
	// each.
	public static int NetStrength(Creature creature)
	{
		VegetaSaiyanScouter relic = ActiveScouter(creature);
		return relic == null ? 0 : relic.VegetaGravityTrainedStrength - VegetaGravity.StrengthLoss(relic.GravityRank);
	}

	public static int NetDexterity(Creature creature)
	{
		VegetaSaiyanScouter relic = ActiveScouter(creature);
		return relic == null ? 0 : relic.VegetaGravityTrainedDexterity - VegetaGravity.DexterityLoss(relic.GravityRank);
	}

	public static int StrengthLossOf(Creature creature)
	{
		VegetaSaiyanScouter relic = ActiveScouter(creature);
		return relic == null ? 0 : VegetaGravity.StrengthLoss(relic.GravityRank);
	}

	public static int DexterityLossOf(Creature creature)
	{
		VegetaSaiyanScouter relic = ActiveScouter(creature);
		return relic == null ? 0 : VegetaGravity.DexterityLoss(relic.GravityRank);
	}

	private static VegetaSaiyanScouter ActiveScouter(Creature creature)
	{
		if (creature == null || creature.Player == null) { return null; }
		VegetaSaiyanScouter relic = VegetaSaiyanScouter.ResolveScouter(creature.Player);
		return relic != null && relic.GravityActive ? relic : null;
	}

	public static void Meditated(VegetaSaiyanScouter relic)
	{
		if (relic == null) { return; }
		relic.VegetaGravityMeditateUsedSite = SiteNumber(relic.Owner);
		relic.Flash();
	}

	public static bool CampDone(VegetaSaiyanScouter relic, Player player)
	{
		if (player != relic.Owner || !relic.GravityActive) { return true; }
		if (NormalActionsTaken(player) < 1) { return false; }         // only Meditate so far: the normal action is still his
		return s_withoutMeditate || !MeditateWaiting(relic, player);  // normal action used: over, unless Meditate is still on offer
	}

	// set only while WouldCloseWithoutMeditate asks the game the same question again
	[System.ThreadStatic] private static bool s_withoutMeditate;

	/// <summary>Would this rest site be over by now if Meditate were not waiting? False when something else (another relic or mod
	/// that gives more rest site actions) is keeping it open; then its actions must stay.</summary>
	private static bool WouldCloseWithoutMeditate(Player player)
	{
		s_withoutMeditate = true;
		try { return MegaCrit.Sts2.Core.Hooks.Hook.ShouldDisableRemainingRestSiteOptions(player.RunState, player); }
		finally { s_withoutMeditate = false; }
	}

	/// <summary>The actions taken at this rest site that are not Meditate (the game has already written the one just taken into the
	/// rest site's history).</summary>
	private static int NormalActionsTaken(Player player)
	{
		var entry = player.RunState.CurrentMapPointHistoryEntry;
		if (entry == null) { return int.MaxValue; }
		int n = 0;
		foreach (string id in entry.GetEntry(player.NetId).RestSiteChoices)
		{
			if (id != VegetaMeditateRestSiteOption.Id) { n++; }
		}
		return n;
	}

	/// <summary>Meditate is on offer at this rest site, not used yet, and there is a card it could remove.</summary>
	private static bool MeditateWaiting(VegetaSaiyanScouter relic, Player player)
	{
		if (!VegetaGravity.Meditate(relic.GravityRank)) { return false; }
		int site = SiteNumber(player);
		if (relic.VegetaGravityMeditateSite != site || relic.VegetaGravityMeditateUsedSite == site) { return false; }
		foreach (CardModel card in player.Deck.Cards)
		{
			if (card.IsRemovable) { return true; }
		}
		return false;
	}

	/// <summary>After a normal action at a rest site where Meditate still waits: true when every other normal action has to go, so that
	/// Meditate is the only thing left.</summary>
	public static bool OnlyMeditateLeft(Player player)
	{
		VegetaSaiyanScouter relic = VegetaSaiyanScouter.ResolveScouter(player);
		if (relic == null || !relic.GravityActive) { return false; }
		return NormalActionsTaken(player) >= 1 && MeditateWaiting(relic, player) && WouldCloseWithoutMeditate(player);
	}

	// ---- "The Strongest in the Universe" (1000x): once per combat, the first blow that would kill Vegeta leaves him at 1 HP.
	public static bool ShouldDie(VegetaSaiyanScouter relic, Creature creature)
	{
		return !CanSurvive(relic, creature);
	}

	private static bool CanSurvive(VegetaSaiyanScouter relic, Creature creature)
	{
		if (creature == null || !InCombat(relic) || creature != relic.Owner.Creature) { return false; }
		if (!VegetaGravity.SurviveKillingBlow(relic.GravityRank)) { return false; }
		return !(relic.VegetaGravitySurvivedIn != null && relic.VegetaGravitySurvivedIn.TryGetTarget(out object used) && ReferenceEquals(used, creature.CombatState));
	}

	public static async Task AfterPreventingDeath(VegetaSaiyanScouter relic, Creature creature)
	{
		if (!CanSurvive(relic, creature)) { return; }
		relic.VegetaGravitySurvivedIn = new System.WeakReference<object>(creature.CombatState);   // used up for this combat
		relic.Flash();
		Godot.GD.Print("[Vegeta] Gravity Room: The Strongest in the Universe, a killing blow survived with 1 HP.");
		await CreatureCmd.Heal(creature, 1m, true);
	}

	// ---- always Weak (his attacks x0.75), always Vulnerable (attacks on him x1.5), and the enemies' attack damage bonus
	public static decimal DamageMultiplicative(VegetaSaiyanScouter relic, Creature target, ValueProp props, Creature dealer)
	{
		if (!InCombat(relic) || dealer == null || !props.IsPoweredAttack()) { return 1m; }
		Creature me = relic.Owner.Creature;
		int rank = relic.GravityRank;
		decimal factor = 1m;
		if (dealer == me && VegetaGravity.AlwaysWeak(rank) && !me.HasPower<WeakPower>()) { factor *= 0.75m; }
		if (target == me && VegetaGravity.AlwaysVulnerable(rank) && !me.HasPower<VulnerablePower>()) { factor *= 1.5m; }
		// the enemies' bonus counts only for hits on this Vegeta: a teammate's hits taken are not raised, and with two Vegetas each
		// one's Scouter covers his own
		if (target == me && dealer.Side == CombatSide.Enemy && dealer.Monster != null)
		{
			factor *= 1m + VegetaGravity.EnemyDamagePercentIn(rank, me.CombatState.Encounter) / 100m;
		}
		return factor;
	}

	// ---- rewards
	public static decimal GoldGained(VegetaSaiyanScouter relic, Player player, decimal amount)
	{
		if (!relic.GravityActive || player != relic.Owner || amount <= 0m) { return amount; }
		return amount * (1m + VegetaGravity.GoldPercent(relic.GravityRank) / 100m);
	}

	// ---- what shows under his health bar: the level (VegetaGravityTrainingPower: display only) and gravity's Strength and Dexterity
	// (VegetaGravityStrengthPower / VegetaGravityDexterityPower: they show AND apply the number, which they read from the Scouter).
	// Put on at the start of a fight and looked for again at the start of each of his turns, in case something took them off: they are
	// buffs nothing in the game takes off by itself, but falling and being revived clears everything.
	// Gravity's Strength shows when the level takes Strength or Train has given some, also at exactly 0; the same for Dexterity.
	public static async Task ShowLevel(VegetaSaiyanScouter relic)
	{
		if (!InCombat(relic)) { return; }
		Creature me = relic.Owner.Creature;
		if (!me.IsAlive || !me.CanReceivePowers) { return; }
		int rank = relic.GravityRank;
		if (!me.HasPower<VegetaMod.VegetaCode.Powers.VegetaGravityTrainingPower>())
		{
			await VegetaPowerCmd.Apply<VegetaMod.VegetaCode.Powers.VegetaGravityTrainingPower>(me, VegetaGravity.Multiplier(rank), me, null, true);
		}
		if ((VegetaGravity.StrengthLoss(rank) > 0 || relic.VegetaGravityTrainedStrength > 0) && !me.HasPower<VegetaMod.VegetaCode.Powers.VegetaGravityStrengthPower>())
		{
			await VegetaPowerCmd.Apply<VegetaMod.VegetaCode.Powers.VegetaGravityStrengthPower>(me, 1m, me, null, true);
		}
		if ((VegetaGravity.DexterityLoss(rank) > 0 || relic.VegetaGravityTrainedDexterity > 0) && !me.HasPower<VegetaMod.VegetaCode.Powers.VegetaGravityDexterityPower>())
		{
			await VegetaPowerCmd.Apply<VegetaMod.VegetaCode.Powers.VegetaGravityDexterityPower>(me, 1m, me, null, true);
		}
	}

	public static async Task CombatStart(VegetaSaiyanScouter relic)
	{
		await ShowLevel(relic);
		await CombatStartKi(relic);
	}

	public static async Task CombatStartKi(VegetaSaiyanScouter relic)
	{
		int ki = VegetaGravity.StartingKi(relic.GravityRank);
		if (!InCombat(relic) || ki <= 0) { return; }
		relic.Flash();
		await PlayerCmd.GainStars(ki, relic.Owner);
	}

	public static async Task CombatWon(VegetaSaiyanScouter relic, CombatRoom room)
	{
		if (!relic.GravityActive) { return; }
		Creature me = relic.Owner.Creature;
		if (me == null || !me.IsAlive) { return; }
		if (VegetaGravity.MaxHpPerWin(relic.GravityRank))
		{
			RoomType type = room == null ? RoomType.Monster : room.RoomType;
			int gain = type == RoomType.Boss ? 3 : type == RoomType.Elite ? 2 : 1;
			relic.Flash();
			await CreatureCmd.GainMaxHp(me, gain);
		}
		// High-Class Saiyan: recover 3 HP at the end of each fight unless at max HP (after the Max HP gain)
		if (VegetaGravity.HealAfterFight(relic.GravityRank) && me.CurrentHp < me.MaxHp)
		{
			relic.Flash();
			await CreatureCmd.Heal(me, VegetaGravity.HealAfterFightAmount, true);
		}
	}
}
