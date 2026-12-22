// VegetaPrinceStep: the card "Prince's Step" (Uncommon Skill; 1 Energy; target: Self).
// Text: {IfUpgraded:show:|Discard 1 card. }This turn, your next Skill card other than Prince's Step or a transformation card is
// played twice.
// Upgrade: only the + on its name.
// Played by VegetaCardMoves.PrinceStep.

using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using VegetaMod.VegetaCode.Powers;

namespace VegetaMod.VegetaCode.Cards.Uncommon;

public class VegetaPrinceStep : VegetaCard
{
	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[] { new PowerVar<VegetaPrincesStepPower>(1m) };

	protected override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[] { HoverTipFactory.FromPower<VegetaPrincesStepPower>() };

	public VegetaPrinceStep()
		: base(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
	{
	}

	protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		return VegetaCardMoves.PrinceStep(this, choiceContext, cardPlay);
	}

	protected override void OnUpgrade()
	{
		// upgrading changes no numbers (only the card's name gets its +)
	}

	protected override bool IsPlayable
	{
		get
		{
			return VegetaCardsPrinceStepRoarAlienWorld.PrinceStepReady(this, base.IsPlayable);
		}
	}
}
