// VegetaKiBlast: the card "Ki Blast" (Common Attack; 0 Energy, 1 Ki; target: AnyEnemy).
// Text: Deal 5 damage.
// Upgrade: Damage +2.
// Played by VegetaCardPlays.KiBlast.

using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using VegetaMod.VegetaCode.Presentation;
using BaseLib.Utils;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using VegetaMod.VegetaCode.Helpers;

namespace VegetaMod.VegetaCode.Cards.Common;

public class VegetaKiBlast : VegetaCard
{
	public override int CanonicalStarCost => 1;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[] { new DamageVar(5m, ValueProp.Move) };

	protected override bool ShouldGlowGoldInternal => VegetaCardsOutingExtenderKiBlast.NoGlow(this);

	public override IEnumerable<CardKeyword> CanonicalKeywords => VegetaCardsOutingExtenderKiBlast.KiBlastKeywords(this);

	public VegetaKiBlast()
		: base(0, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
	{
	}

	protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		return VegetaCardPlays.KiBlast(this, choiceContext, cardPlay);
	}

	protected override void OnUpgrade()
	{
		DynamicVars.Damage.UpgradeValueBy(2m);
	}
}
