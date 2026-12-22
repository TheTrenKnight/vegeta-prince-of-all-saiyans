// CellFullPowerSurgePower: the power "Full Power Surge".
// Text: Bonus Strength from the Cell Games. Cell loses 1 after each attack.

using System.Collections.Generic;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using VegetaMod.VegetaCode.Cards;

namespace VegetaMod.VegetaCode.Powers;

public sealed class CellFullPowerSurgePower : VegetaPower
{
	public override PowerType Type => PowerType.Buff;

	public override PowerStackType StackType => PowerStackType.Counter;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[] { new DynamicVar("StrengthLeft", 4m) };
}
