// VegetaUltraEgoTriggerHelper: Clearing forms for Ultra Ego: remove all transformations, only the Ultra Ego forms, or the Saiyan
// forms when Ultra Ego starts.

using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using VegetaMod.VegetaCode.Cards;
using VegetaMod.VegetaCode.Presentation;

namespace VegetaMod.VegetaCode.Powers;

public static class VegetaUltraEgoTriggerHelper
{
	public static Task RemoveAllTransformPowers(Creature creature)
	{
		return VegetaFrames.RemoveAllTransformPowers(creature);
	}

	public static Task RemoveUltraEgoForms(Creature creature)
	{
		return VegetaFrames.RemoveUltraEgoForms(creature);
	}

	public static Task RemoveSaiyanTransformsForUltraEgo(Creature creature)
	{
		return VegetaFrames.RemoveSaiyanTransformsForUltraEgo(creature);
	}

}
