// VegetaComradeInBattle: the card "Comrade in Battle" (Rare Skill; 2 Energy; target: Self).
// Text: This turn, whenever a teammate plays an Attack, gain 1 Ki. For every 3 Ki you spend, all teammates gain 3 Block and you gain
// 1 Saiyan Pride.
// Upgrade: loses Exhaust.
// Played by VegetaCardPlays.ComradeInBattle.

using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using VegetaMod.VegetaCode.Powers;

namespace VegetaMod.VegetaCode.Cards.Rare;

public class VegetaComradeInBattle : VegetaCard
{
	public override CardMultiplayerConstraint MultiplayerConstraint => CardMultiplayerConstraint.MultiplayerOnly;

	public override IEnumerable<CardKeyword> CanonicalKeywords => new CardKeyword[] { CardKeyword.Exhaust };

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[] { new DynamicVar("KiPerAttack", 1m), new DynamicVar("BlockPerKi", 3m) };

	protected override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[] { HoverTipFactory.FromPower<VegetaComradeInBattlePower>() };

	protected override bool IsPlayable => VegetaCardRules.SideBySideReady(this, base.IsPlayable);

	public VegetaComradeInBattle()
		: base(2, CardType.Skill, CardRarity.Rare, TargetType.Self)
	{
	}

	protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		return VegetaCardPlays.ComradeInBattle(this, choiceContext, cardPlay);
	}

	protected override void OnUpgrade()
	{
		_ = Keywords;   // reads the keyword list once before changing it, as the old table step did
		RemoveKeyword(CardKeyword.Exhaust);
	}
}
