using BaseLib.Abstracts;
using Godot;
using MegaCrit.Sts2.Core.Helpers;

namespace VegetaMod.VegetaCode.Characters;

public class VegetaCardPool : CustomCardPoolModel
{
	public override string Title => "Vegeta";

	public override string BigEnergyIconPath => ImageHelper.GetImagePath("packed/sprite_fonts/vegeta_energy_icon.png");

	public override string TextEnergyIconPath => ImageHelper.GetImagePath("packed/sprite_fonts/vegeta_energy_icon.png");

	public override float H => 0.135f;

	public override float S => 0.85f;

	public override float V => 1f;

	public override Color DeckEntryCardColor => new Color("E8B64A");

	public override Color EnergyOutlineColor => new Color("7A4F12");

	public override bool IsColorless => false;
}
