// VegetaFinalFlash: the card "Final Flash" (Rare Attack; 0 Energy; target: AllEnemies).
// Text: Deal 6 damage to ALL enemies for each Energy spent.
// Upgrade: PerX +2.
// Played by VegetaFinalFlashEnergy.FlashEnergyPlay.

using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace VegetaMod.VegetaCode.Cards.Rare;

public class VegetaFinalFlash : VegetaCard
{
	public override bool HasStarCostX => VegetaFinalFlashEnergy.No(this);

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[] { new DynamicVar("PerX", 6m) };

	protected override bool HasEnergyCostX => VegetaFinalFlashEnergy.Yes(this);

	public override int CanonicalStarCost => VegetaFinalFlashEnergy.ThreeKi(this);

	public VegetaFinalFlash()
		: base(0, CardType.Attack, CardRarity.Rare, TargetType.AllEnemies)
	{
	}

	protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		return VegetaFinalFlashEnergy.FlashEnergyPlay(this, choiceContext, cardPlay);
	}

	protected override void OnUpgrade()
	{
		DynamicVars["PerX"].UpgradeValueBy(2m);
	}
}
