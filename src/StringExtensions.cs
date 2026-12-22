// StringExtensions: Where Vegeta's card, relic and potion pictures live (Vegeta/Images/...), as file-name helpers used by BaseLib.

using VegetaMod.VegetaCode.Cards;
using VegetaMod.VegetaCode.Patches;

namespace VegetaMod.VegetaCode.Extensions;

public static class StringExtensions
{
	public static string CardImagePath(this string path)
	{
		return VegetaBasics.CardImagePath(path);
	}

	public static string BigCardImagePath(this string path)
	{
		return VegetaBasics.BigCardImagePath(path);
	}

	public static string FramedBigCardImagePath(this string path)
	{
		return VegetaBasics.FramedBigCardImagePath(path);
	}

	public static string RelicImagePath(this string path)
	{
		return VegetaBasics.RelicImagePath(path);
	}

	public static string BigRelicImagePath(this string path)
	{
		return VegetaBasics.BigRelicImagePath(path);
	}

	public static string PotionImagePath(this string path)
	{
		return VegetaBasics.PotionImagePath(path);
	}

	public static string PowerImagePath(this string path)
	{
		return VegetaBasics.PowerImagePath(path);
	}

	public static string BigPowerImagePath(this string path)
	{
		return VegetaBasics.BigPowerImagePath(path);
	}
}
