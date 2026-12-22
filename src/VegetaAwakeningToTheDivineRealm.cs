// VegetaAwakeningToTheDivineRealm: the card "Awakening to the Divine Realm" (Rare Skill; 3 Energy; target: Self).
// Text: Gain 2 Saiyan Pride.
// Upgrade: energy cost -1.
// Played by VegetaFormPlays.Awakening.

using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using VegetaMod.VegetaCode.Powers;

namespace VegetaMod.VegetaCode.Cards.Rare;

public class VegetaAwakeningToTheDivineRealm : VegetaCard
{

	protected override IEnumerable<DynamicVar> CanonicalVars => Array.Empty<DynamicVar>();

	protected override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[] { HoverTipFactory.FromPower<VegetaSaiyanPridePower>() };

	public VegetaAwakeningToTheDivineRealm()
		: base(3, CardType.Skill, CardRarity.Rare, TargetType.Self)
	{
	}

	protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		return VegetaFormPlays.Awakening(this, choiceContext, cardPlay);
	}

	protected override void OnUpgrade()
	{
		EnergyCost.UpgradeBy(-1);
	}

	public override IEnumerable<CardKeyword> CanonicalKeywords
	{
		get
		{
			return new CardKeyword[] { CardKeyword.Exhaust };
		}
	}
}
