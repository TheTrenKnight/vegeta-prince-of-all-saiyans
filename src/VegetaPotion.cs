// VegetaPotion: Parent class of Vegeta's potions: picture and outline paths with fall-backs.

using BaseLib.Abstracts;
using BaseLib.Utils;
using MegaCrit.Sts2.Core.Helpers;
using VegetaMod.VegetaCode.Cards;
using VegetaMod.VegetaCode.Characters;
using VegetaMod.VegetaCode.Patches;

namespace VegetaMod.VegetaCode.Potions;

[Pool(typeof(VegetaPotionPool))]
public abstract class VegetaPotion : CustomPotionModel
{
	public static readonly string FallbackImage = ImageHelper.GetImagePath("atlases/potion_atlas.sprites/blood_potion.tres");

	public static readonly string FallbackOutline = ImageHelper.GetImagePath("atlases/potion_outline_atlas.sprites/blood_potion.tres");

	public override string CustomPackedImagePath => VegetaSmallCode.PotionImage(this);

	public override string CustomPackedOutlinePath => VegetaSmallCode.PotionOutline(this);
}
