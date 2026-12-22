using BaseLib.Abstracts;
using Godot;

namespace VegetaMod.VegetaCode.Characters;

public class VegetaRelicPool : CustomRelicPoolModel
{
	public override string EnergyColorName => "vegeta";

	public override Color LabOutlineColor => Vegeta.Orange;
}
