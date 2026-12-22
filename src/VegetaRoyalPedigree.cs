// VegetaRoyalPedigree: the relic "Royal Pedigree" (Ancient), a kind of VegetaSaiyanScouter.
// Text: Gain 3 extra Ki at the start of your first turn each combat. Whenever you play a Strike or take damage from an enemy, gain 2
// Ki. Max Energy +1. End of combat: if your HP is below 60%, gain 3 Max HP.

using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using VegetaMod.VegetaCode.Cards;
using VegetaMod.VegetaCode.Patches;

namespace VegetaMod.VegetaCode.Relics;

public sealed class VegetaRoyalPedigree : VegetaSaiyanScouter
{
	public override RelicRarity Rarity => RelicRarity.Ancient;

	public override decimal OpeningCombatKiBonus => 3m;

	public override decimal KiOnEnemyDamage => 2m;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[] { new EnergyVar(1) };

	public override decimal ModifyMaxEnergy(Player player, decimal amount)
	{
		return VegetaSmallCode.PedigreeEnergy(this, player, amount);
	}

	public override Task AfterObtained()
	{
		return VegetaRelicCode.PedigreeObtained(this);
	}

	public override Task AfterCardPlayed(PlayerChoiceContext context, CardPlay cardPlay)
	{
		return VegetaRelicCode.PedigreeCardPlayed(base.AfterCardPlayed(context, cardPlay), this, cardPlay);
	}
}
