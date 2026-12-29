// VegetaBigBangAttack: the card "Big Bang Attack" (Rare Attack; 2 Energy, 2 Ki; target: AnyEnemy).
// Played by VegetaCardMoves.BigBang.

using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace VegetaMod.VegetaCode.Cards.Rare;

public class VegetaBigBangAttack : VegetaCard
{
	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[] { new DamageVar(36m, ValueProp.Move) };

	public override int CanonicalStarCost => 2;

	public VegetaBigBangAttack()
		: base(2, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy)
	{
	}

	protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		return VegetaCardMoves.BigBang(this, choiceContext, cardPlay);
	}

	protected override void OnUpgrade()
	{
		DynamicVars.Damage.UpgradeValueBy(8m);
	}
}
