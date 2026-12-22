// VegetaSenzuBean: the card "Senzu Bean" (Rare Skill; 0 Energy; target: Self).
// Text: Remove all debuffs from yourself. Heal 5 HP.
// Upgrade: gains Retain.
// Played by VegetaCardMoves.SenzuBean.

using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace VegetaMod.VegetaCode.Cards.Rare;

public class VegetaSenzuBean : VegetaCard
{
	public override IEnumerable<CardKeyword> CanonicalKeywords => new CardKeyword[] { CardKeyword.Exhaust };

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[] { new DynamicVar("Heal", 5m) };

	public VegetaSenzuBean()
		: base(0, CardType.Skill, CardRarity.Rare, TargetType.Self)
	{
	}

	protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		return VegetaCardMoves.SenzuBean(this, choiceContext, cardPlay);
	}

	protected override void OnUpgrade()
	{
		AddKeyword(CardKeyword.Retain);
	}
}
