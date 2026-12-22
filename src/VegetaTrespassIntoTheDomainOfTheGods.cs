// VegetaTrespassIntoTheDomainOfTheGods: the card "Trespass into the Domain of the Gods!" (Rare Skill; 0 Energy; target: Self).
// Text: All teammates gain Plating equal to 10% of your current HP (rounded down). Gain 1 Energy.
// Upgrade: gains Innate.
// Played by VegetaCardPlays.Trespass.

using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using System;
using System.Linq;
using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using VegetaMod.VegetaCode.Cards.Ancient;
using VegetaMod.VegetaCode.Cards.Basic;
using VegetaMod.VegetaCode.Cards.Common;
using VegetaMod.VegetaCode.Cards.Token;
using VegetaMod.VegetaCode.Cards.Uncommon;
using VegetaMod.VegetaCode.Helpers;

namespace VegetaMod.VegetaCode.Cards.Rare;

public class VegetaTrespassIntoTheDomainOfTheGods : VegetaCard
{
	public override CardMultiplayerConstraint MultiplayerConstraint => CardMultiplayerConstraint.MultiplayerOnly;

	public override IEnumerable<CardKeyword> CanonicalKeywords => new CardKeyword[] { CardKeyword.Exhaust };

	protected override bool IsPlayable => VegetaCardRules.TeamUpReady(this, base.IsPlayable);

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[] { new EnergyVar(1) };

	public VegetaTrespassIntoTheDomainOfTheGods()
		: base(0, CardType.Skill, CardRarity.Rare, TargetType.Self)
	{
	}

	protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		return VegetaCardPlays.Trespass(this, choiceContext, cardPlay);
	}

	protected override void OnUpgrade()
	{
		AddKeyword(CardKeyword.Innate);
	}

	protected override IEnumerable<IHoverTip> ExtraHoverTips
	{
		get
		{
			return new IHoverTip[] { HoverTipFactory.FromPower<PlatingPower>() };
		}
	}
}
