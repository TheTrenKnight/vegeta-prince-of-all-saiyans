// VegetaFullPowerFinalExplosion: the card "Full Power Final Explosion" (Rare Attack; X Energy; target: AllEnemies).
// Text: Spend all Energy and Ki. Deal damage equal to Ki spent to ALL enemies, once for each Energy spent. Lose 20 HP. Your
// teammates gain 2 Strength.
// Upgrade: gains Retain.
// Played by VegetaCardsIgnoranceBulmaBigBang.FullPower.

using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace VegetaMod.VegetaCode.Cards.Rare;

public class VegetaFullPowerFinalExplosion : VegetaCard
{
	protected override bool HasEnergyCostX => true;

	public override bool HasStarCostX => true;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[0];

	public VegetaFullPowerFinalExplosion()
		: base(0, CardType.Attack, CardRarity.Rare, TargetType.AllEnemies)
	{
	}

	protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		return VegetaCardsIgnoranceBulmaBigBang.FullPower(this, choiceContext, cardPlay);
	}

	protected override void OnUpgrade()
	{
		AddKeyword(CardKeyword.Retain);
	}
}
