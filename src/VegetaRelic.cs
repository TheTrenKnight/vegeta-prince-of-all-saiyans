// VegetaRelic: Parent class of Vegeta's relics: icon, outline and big icon paths (VegetaRelicCode).

using BaseLib.Abstracts;
using BaseLib.Utils;
using VegetaMod.VegetaCode.Cards;
using VegetaMod.VegetaCode.Characters;

namespace VegetaMod.VegetaCode.Relics;

[Pool(typeof(VegetaRelicPool))]
public abstract class VegetaRelic : CustomRelicModel
{
	public override string PackedIconPath => VegetaRelicCode.RelicIcon(this);

	protected override string PackedIconOutlinePath => VegetaRelicCode.RelicOutline(this);

	protected override string BigIconPath => VegetaRelicCode.RelicBigIcon(this);

	// redraws the relic's counter
	internal void RedrawAmount()
	{
		InvokeDisplayAmountChanged();
	}
}
