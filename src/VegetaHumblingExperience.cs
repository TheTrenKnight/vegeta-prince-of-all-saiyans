// VegetaHumblingExperience: the card "Humbling Experience" (Uncommon Skill; 1 Energy; target: Self).
// Text: Gain 2 Ki. If you lose HP before your next turn, gain 1 Saiyan Supremacy.
// Upgrade: Stars +2.
// Played by VegetaCardMoves.HumblingExperience.

using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using VegetaMod.VegetaCode.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using VegetaMod.VegetaCode.Helpers;
using VegetaMod.VegetaCode.Cards.Rare;

namespace VegetaMod.VegetaCode.Cards.Uncommon;

public class VegetaHumblingExperience : VegetaCard
{
	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[] { new DynamicVar("Stars", 2m), new DynamicVar("Supremacy", 1m) };

	public VegetaHumblingExperience()
		: base(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
	{
	}

	protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		return VegetaCardMoves.HumblingExperience(this, choiceContext, cardPlay);
	}

	protected override void OnUpgrade()
	{
		DynamicVars["Stars"].UpgradeValueBy(2m);
	}

	protected override IEnumerable<IHoverTip> ExtraHoverTips
	{
		get
		{
			return new IHoverTip[] { HoverTipFactory.FromPower<VegetaSaiyanSupremacyPower>() };
		}
	}
}
