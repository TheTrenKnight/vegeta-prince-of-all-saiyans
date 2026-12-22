// VegetaGodKi: the card "God Ki" (Token Skill; 2 Energy; target: Self).
// Text: Gain 5 Ego. Gain 1 Saiyan Pride.
// Upgrade: energy cost -1, Ego +5.
// Played by VegetaGodKiAndEvolvedCards.GodKiPlay.

using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using System.Linq;
using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using VegetaMod.VegetaCode.Characters;
using VegetaMod.VegetaCode.Helpers;
using VegetaMod.VegetaCode.Powers;
using VegetaMod.VegetaCode.Forms;

namespace VegetaMod.VegetaCode.Cards.Token;

public class VegetaGodKi : VegetaCard
{
	public override bool CanBeGeneratedInCombat => false;

	public override bool CanBeGeneratedByModifiers => false;

	protected override bool IsPlayable => VegetaCardRules.GodKiReady(this, base.IsPlayable);

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[] { new DynamicVar("Ego", 5m) };

	public VegetaGodKi()
		: base(2, CardType.Skill, CardRarity.Token, TargetType.Self)
	{
	}

	public static void UpgradeAllInstancesInCombat(Player player)
	{
		VegetaCardRules.UpgradeGodKiCopies(player);
	}

	protected override void OnUpgrade()
	{
		EnergyCost.UpgradeBy(-1);
		DynamicVars["Ego"].UpgradeValueBy(5m);
	}

	protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		return VegetaGodKiAndEvolvedCards.GodKiPlay(this, choiceContext, cardPlay);
	}
}
