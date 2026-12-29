// CellJuniorBase: Shared parent of the Cell Jr. monsters: death sound, hurt sound type, and keeping their breathing animation going
// each turn.

using System.Collections.Generic;
using System.Threading.Tasks;
using BaseLib.Abstracts;
using MegaCrit.Sts2.Core.Audio;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Creatures;
using VegetaMod.VegetaCode.Cards;

namespace VegetaMod.VegetaCode.Monsters.Cell;

public abstract class CellJuniorBase : CustomMonsterModel
{

	public override bool HasDeathSfx => false;

	public override DamageSfxType TakeDamageSfxType => DamageSfxType.Magic;

	public override async Task AfterAddedToRoom()
	{
		await base.AfterAddedToRoom();
		VegetaMod.VegetaCode.Characters.VegetaIdle.Enemy(Creature);
	}

	public override Task AfterSideTurnStart(CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
	{
		return VegetaCellBrood.KeepBreathing(this, side, participants, combatState);
	}
}
