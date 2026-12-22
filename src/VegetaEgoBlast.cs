// VegetaEgoBlast: the card "Ego Blast" (Common Attack; 1 Energy, 1 Ki; target: AnyEnemy).
// Text: Deal 12 damage. Gain 6 Ego.
// Upgrade: Damage +4.
// Played by VegetaCardMoves.EgoBlast.

using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;
using VegetaMod.VegetaCode.Ego;

namespace VegetaMod.VegetaCode.Cards.Common;

public class VegetaEgoBlast : VegetaCard
{
	public override int CanonicalStarCost => 1;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[] { new DamageVar(12m, ValueProp.Move) };

	protected override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[] { HoverTipFactory.FromKeyword(VegetaEgoKeyword.Ego) };

	public VegetaEgoBlast()
		: base(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
	{
	}

	protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		return VegetaCardMoves.EgoBlast(this, choiceContext, cardPlay);
	}

	protected override void OnUpgrade()
	{
		DynamicVars.Damage.UpgradeValueBy(4m);
	}
}
