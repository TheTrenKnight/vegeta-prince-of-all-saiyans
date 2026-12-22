// VegetaBlutzWaveEnergyHandler: Blutz Wave Energy meter: Ego cards do not fill it (VegetaEgoCards.NoWaveFromEgoCards); everything
// else adds progress (VegetaStartup.BlutzProgress).

using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using VegetaMod.VegetaCode.Cards;
using VegetaMod.VegetaCode.Patches;

namespace VegetaMod.VegetaCode.Ego;

public static class VegetaBlutzWaveEnergyHandler
{

	public static Task AddMeterProgress(PlayerChoiceContext choiceContext, Player player, CardModel sourceCard, int progressToAdd)
	{
		return VegetaStartup.BlutzProgress(choiceContext, player, sourceCard, progressToAdd);
	}
}
