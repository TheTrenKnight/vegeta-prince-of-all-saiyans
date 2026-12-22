// VegetaTheLegendarySuperSaiyan: the card "The Legendary Super Saiyan" (Ancient Skill; 0 Energy, 4 Ki; target: Self).
// Text: Needs 2 / 3 / 4 Saiyan Supremacy for stage 1 / 2 / 3. Awaken as the legendary Super Saiyan (up to stage 3). Move Charge Ki
// or Born a Prince from your Draw Pile to your Hand. Add End Transformation to your Hand if you do not have one. The first time you
// reach stage 2 each combat, add Energy Rings to your Hand. Return this card to your Hand.
// Upgrade: gains Retain.
// Played by VegetaCardPlays.LegendarySuperSaiyan.

using System.Collections.Generic;
using VegetaMod.VegetaCode.Compatibility;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using VegetaMod.VegetaCode.Cards.Token;

namespace VegetaMod.VegetaCode.Cards.Ancient;

public class VegetaTheLegendarySuperSaiyan : VegetaCard, IVegetaResultPile
{
	public override int CanonicalStarCost => 4;

	public override bool CanBeGeneratedInCombat => false;

	public override bool CanBeGeneratedByModifiers => false;

	public override IEnumerable<CardKeyword> CanonicalKeywords => new CardKeyword[0];

	protected override bool IsPlayable => VegetaCardRules.LegendaryReady(this, base.IsPlayable);

	public VegetaTheLegendarySuperSaiyan()
		: base(0, CardType.Skill, CardRarity.Ancient, TargetType.Self)
	{
	}

	protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		return VegetaCardPlays.LegendarySuperSaiyan(this, choiceContext, cardPlay);
	}

	protected override void OnUpgrade()
	{
		AddKeyword(CardKeyword.Retain);
	}

	public PileType VegetaResultPile => PileType.Hand;   // the pile after a play

	public override Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		if (cardPlay.Card == this && cardPlay.IsLastInSeries)
		{
			CardPile pile = base.Pile;
			if (pile != null && pile.Type == PileType.Play && base.Owner != null)
			{
				PlayerCombatState playerCombatState = base.Owner.PlayerCombatState;
				if (playerCombatState != null && playerCombatState.Hand.Cards.Count >= CardPile.MaxCardsInHand)
				{
					return CardPileCmd.Add(this, PileType.Draw, CardPilePosition.Top);
				}
			}
		}
		return base.AfterCardPlayed(choiceContext, cardPlay);
	}

	protected override IEnumerable<IHoverTip> ExtraHoverTips
	{
		get
		{
			return new IHoverTip[] { HoverTipFactory.FromCard<VegetaEnergyRings>() };
		}
	}
}
