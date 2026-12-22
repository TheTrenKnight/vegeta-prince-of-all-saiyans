// VegetaChargeKi: the card "Charge Ki" (Basic Skill; 1 Energy; target: Self).
// Text: Gain 3 Ki. Return this card to your Hand.
// Upgrade: gains Innate.
// Played by VegetaCardMoves.ChargeKi.

using System.Collections.Generic;
using VegetaMod.VegetaCode.Compatibility;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace VegetaMod.VegetaCode.Cards.Basic;

public class VegetaChargeKi : VegetaCard, IVegetaResultPile
{
	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[] { new DynamicVar("Stars", 3m) };

	public VegetaChargeKi()
		: base(1, CardType.Skill, CardRarity.Basic, TargetType.Self)
	{
	}

	protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		return VegetaCardMoves.ChargeKi(this, choiceContext, cardPlay);
	}

	protected override void OnUpgrade()
	{
		AddKeyword(CardKeyword.Innate);
	}

	public PileType VegetaResultPile => PileType.Hand;   // the pile after a play
}
