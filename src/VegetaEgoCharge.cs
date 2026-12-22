// VegetaEgoCharge: the card "Ego Charge" (Uncommon Skill; 0 Energy, 3 Ki; target: Self).
// Text: Draw 2 cards. Gain 5 Ego.
// Upgrade: Ego +2.
// Played by VegetaCardMoves.EgoCharge.

using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using System;
using System.Linq;
using System.Reflection;
using BaseLib.Utils;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using VegetaMod.VegetaCode.Cards.Common;
using VegetaMod.VegetaCode.Cards.Rare;
using VegetaMod.VegetaCode.Cards.Token;
using VegetaMod.VegetaCode.Helpers;
using VegetaMod.VegetaCode.Powers;
using VegetaMod.VegetaCode.Ego;
using VegetaMod.VegetaCode.Patches;

namespace VegetaMod.VegetaCode.Cards.Uncommon;

public class VegetaEgoCharge : VegetaCard
{
	public override int CanonicalStarCost => 3;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[] { new DynamicVar("Draw", 2m), new DynamicVar("Ego", 5m) };

	protected override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[] { HoverTipFactory.FromKeyword(VegetaEgoKeyword.Ego) };

	public VegetaEgoCharge()
		: base(0, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
	{
	}

	protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		return VegetaCardMoves.EgoCharge(this, choiceContext, cardPlay);
	}

	protected override void OnUpgrade()
	{
		DynamicVars["Ego"].UpgradeValueBy(2m);
	}
}
