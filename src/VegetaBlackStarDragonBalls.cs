// VegetaBlackStarDragonBalls: the card "Black Star Dragon Balls" (Uncommon Skill; 1 Energy, 1 Ki; target: Self).
// Text: Implant a Black Star Dragon Ball: gain Overwhelming Evil equal to the number implanted. Gain 1 Strength. Returns to your
// Hand. Up to 7 per combat.
// Upgrade: Ki cost -1.
// Played by VegetaCardMoves.BlackStarDragonBalls.

using System.Collections.Generic;
using VegetaMod.VegetaCode.Compatibility;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using VegetaMod.VegetaCode.Powers;

namespace VegetaMod.VegetaCode.Cards.Uncommon;

public class VegetaBlackStarDragonBalls : VegetaCard, IVegetaResultPile
{
	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[0];

	public override int CanonicalStarCost => 1;

	public VegetaBlackStarDragonBalls()
		: base(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
	{
	}

	protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		return VegetaCardMoves.BlackStarDragonBalls(this, choiceContext, cardPlay);
	}

	protected override void OnUpgrade()
	{
		UpgradeStarCostBy(-1);
	}

	protected override bool IsPlayable
	{
		get
		{
			return VegetaCardsTamagamiRestorationInterrogation.BallsReady(this, base.IsPlayable);
		}
	}

	public PileType VegetaResultPile => PileType.Hand;   // the pile after a play

	protected override IEnumerable<IHoverTip> ExtraHoverTips
	{
		get
		{
			return new IHoverTip[2]
			{
				HoverTipFactory.FromPower<VegetaBlackStarDragonBallsPower>(),
				HoverTipFactory.FromPower<VegetaOverwhelmingEvilPower>()
			};
		}
	}
}
