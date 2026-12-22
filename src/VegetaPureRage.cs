// VegetaPureRage: the card "Pure Rage" (Rare Power; 2 Energy; target: Self).
// Text: At the start of each turn, gain {Stars:diff()} Ki.
// Upgrade: Stars +2.
// Played by VegetaCardMoves.PureRage.

using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using VegetaMod.VegetaCode.Powers;

namespace VegetaMod.VegetaCode.Cards.Rare;

public class VegetaPureRage : VegetaCard
{
	protected override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[] { HoverTipFactory.FromPower<VegetaPureRagePower>() };

	public VegetaPureRage()
		: base(2, CardType.Power, CardRarity.Rare, TargetType.Self)
	{
	}

	protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		return VegetaCardMoves.PureRage(this, choiceContext, cardPlay);
	}

	protected override IEnumerable<DynamicVar> CanonicalVars
	{
		get
		{
			return VegetaCardsHumblingZenkaiForm.FormVars(this);
		}
	}

	protected override void OnUpgrade()
	{
		DynamicVars["Stars"].UpgradeValueBy(2m);
	}
}
