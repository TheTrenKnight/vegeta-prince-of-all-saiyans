// VegetaPowerThroughRage: the card "Power Through Rage" (Uncommon Skill; 1 Energy; target: Self).
// Text: Upgrade all cards in your Hand.
// Upgrade: gains Innate.
// Played by VegetaCardMoves.PowerThroughRage.

using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using System;
using System.Linq;
using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using VegetaMod.VegetaCode.Cards.Rare;
using VegetaMod.VegetaCode.Cards.Ancient;
using VegetaMod.VegetaCode.Cards.Basic;
using VegetaMod.VegetaCode.Cards.Common;
using VegetaMod.VegetaCode.Cards.Token;
using VegetaMod.VegetaCode.Helpers;

namespace VegetaMod.VegetaCode.Cards.Uncommon;

public class VegetaPowerThroughRage : VegetaCard
{
	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[0];

	public VegetaPowerThroughRage()
		: base(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
	{
	}

	protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		return VegetaCardMoves.PowerThroughRage(this, choiceContext, cardPlay);
	}

	protected override void OnUpgrade()
	{
		AddKeyword(CardKeyword.Innate);
	}
}
