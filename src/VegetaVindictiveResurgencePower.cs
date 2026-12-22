// VegetaVindictiveResurgencePower: the power "Vindictive Resurgence".
// Text: Extra max Energy for the rest of this combat.

using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using VegetaMod.VegetaCode.Cards;
using VegetaMod.VegetaCode.Patches;

namespace VegetaMod.VegetaCode.Powers;

public sealed class VegetaVindictiveResurgencePower : VegetaPower
{
	public override PowerType Type => PowerType.Buff;

	public override PowerStackType StackType => PowerStackType.Counter;

	public override decimal ModifyMaxEnergy(Player player, decimal amount)
	{
		return VegetaSmallCode.EnergyCap(this, player, amount);
	}
}
