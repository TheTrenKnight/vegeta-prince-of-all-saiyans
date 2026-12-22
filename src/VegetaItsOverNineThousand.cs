// VegetaItsOverNineThousand: the card "ITS OVER 9000!" (Uncommon Skill; 0 Energy, 0 Ki; target: Self).
// Text: You may Exhaust up to 2 cards from your Hand. Gain 2 Ki for each card Exhausted.
// Upgrade: ExhaustPickMax +1.
// Played by VegetaCardMoves.ItsOverNineThousand.

using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace VegetaMod.VegetaCode.Cards.Uncommon;

public class VegetaItsOverNineThousand : VegetaCard
{
	public override int CanonicalStarCost => 0;

	public override IEnumerable<CardKeyword> CanonicalKeywords => new CardKeyword[] { CardKeyword.Exhaust };

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[] { new DynamicVar("ExhaustPickMax", 2m), new DynamicVar("KiPer", 2m) };

	public VegetaItsOverNineThousand()
		: base(0, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
	{
	}

	protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		return VegetaCardMoves.ItsOverNineThousand(this, choiceContext, cardPlay);
	}

	protected override void OnUpgrade()
	{
		DynamicVars["ExhaustPickMax"].UpgradeValueBy(1m);
	}
}
