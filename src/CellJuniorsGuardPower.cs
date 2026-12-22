// CellJuniorsGuardPower: the power "Cell Juniors' Guard".
// Text: While any Cell Jr. is alive, Cell won't attack and gains 2 Strength each turn. Once they're all gone, that Strength becomes
// Full Power Surge.

using System.Collections.Generic;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using VegetaMod.VegetaCode.Cards;
using VegetaMod.VegetaCode.Patches;

namespace VegetaMod.VegetaCode.Powers;

public sealed class CellJuniorsGuardPower : VegetaPower
{
	public override PowerType Type => PowerType.Buff;

	public override PowerStackType StackType => PowerStackType.Single;

}
