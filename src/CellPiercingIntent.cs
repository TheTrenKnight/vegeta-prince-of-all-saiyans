using System.Collections.Generic;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;

namespace VegetaMod.VegetaCode.Monsters.Cell;

public sealed class CellPiercingIntent : SingleAttackIntent
{
	private const string Table = "monsters";
	private const string Key = "VEGETAMOD-CELL_BOSS.piercingIntent";

	public CellPiercingIntent(int damage)
		: base(damage)
	{
	}

	protected override LocString GetIntentDescription(IEnumerable<Creature> targets, Creature owner)
	{
		LocString attack = base.GetIntentDescription(targets, owner);
		if (!LocString.Exists(Table, Key)) { return attack; }
		LocString text = new LocString(Table, Key);
		text.Add("Attack", attack.GetFormattedText());
		return text;
	}
}
