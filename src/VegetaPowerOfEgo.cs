// VegetaPowerOfEgo: the card "Power of Ego" (Rare Power; 2 Energy, 2 Ki; target: Self).
// Text: Whenever you play an Ego card, gain 1 temporary Strength and 2 Plating. Each extra copy adds 1 less Plating.
// Upgrade: Plating +1.
// Played by VegetaCardMoves.PowerOfEgo.

using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using VegetaMod.VegetaCode.Ego;
using System;
using System.Reflection;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using VegetaMod.VegetaCode.Helpers;
using VegetaMod.VegetaCode.Powers;
using VegetaMod.VegetaCode.Cards;
using VegetaMod.VegetaCode.Patches;

namespace VegetaMod.VegetaCode.Cards.Rare;

public class VegetaPowerOfEgo : VegetaCard
{
	public override int CanonicalStarCost => 2;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[] { new DynamicVar("StrengthGain", 1m), new DynamicVar("Plating", 2m) };

	protected override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[] { HoverTipFactory.FromPower<VegetaPowerOfEgoPower>(), HoverTipFactory.FromKeyword(VegetaEgoKeyword.Ego) };

	public VegetaPowerOfEgo()
		: base(2, CardType.Power, CardRarity.Rare, TargetType.Self)
	{
	}

	protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		return VegetaCardMoves.PowerOfEgo(this, choiceContext, cardPlay);
	}

	protected override void OnUpgrade()
	{
		DynamicVars["Plating"].UpgradeValueBy(1m);
	}
}
