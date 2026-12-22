// VegetaPowerOfEgoBonusPlatingPower: the power "Power of Ego Bonus Plating".
// Text: Tracks additional Plating granted by upgraded copies.

using MegaCrit.Sts2.Core.Entities.Powers;

namespace VegetaMod.VegetaCode.Powers;

public sealed class VegetaPowerOfEgoBonusPlatingPower : VegetaPower
{
	public override PowerInstanceType InstanceType => PowerInstanceType.None;

	public override PowerType Type => PowerType.Buff;

	public override PowerStackType StackType => PowerStackType.Counter;

	protected override bool IsVisibleInternal => false;
}
