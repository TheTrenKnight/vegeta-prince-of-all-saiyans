// VegetaRuthlessElimination: the card "Ruthless Elimination" (Uncommon Attack; 1 Energy, 1 Ki; target: AnyEnemy).
// Text: Deal 15 damage to an enemy. If this kills, gain 1 extra Card Reward after combat.
// Upgrade: Damage +5.
// Played by VegetaCardMoves.RuthlessElimination.

using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace VegetaMod.VegetaCode.Cards.Uncommon;

public class VegetaRuthlessElimination : VegetaCard
{
	public override int CanonicalStarCost => 1;

	public override IEnumerable<CardKeyword> CanonicalKeywords => new CardKeyword[] { CardKeyword.Exhaust };

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[] { new DamageVar(15m, ValueProp.Move) };

	public VegetaRuthlessElimination()
		: base(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
	{
	}

	protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		return VegetaCardMoves.RuthlessElimination(this, choiceContext, cardPlay);
	}

	protected override void OnUpgrade()
	{
		DynamicVars.Damage.UpgradeValueBy(5m);
	}
}
