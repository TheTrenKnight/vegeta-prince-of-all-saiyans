// VegetaMajinEnergyPower: the power "Majin Energy".
// Text: At turn start, draw cards. Upgraded copies also give Ki.

using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using VegetaMod.VegetaCode.Cards;

namespace VegetaMod.VegetaCode.Powers;

public sealed class VegetaMajinEnergyPower : VegetaPower
{
	public override PowerType Type => PowerType.Buff;

	public override PowerStackType StackType => PowerStackType.Counter;

	public override Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
	{
		return VegetaCardPlaysGeneral.MajinEnergyTurnStart(this, choiceContext, player);
	}
}
