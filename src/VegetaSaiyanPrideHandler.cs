// VegetaSaiyanPrideHandler: Adds Saiyan Pride progress and resolves what it unlocks (VegetaGodPride.Gain).

using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using VegetaMod.VegetaCode.Cards;
using VegetaMod.VegetaCode.Presentation;

namespace VegetaMod.VegetaCode.Powers;

public static class VegetaSaiyanPrideHandler
{
	public static Task AddProgressAndResolve(PlayerChoiceContext choiceContext, Player owner, CardModel sourceCard, int progressToAdd)
	{
		return VegetaPrideAndMutation.PrideProgress(choiceContext, owner, sourceCard, progressToAdd);
	}
}
