// VegetaMeVegetaPower: the power "Me Vegeta!".
// Text: At the start of each turn, draw extra cards. They cost 1 less Energy this turn.

using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using VegetaMod.VegetaCode.Cards;
using VegetaMod.VegetaCode.Patches;

namespace VegetaMod.VegetaCode.Powers;

public sealed class VegetaMeVegetaPower : VegetaPower
{
	public override PowerType Type => PowerType.Buff;

	public override PowerStackType StackType => PowerStackType.Counter;

	public override Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
	{
		return VegetaPowerCode.AwakeningTurn(this, choiceContext, player);
	}
}
