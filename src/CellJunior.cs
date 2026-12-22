// CellJunior: Cell Jr., the small fighters Cell spawns: model, HP, and their move rotation (VegetaCellJuniorMoves).

using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using VegetaMod.VegetaCode.Cards;

namespace VegetaMod.VegetaCode.Monsters.Cell;

public sealed class CellJunior : CellJuniorBase
{

	public override string CustomVisualPath => "res://Vegeta/Scenes/Cell/CellJuniorVisual.tscn";

	protected override string VisualsPath => "res://Vegeta/Scenes/Cell/CellJuniorVisual.tscn";

	public override int MinInitialHp => 50;

	public override int MaxInitialHp => 50;

	protected override MonsterMoveStateMachine GenerateMoveStateMachine()
	{
		return VegetaCellBrood.JuniorRotation(this);
	}
}
