// VegetaTamagamiNumberTwo: the card "Tamagami Number Two" (Uncommon Attack; 1 Energy; target: AnyEnemy).
// Text: Deal {Damage:diff()} damage. If Fatal, heal HP equal to half the damage dealt.
// Upgrade: energy cost -1.
// Played by VegetaCardMoves.TamagamiNumberTwo.

using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace VegetaMod.VegetaCode.Cards.Uncommon;

public class VegetaTamagamiNumberTwo : VegetaCard
{
	public override IEnumerable<CardKeyword> CanonicalKeywords => new CardKeyword[] { CardKeyword.Exhaust };

	protected override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[] { HoverTipFactory.Static(StaticHoverTip.Fatal) };

	public VegetaTamagamiNumberTwo()
		: base(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
	{
	}

	protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		return VegetaCardMoves.TamagamiNumberTwo(this, choiceContext, cardPlay);
	}

	protected override void OnUpgrade()
	{
		EnergyCost.UpgradeBy(-1);
	}

	protected override IEnumerable<DynamicVar> CanonicalVars
	{
		get
		{
			return VegetaCardsTamagamiRestorationInterrogation.TamagamiVars(this);
		}
	}
}
