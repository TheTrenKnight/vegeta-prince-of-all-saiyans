// CellJunior: Cell Jr., the small fighters Cell spawns: model, HP, and their move rotation (VegetaCellJuniorMoves).

using MegaCrit.Sts2.Core.Entities.Ascension;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using VegetaMod.VegetaCode.Cards;

namespace VegetaMod.VegetaCode.Monsters.Cell;

public sealed class CellJunior : CellJuniorBase
{

	public override string CustomVisualPath => "res://Vegeta/Scenes/Cell/CellJuniorVisual.tscn";

	protected override string VisualsPath => "res://Vegeta/Scenes/Cell/CellJuniorVisual.tscn";

	public override int MinInitialHp => AscensionHelper.GetValueIfAscension(AscensionLevel.ToughEnemies, 53, 50);

	public override int MaxInitialHp => MinInitialHp;

	public static int RushDamage => AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, 13, 11);

	public static int KickDamage => AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, 11, 9);

	protected override MonsterMoveStateMachine GenerateMoveStateMachine()
	{
		return VegetaCellBrood.JuniorRotation(this);
	}
}
