// VegetaMeVegeta: the card "Me Vegeta!" (Rare Power; 2 Energy, 1 Ki; target: Self).
// Text: At the start of each turn, draw 1 extra card. It costs 1 less Energy this turn.
// Upgrade: energy cost -1, gains Innate.
// Played by VegetaCardMoves.MeVegeta.

using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using System;
using System.Linq;
using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Enchantments;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using VegetaMod.VegetaCode.Characters;
using VegetaMod.VegetaCode.Compatibility;
using VegetaMod.VegetaCode.Helpers;
using VegetaMod.VegetaCode.Powers;

namespace VegetaMod.VegetaCode.Cards.Rare;

public class VegetaMeVegeta : VegetaCard
{
	public override int CanonicalStarCost => 1;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[] { new PowerVar<VegetaMeVegetaPower>(1m) };

	protected override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[] { HoverTipFactory.FromPower<VegetaMeVegetaPower>() };

	public VegetaMeVegeta()
		: base(2, CardType.Power, CardRarity.Rare, TargetType.Self)
	{
	}

	protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		return VegetaCardMoves.MeVegeta(this, choiceContext, cardPlay);
	}

	protected override void OnUpgrade()
	{
		EnergyCost.UpgradeBy(-1);
		AddKeyword(CardKeyword.Innate);
	}
}
