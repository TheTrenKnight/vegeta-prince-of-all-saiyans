// VegetaDragonBallWishPower: the card "Dragon Ball Wish: Power" (Rare Skill; 1 Energy; target: Self).
// Text: Gain {StrengthTemp} temporary Strength until the end of your turn. Lose {HpLoss:diff()} HP.
// Upgrade: HpLoss -5.
// Played by VegetaCardMoves.DragonBallWishPower.

using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using VegetaMod.VegetaCode.Powers;

namespace VegetaMod.VegetaCode.Cards.Rare;

public class VegetaDragonBallWishPower : VegetaCard
{

	protected override IEnumerable<IHoverTip> ExtraHoverTips => new List<IHoverTip> { HoverTipFactory.FromPower<VegetaSurgingStrengthPower>() };

	public VegetaDragonBallWishPower()
		: base(1, CardType.Skill, CardRarity.Rare, TargetType.Self)
	{
	}

	protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		return VegetaCardMoves.DragonBallWishPower(this, choiceContext, cardPlay);
	}

	protected override void OnUpgrade()
	{
		DynamicVars["HpLoss"].UpgradeValueBy(-5m);
	}

	protected override IEnumerable<DynamicVar> CanonicalVars
	{
		get
		{
			return VegetaCardsSparringPrinceWish.WishVars(this);
		}
	}

	public override IEnumerable<CardKeyword> CanonicalKeywords
	{
		get
		{
			return new CardKeyword[] { CardKeyword.Exhaust };
		}
	}
}
