// VegetaPowerCmd: Apply a power without a player choice context (a throwing one is passed): thin wrappers over the game's
// PowerCmd.Apply.

using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;

namespace VegetaMod.VegetaCode.Helpers;

public static class VegetaPowerCmd
{
	private static PlayerChoiceContext NoChoiceContext()
	{
		return new ThrowingPlayerChoiceContext();
	}

	public static Task Apply<T>(Creature target, decimal amount, Creature applier, CardModel cardSource, bool silent = false) where T : PowerModel, new()
	{
		return PowerCmd.Apply<T>(NoChoiceContext(), target, amount, applier, cardSource, silent);
	}

	public static Task Apply<T>(IEnumerable<Creature> targets, decimal amount, Creature applier, CardModel cardSource, bool silent = false) where T : PowerModel, new()
	{
		return PowerCmd.Apply<T>(NoChoiceContext(), targets, amount, applier, cardSource, silent);
	}

	public static Task Apply(PowerModel power, Creature target, decimal amount, Creature applier, CardModel cardSource, bool silent = false)
	{
		return PowerCmd.Apply(NoChoiceContext(), power, target, amount, applier, cardSource, silent);
	}

	public static Task Apply<T>(PlayerChoiceContext choiceContext, Creature target, decimal amount, Creature applier, CardModel cardSource, bool silent = false) where T : PowerModel, new()
	{
		return PowerCmd.Apply<T>(choiceContext, target, amount, applier, cardSource, silent);
	}

	public static Task Apply<T>(PlayerChoiceContext choiceContext, IEnumerable<Creature> targets, decimal amount, Creature applier, CardModel cardSource, bool silent = false) where T : PowerModel, new()
	{
		return PowerCmd.Apply<T>(choiceContext, targets, amount, applier, cardSource, silent);
	}

	public static Task Apply(PlayerChoiceContext choiceContext, PowerModel power, Creature target, decimal amount, Creature applier, CardModel cardSource, bool silent = false)
	{
		return PowerCmd.Apply(choiceContext, power, target, amount, applier, cardSource, silent);
	}
}
