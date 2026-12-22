// VegetaFamilyOuting: the card "Family Outing" (Rare Power; 2 Energy, 2 Ki; target: Self).
// Text: Gain 1 Buffer.
// Upgrade: gains Retain.
// Played by VegetaCardPlays.FamilyOuting.

using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using BaseLib.Utils;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using VegetaMod.VegetaCode.Helpers;

namespace VegetaMod.VegetaCode.Cards.Rare;

public class VegetaFamilyOuting : VegetaCard
{
	public override int CanonicalStarCost => 2;

	public override IEnumerable<CardKeyword> CanonicalKeywords => VegetaCardPlays.FamilyOutingKeywords(this);

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[] { new PowerVar<BufferPower>(1m) };

	protected override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[] { HoverTipFactory.FromPower<BufferPower>() };

	public VegetaFamilyOuting()
		: base(2, CardType.Power, CardRarity.Rare, TargetType.Self)
	{
	}

	protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		return VegetaCardPlays.FamilyOuting(this, choiceContext, cardPlay);
	}

	protected override void OnUpgrade()
	{
		AddKeyword(CardKeyword.Retain);
	}
}
