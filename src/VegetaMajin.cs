// VegetaMajin: the card "Majin" (Uncommon Skill; 0 Energy, 3 Ki; target: Self).
// Text: Enter Majin. Gain 1 Strength and 1 Dexterity. Lasts 3 turns. Add {IfUpgraded:show:a Babidi's Influence+|a Babidi's
// Influence} to your Discard Pile. Mutually exclusive with other forms. Return this card to your Hand. On your 3rd cast in a row,
// add Energy Rings to your Hand.
// Upgrade: Dexterity +1.
// Played by VegetaMajinBabidi.PlayThenAddInfluence.

using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using VegetaMod.VegetaCode.Cards.Common;
using VegetaMod.VegetaCode.Cards.Token;
using System;
using System.Collections.ObjectModel;
using BaseLib.Utils;
using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using VegetaMod.VegetaCode.Characters;
using VegetaMod.VegetaCode.Compatibility;
using VegetaMod.VegetaCode.Ego;
using VegetaMod.VegetaCode.Helpers;
using VegetaMod.VegetaCode.Powers;
using VegetaMod.VegetaCode.Presentation;
using VegetaMod.VegetaCode.Forms;

namespace VegetaMod.VegetaCode.Cards.Uncommon;

public class VegetaMajin : VegetaCard, IVegetaResultPile
{
	public override int CanonicalStarCost => 3;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[] { new DynamicVar("Turns", 3m), new DynamicVar("Strength", 1m), new DynamicVar("Dexterity", 1m) };

	protected override IEnumerable<IHoverTip> ExtraHoverTips
	{
		get
		{
			VegetaBabidisInfluence vegetaBabidisInfluence = (VegetaBabidisInfluence)ModelDb.Card<VegetaBabidisInfluence>().ToMutable();
			if (base.IsUpgraded)
			{
				VegetaBetaCompat.UpgradeInternal(vegetaBabidisInfluence);
				vegetaBabidisInfluence.FinalizeUpgradeInternal();
			}
			IHoverTip hoverTip = HoverTipFactory.FromCard(vegetaBabidisInfluence);
			return new IHoverTip[2]
			{
				hoverTip,
				HoverTipFactory.FromCard<VegetaEnergyRings>()
			};
		}
	}

	public VegetaMajin()
		: base(0, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
	{
	}

	private Task OnPlayForm(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		return VegetaCardPlays.MajinForm(this, choiceContext, cardPlay);
	}

	protected override void OnUpgrade()
	{
		base.DynamicVars["Dexterity"].UpgradeValueBy(1m);
	}

	public PileType VegetaResultPile => PileType.Hand;   // the pile after a play

	protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		return VegetaMajinBabidi.PlayThenAddInfluence(OnPlayForm(choiceContext, cardPlay), this);
	}
}
