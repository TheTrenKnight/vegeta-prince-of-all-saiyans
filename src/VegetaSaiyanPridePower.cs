// VegetaSaiyanPridePower: the power "Saiyan Pride".
// Text: Unlocks the God forms and is kept, not spent: Super Saiyan God needs 3 Saiyan Pride, Blue 5, Blue Evolved 7. Having 1 Saiyan
// Pride more than your form needs (Mastery) to pay 1 less Ki each turn. At 3, 5 and 7 Saiyan Pride, Super Saiyan God returns to your
// hand (or is added).

using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using VegetaMod.VegetaCode.Cards;
using VegetaMod.VegetaCode.Forms;
using VegetaMod.VegetaCode.Patches;

namespace VegetaMod.VegetaCode.Powers;

public sealed class VegetaSaiyanPridePower : VegetaPower
{
	public override PowerInstanceType InstanceType => PowerInstanceType.None;

	public override PowerType Type => PowerType.Buff;

	public override PowerStackType StackType => PowerStackType.Counter;

	public int Progress => VegetaGodPride.Progress(this);

	public override int DisplayAmount => Progress;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[] { new DynamicVar("Progress", 0m) };

	public override Task AfterApplied(Creature applier, CardModel cardSource)
	{
		return VegetaSmallCode.PrideApplied(this, applier, cardSource);
	}

	public override Task AfterRemoved(Creature oldOwner)
	{
		return Task.CompletedTask;
	}
}
