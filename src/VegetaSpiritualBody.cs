// VegetaSpiritualBody: the card "Spiritual Body" (Rare Skill; 2 Energy; target: Self).
// Text: Gain 1 Intangible.
// Upgrade: loses Ethereal.
// Played by VegetaCardMoves.SpiritualBody.

using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;

namespace VegetaMod.VegetaCode.Cards.Rare;

public class VegetaSpiritualBody : VegetaCard
{
	public override IEnumerable<CardKeyword> CanonicalKeywords => new CardKeyword[] { CardKeyword.Ethereal, CardKeyword.Exhaust };

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[] { new PowerVar<IntangiblePower>(1m) };

	protected override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[] { HoverTipFactory.FromPower<IntangiblePower>() };

	protected override bool ShouldGlowGoldInternal => true;

	public VegetaSpiritualBody()
		: base(2, CardType.Skill, CardRarity.Rare, TargetType.Self)
	{
	}

	protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		return VegetaCardMoves.SpiritualBody(this, choiceContext, cardPlay);
	}

	protected override void OnUpgrade()
	{
		RemoveKeyword(CardKeyword.Ethereal);
	}
}
