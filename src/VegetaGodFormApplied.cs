using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models;
using VegetaMod.VegetaCode.Characters;
using VegetaMod.VegetaCode.Cards;

namespace VegetaMod.VegetaCode.Forms
{
	public static class VegetaGodFormApplied
	{
		public static async Task GodFormApplied(PowerModel power)
		{
			Creature owner = power.Owner;
			VegetaFormVisuals.Refresh(owner);
			await AddGodFinalFlash(owner);
		}

		public static Task AddGodFinalFlash(Creature creature)
		{
			return VegetaFormRetrieval.AddGodFinalFlash(creature);
		}
	}
}
