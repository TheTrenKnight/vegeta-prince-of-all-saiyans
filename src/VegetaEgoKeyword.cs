// VegetaEgoKeyword: the Ego keyword, a keyword the mod adds to the game's list.
// BaseLib gives it its number when the game builds its model list (ModelDb.Init, before any card exists): a hash of "VegetaMod" +
// "EGO", moved on if taken, so it is the same on every machine with the same mods. Its text key is "VEGETAMOD-EGO"
// (card_keywords.json in the pack: VEGETAMOD-EGO.title / .description; the old "100.*" entries are kept). Card keywords are not part
// of the save, so old runs load.
// Position None: the mod draws the Ego line itself, as before.

using BaseLib.Patches.Content;
using MegaCrit.Sts2.Core.Entities.Cards;

namespace VegetaMod.VegetaCode.Ego;

public static class VegetaEgoKeyword
{
	[CustomEnum("EGO")]
	[KeywordProperties(AutoKeywordPosition.None)]
	public static CardKeyword Ego;
}
