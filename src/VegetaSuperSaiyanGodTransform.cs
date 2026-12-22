// VegetaSuperSaiyanGodTransform: the card "Super Saiyan God" (Ancient Skill; 0 Energy; target: Self).
// Text: Needs 3 / 5 / 7 Saiyan Pride. Step up one form, then return to your Hand. God: +1 max Energy; add God Ki and God Final
// Flash. Blue: Upgrade all your cards. Evolved: replaces Blue; Upgrade all your cards again.
// Played by VegetaCardMoves.GodTransform.

using System;
using VegetaMod.VegetaCode.Compatibility;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using VegetaMod.VegetaCode.Powers;

namespace VegetaMod.VegetaCode.Cards.Ancient;

public class VegetaSuperSaiyanGodTransform : VegetaCard, IVegetaResultPile
{
	public override bool CanBeGeneratedByModifiers => false;

	public override bool CanBeGeneratedInCombat => false;

	public override IEnumerable<CardKeyword> CanonicalKeywords => Array.Empty<CardKeyword>();

	protected override bool IsPlayable => VegetaCardMoves.NotAlreadyGod(this, base.IsPlayable);

	public VegetaSuperSaiyanGodTransform()
		: base(0, CardType.Skill, CardRarity.Ancient, TargetType.Self)
	{
	}

	protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		return VegetaCardMoves.GodTransform(this, choiceContext, cardPlay);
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
			return new IHoverTip[4]
			{
				HoverTipFactory.FromPower<VegetaSaiyanPridePower>(),
				HoverTipFactory.FromPower<VegetaSuperSaiyanGodPower>(),
				HoverTipFactory.FromPower<VegetaSuperSaiyanBluePower>(),
				HoverTipFactory.FromPower<VegetaSuperSaiyanBlueEvolvedPower>()
			};
		}
	}
}
