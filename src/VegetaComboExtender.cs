// VegetaComboExtender: the card "Combo Extender" (Common Attack; 2 Energy; target: AnyEnemy).
// Text: Deal 8 damage. If the last card you played this turn was an Attack, gain 1 Energy.
// Upgrade: energy cost -1.
// Played by VegetaCardMoves.Combo.

using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using BaseLib.Utils;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using VegetaMod.VegetaCode.Helpers;

namespace VegetaMod.VegetaCode.Cards.Common;

public class VegetaComboExtender : VegetaCard
{
	protected override bool ShouldGlowGoldInternal => WasLastCardPlayedAttack;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[] { new DamageVar(8m, ValueProp.Move), new EnergyVar(1) };

	private bool WasLastCardPlayedAttack => VegetaCardMoves.FollowsAttack(this);

	public VegetaComboExtender()
		: base(2, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
	{
	}

	protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		return VegetaCardMoves.Combo(this, choiceContext, cardPlay);
	}

	protected override void OnUpgrade()
	{
		EnergyCost.UpgradeBy(-1);
	}
}
