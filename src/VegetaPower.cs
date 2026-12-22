// VegetaPower: the power "?".

using BaseLib.Abstracts;
using VegetaMod.VegetaCode.Cards;
using VegetaMod.VegetaCode.Patches;

namespace VegetaMod.VegetaCode.Powers;

public abstract class VegetaPower : CustomPowerModel
{
	public override string CustomPackedIconPath => VegetaPowerCode.PowerIcon(this);

	public override string CustomBigIconPath => VegetaPowerCode.PowerBigIcon(this);

	public void FlashNow()
	{
		Flash();
	}
}
