// VegetaGravity: the numbers of the Capsule Corp Gravity Training Room.
// The rank is tied to Vegeta's Saiyan Scouter: no separate relic.

using System;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;
using VegetaMod.VegetaCode.Encounters;
using VegetaMod.VegetaCode.Relics;

namespace VegetaMod.VegetaCode.Gravity;

public static class VegetaGravity
{
	public const int MaxRank = 15;

	private static readonly int[] Multipliers = { 1, 10, 20, 30, 40, 50, 60, 70, 80, 90, 100, 200, 300, 400, 500, 1000 };

	public static int Clamp(int rank) { return Math.Max(0, Math.Min(MaxRank, rank)); }

	/// <summary>The "x" number shown for a rank: 10, 20 ... 100, 200 ... 1000 (1 for Normal).</summary>
	public static int Multiplier(int rank) { return Multipliers[Clamp(rank)]; }

	/// <summary>The rank a gravity number stands for (1000 -> 15); 0 when it is not one of the levels.</summary>
	public static int RankOf(int multiplier) { return System.Math.Max(0, System.Array.IndexOf(Multipliers, multiplier)); }

	// ---- enemies
	public static int EnemyHpPercent(int rank) { return 5 * Clamp(rank); }

	public static int EnemyDamagePercent(int rank) { return 2 * Clamp(rank); }

	public static int SoftenedHpPercent(int rank) { return 2 * Clamp(rank); }

	public static int SoftenedDamagePercent(int rank) { return Clamp(rank); }

	public static bool IsSoftened(EncounterModel encounter) { return encounter is CellBossEncounter || encounter is Android19Elite; }

	// the Kakarot mod's fight, known only by name (no reference to that mod)
	public static bool IsFrieza(EncounterModel encounter) { return encounter != null && encounter.GetType().Name == "FriezaBossEncounter"; }

	public static int EnemyHpPercentIn(int rank, EncounterModel encounter)
	{
		if (IsFrieza(encounter)) { return 0; }
		return IsSoftened(encounter) ? SoftenedHpPercent(rank) : EnemyHpPercent(rank);
	}

	public static int EnemyDamagePercentIn(int rank, EncounterModel encounter)
	{
		if (IsFrieza(encounter)) { return 0; }
		return IsSoftened(encounter) ? SoftenedDamagePercent(rank) : EnemyDamagePercent(rank);
	}

	// ---- Vegeta's penalties (60x is rank 6, 70x 7, 80x 8, 90x 9, 500x 14, 1000x 15)
	public static int StrengthLoss(int rank) { return rank >= 8 ? 2 : rank >= 6 ? 1 : 0; }

	public static int DexterityLoss(int rank) { return rank >= 9 ? 2 : rank >= 7 ? 1 : 0; }

	public static bool AlwaysWeak(int rank) { return rank >= 14; }

	public static bool AlwaysVulnerable(int rank) { return rank >= 15; }

	// ---- rewards (100x is rank 10, 200x 11, 300x 12, 400x 13)
	public static int GoldPercent(int rank) { return rank <= 0 ? 0 : Math.Min(50, 5 + 5 * rank); }

	public static bool MaxHpPerWin(int rank) { return rank >= 10; }

	public static int StartingKi(int rank) { return rank >= 12 ? 2 : rank >= 11 ? 1 : 0; }

	public static bool Meditate(int rank) { return rank >= 13; }

	public static bool Train(int rank) { return rank >= 1; }

	// <summary>"The Strongest in the Universe" (1000x): once per combat, the first blow that would kill Vegeta leaves him at 1 HP.
	// A rest site now gives one normal action at every level, plus Meditate as a free extra from 400x.</summary>
	public static bool SurviveKillingBlow(int rank) { return rank >= 15; }

	public static bool HealAfterFight(int rank) { return rank >= 14; }

	public const int HealAfterFightAmount = 3;

	// ---- the run's gravity
	/// <summary>The first Scouter (or Royal Pedigree) among the run's players that holds a gravity rank (the one that scales the enemies), or null.</summary>
	public static VegetaSaiyanScouter Find(IRunState run)
	{
		if (run == null) { return null; }
		foreach (Player player in run.Players)
		{
			VegetaSaiyanScouter relic = VegetaSaiyanScouter.ResolveScouter(player);
			if (relic != null && relic.GravityActive) { return relic; }
		}
		return null;
	}

	public static int RankIn(IRunState run)
	{
		VegetaSaiyanScouter relic = Find(run);
		return relic == null ? 0 : relic.GravityRank;
	}
}
