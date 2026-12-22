// VegetaSaibamenGames: the card "Saibamen Games" (Uncommon Skill; 0 Energy, -1 Ki; target: Self).
// Text: Draw 2 cards.
// Upgrade: Cards +1.
// Played by VegetaRadarCapsuleAndEvents.SaibamenPlay.

using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using VegetaMod.VegetaCode.Relics;
using System;
using System.Linq;
using System.Reflection;
using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rewards;
using MegaCrit.Sts2.Core.Rooms;
using VegetaMod.VegetaCode.Cards.Rare;
using VegetaMod.VegetaCode.Helpers;
using VegetaMod.VegetaCode.Potions;
using VegetaMod.VegetaCode.Powers;
using VegetaMod.VegetaCode.Cards;
using VegetaMod.VegetaCode.Patches;

namespace VegetaMod.VegetaCode.Cards.Uncommon;

public class VegetaSaibamenGames : VegetaCard
{
	public override int CanonicalStarCost => -1;

	public override IEnumerable<CardKeyword> CanonicalKeywords => new CardKeyword[] { CardKeyword.Exhaust };

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[] { new DynamicVar("Cards", 2m) };

	public VegetaSaibamenGames()
		: base(0, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
	{
	}

	protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		return VegetaRadarCapsuleAndEvents.SaibamenPlay(this, choiceContext, cardPlay);
	}

	protected override void OnUpgrade()
	{
		DynamicVars["Cards"].UpgradeValueBy(1m);
	}
}
