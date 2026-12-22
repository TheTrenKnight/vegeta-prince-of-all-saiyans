// VegetaDragonBallWishImmortality: the card "Dragon Ball Wish: Immortality" (Rare Power; 3 Energy; target: Self).
// Text: At the start of each of your next 2 turns, gain 1 Intangible.
// Upgrade: Turns +1.
// Played by VegetaRadarCapsuleAndEvents.ImmortalityPlay.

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
using VegetaMod.VegetaCode.Helpers;
using VegetaMod.VegetaCode.Potions;
using VegetaMod.VegetaCode.Powers;
using VegetaMod.VegetaCode.Cards;
using VegetaMod.VegetaCode.Patches;

namespace VegetaMod.VegetaCode.Cards.Rare;

public class VegetaDragonBallWishImmortality : VegetaCard
{

	public override IEnumerable<CardKeyword> CanonicalKeywords => VegetaRadarCapsuleAndEvents.NoKeywords();

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[] { new DynamicVar("Turns", 2m) };

	public VegetaDragonBallWishImmortality()
		: base(3, CardType.Power, CardRarity.Rare, TargetType.Self)
	{
	}

	protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		return VegetaRadarCapsuleAndEvents.ImmortalityPlay(this, choiceContext, cardPlay);
	}

	protected override void OnUpgrade()
	{
		DynamicVars["Turns"].UpgradeValueBy(1m);
	}
}
