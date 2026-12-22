using System;
using System.Collections.Generic;
using MegaCrit.Sts2.Core.Models;
using VegetaMod.VegetaCode.Encounters;
using VegetaMod.VegetaCode.Monsters.Cell;
using VegetaMod.VegetaCode.Cards;

namespace VegetaMod.VegetaCode.Encounters
{
	public static class VegetaEncounterCode
	{
		public static IEnumerable<MonsterModel> Cast(CellBossEncounter encounter)
		{
			List<MonsterModel> list = new List<MonsterModel>();
			list.Add((MonsterModel)(object)ModelDb.Monster<CellBoss>());
			list.Add((MonsterModel)(object)ModelDb.Monster<CellJunior>());
			return list.ToArray();
		}

		public static IReadOnlyList<ValueTuple<MonsterModel, string>> Opening(CellBossEncounter encounter)
		{
			MonsterModel item = ((MonsterModel)ModelDb.Monster<CellBoss>()).ToMutable();
			return new ValueTuple<MonsterModel, string>[1]
			{
				new ValueTuple<MonsterModel, string>(item, "cell")
			};
		}
	}
}
