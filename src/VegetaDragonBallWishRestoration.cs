// VegetaDragonBallWishRestoration: the card "Dragon Ball Wish: Restoration" (Uncommon Skill; 0 Energy; target: Self).
// Text: Heal 5 HP for each Energy spent. If a teammate is dead, you may revive them with 25% of their Max HP instead.
// Upgrade: loses Ethereal.
// Played by VegetaCardMoves.DragonBallWishRestoration.

using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using System;
using System.Linq;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Rewards;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.ValueProps;
using VegetaMod.VegetaCode.Cards.Common;
using VegetaMod.VegetaCode.Cards.Rare;
using VegetaMod.VegetaCode.Cards.Token;
using VegetaMod.VegetaCode.Helpers;
using VegetaMod.VegetaCode.Powers;
using VegetaMod.VegetaCode.Presentation;

namespace VegetaMod.VegetaCode.Cards.Uncommon;

public class VegetaDragonBallWishRestoration : VegetaCard
{
	public override IEnumerable<CardKeyword> CanonicalKeywords => VegetaCardsTamagamiRestorationInterrogation.RestorationKeywords(this);

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[] { new DynamicVar("HealPerEnergy", 5m), new DynamicVar("RevivePercent", 25m) };

	public VegetaDragonBallWishRestoration()
		: base(0, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
	{
	}

	protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		return VegetaCardMoves.DragonBallWishRestoration(this, choiceContext, cardPlay);
	}

	protected override void OnUpgrade()
	{
		RemoveKeyword(CardKeyword.Ethereal);
	}

	protected override bool HasEnergyCostX
	{
		get
		{
			return true;
		}
	}
}
