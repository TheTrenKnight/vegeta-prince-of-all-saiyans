// VegetaBattleArmorPower: the power "Saiyan Battle Armor".
// Text: Gain Block and Ki at the start of your turn.

using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using VegetaMod.VegetaCode.Cards;

namespace VegetaMod.VegetaCode.Powers;

public sealed class VegetaBattleArmorPower : VegetaPower
{
	public override PowerType Type => PowerType.Buff;

	public override PowerStackType StackType => PowerStackType.Counter;

	public override Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
	{
		return VegetaCardsWoundedPrideArmorUppercut.BattleArmorTurnStart(this, choiceContext, player);
	}
}
