// Android19Elite: the Android 19 elite fight (Act 1, Underdocks).

using System.Collections.Generic;
using BaseLib.Abstracts;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Random;
using MegaCrit.Sts2.Core.Rooms;
using VegetaMod.VegetaCode.Monsters.Androids;

namespace VegetaMod.VegetaCode.Encounters;

public sealed class Android19Elite : CustomEncounterModel
{
	public Android19Elite()
		: base(RoomType.Elite)
	{
	}

	public override IEnumerable<MonsterModel> AllPossibleMonsters => new MonsterModel[] { ModelDb.Monster<Android19>() };

	public override BackgroundAssets CustomEncounterBackground(ActModel parentAct, Rng rng)
	{
		return new BackgroundAssets("vegetamod_android19", rng);
	}

	protected override IReadOnlyList<(MonsterModel, string?)> GenerateMonsters()
	{
		return new (MonsterModel, string?)[] { (ModelDb.Monster<Android19>().ToMutable(), null) };
	}

	public override bool IsValidForAct(ActModel act)
	{
		return false;
	}
}
