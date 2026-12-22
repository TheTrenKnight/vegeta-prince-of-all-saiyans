// VegetaNaturalConfidencePower: the power "Natural Confidence".
// Text: At the start of your turn, gain Ego and draw cards.

using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using VegetaMod.VegetaCode.Cards;
using VegetaMod.VegetaCode.Patches;

namespace VegetaMod.VegetaCode.Powers;

public sealed class VegetaNaturalConfidencePower : VegetaPower
{

	public override PowerType Type => PowerType.Buff;

	public override PowerStackType StackType => PowerStackType.Counter;

	protected override string SmartDescriptionLocKey => "VEGETAMOD-VEGETA_NATURAL_CONFIDENCE_POWER.smartDescription";

	public override Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
	{
		return VegetaSmallCode.EchoTurnStart(this, choiceContext, player);
	}

}
