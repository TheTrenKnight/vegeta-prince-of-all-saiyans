// VegetaSuperSaiyan4Power: the power "Super Saiyan 4".
// Text: Primal power: +8 Strength and +4 Dexterity. Cards in your hand that cost 2+ Energy cost 1 less (not X-cost). Blutz Wave
// Energy cards act upgraded. Pay 1 Ki each turn or the form ends. No Mastery.

using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using VegetaMod.VegetaCode.Cards;
using VegetaMod.VegetaCode.Forms;
using VegetaMod.VegetaCode.Patches;

namespace VegetaMod.VegetaCode.Powers;

public sealed class VegetaSuperSaiyan4Power : VegetaPower
{
	public override PowerInstanceType InstanceType => PowerInstanceType.Instanced;

	public override PowerType Type => PowerType.Buff;

	public override PowerStackType StackType => PowerStackType.Counter;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[] { new DynamicVar("Strength", 8m), new DynamicVar("Dexterity", 4m) };

	public override Task BeforeApplied(Creature target, decimal amount, Creature applier, CardModel cardSource)
	{
		return VegetaFormCode.Ss4Applied(this, target, amount, applier, cardSource);
	}

	public override Task AfterApplied(Creature applier, CardModel cardSource)
	{
		return VegetaSmallCode.Ss4Applied(this, applier, cardSource);
	}

	public override Task AfterRemoved(Creature oldOwner)
	{
		return VegetaFormCode.Ss4Removed(this, oldOwner);
	}

	public override bool TryModifyEnergyCostInCombat(CardModel card, decimal originalCost, out decimal modifiedCost)
	{
		return VegetaGodEnergy.Ss4Discount(this, card, originalCost, out modifiedCost);
	}

	public override Task AfterSideTurnStartLate(CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
	{
		return VegetaFormUpkeep.Ss4(this, side, participants, combatState);
	}
}
