// VegetaMod.VegetaCode.Characters.VegetaCoopColorlessCardPool: the grey pool of Vegeta's co-op cards.

using BaseLib.Abstracts;
using Godot;
using MegaCrit.Sts2.Core.Helpers;

namespace VegetaMod.VegetaCode.Characters;

public class VegetaCoopColorlessCardPool : CustomCardPoolModel
{
	public override string Title => "Vegeta Coop";

	public override string BigEnergyIconPath => ImageHelper.GetImagePath("packed/sprite_fonts/colorless_energy_icon.png");

	public override string TextEnergyIconPath => ImageHelper.GetImagePath("packed/sprite_fonts/colorless_energy_icon.png");

	public override float H => 0f;

	public override float S => 0f;

	public override float V => 0.75f;

	public override Color DeckEntryCardColor => new Color("b0b0b0");

	public override Color EnergyOutlineColor => new Color("6a6a6a");

	public override bool IsColorless => true;
}
