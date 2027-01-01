// CellBossEncounter: The Cell Games fight: Cell plus his Cell Jr. slots, its own background and scene, no normal rewards.
// VegetaEncounterCode builds the cast and the opening.

using System.Collections.Generic;
using BaseLib.Abstracts;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Random;
using MegaCrit.Sts2.Core.Rooms;
using VegetaMod.VegetaCode.Cards;

namespace VegetaMod.VegetaCode.Encounters;

public sealed class CellBossEncounter : CustomEncounterModel
{
	private static readonly string[] SlotNames = new string[5] { "support1", "support2", "support3", "support4", "cell" };

	// BaseLib's HasScene falls back to ScenePath when CustomScenePath is empty, so the fight finds its scene the same way.
	protected override string ScenePath => "res://scenes/encounters/vegetamod-cell_boss_encounter.tscn";

	public override bool ShouldGiveRewards => false;

	public override IReadOnlyList<string> Slots => SlotNames;

	public override IEnumerable<MonsterModel> AllPossibleMonsters => VegetaEncounterCode.Cast(this);

	public CellBossEncounter()
		: base(RoomType.Boss)
	{
	}

	public override BackgroundAssets CustomEncounterBackground(ActModel parentAct, Rng rng)
	{
		VegetaMod.VegetaCode.Patches.VegetaRunAndUiHooks.s_arenaMade = true;
		return new BackgroundAssets("vegetamod_cell", rng);
	}

	protected override IReadOnlyList<(MonsterModel, string?)> GenerateMonsters()
	{
		return VegetaEncounterCode.Opening(this);
	}

	public override bool IsValidForAct(ActModel act)
	{
		return false;
	}
}
