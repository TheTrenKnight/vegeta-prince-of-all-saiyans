using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using VegetaMod.VegetaCode.Characters;
using VegetaMod.VegetaCode.Powers;
using VegetaMod.VegetaCode.Cards;
using VegetaMod.VegetaCode.Patches;

namespace VegetaMod.VegetaCode.Forms
{
	public static class VegetaSuperSaiyan4Turn
	{
		public static async Task Ss4Turn(PowerModel power, PlayerChoiceContext ctx, Player player)
		{
			Creature me = power.Owner;
			if (me != null && player != null && player == me.Player && player.PlayerCombatState != null)
			{
				((VegetaPower)(object)power).FlashNow();
				if (player.PlayerCombatState.Stars >= 1)
				{
					await PlayerCmd.LoseStars(1m, player);
					VegetaHookWorks.BlutzUpgradeAllIfSs4(player);
				}
				else
				{
					await PowerCmd.Remove<VegetaSuperSaiyan4Power>(me);
					VegetaFormVisuals.Refresh(me);
				}
			}
		}
	}
}
