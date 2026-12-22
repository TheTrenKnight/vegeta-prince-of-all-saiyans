// VegetaPowerBall: the card "Power Ball" (Basic Skill; 1 Energy; target: Self).
// Text: {IfUpgraded:show:Add a Great Ape Form to your Hand.|Put a Great Ape Form on top of your Draw Pile.} +1 Blutz Wave Energy.
// Upgrade: only the + on its name.
// Played by VegetaWaveChoice.PowerBallPlay.

using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using VegetaMod.VegetaCode.Cards.Token;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using VegetaMod.VegetaCode.Characters;
using VegetaMod.VegetaCode.Helpers;
using VegetaMod.VegetaCode.Powers;

namespace VegetaMod.VegetaCode.Cards.Basic;

public class VegetaPowerBall : VegetaCard
{
	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[0];

	protected override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[] { HoverTipFactory.FromCard<VegetaGreatApeForm>() };

	public override IEnumerable<CardKeyword> CanonicalKeywords => VegetaWaveChoice.PowerBallKeywords(this);

	public VegetaPowerBall()
		: base(1, CardType.Skill, CardRarity.Basic, TargetType.Self)
	{
	}

	protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		return VegetaWaveChoice.PowerBallPlay(this, choiceContext, cardPlay);
	}

	protected override void OnUpgrade()
	{
	}
}
