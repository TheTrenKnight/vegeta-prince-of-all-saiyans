// VegetaSfxGate: Answers "is Vegeta in the current fight?" for the sound hooks.

using System;
using System.Collections.Generic;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Players;
using VegetaMod.VegetaCode.Cards;

namespace VegetaMod.VegetaCode.Patches;

public static class VegetaSfxGate
{
	public static bool VegetaInCombat()
	{
		try
		{
			CombatManager instance = CombatManager.Instance;
			if (instance == null)
			{
				return false;
			}
			CombatState combatState = VegetaRunAndUiHooks.CurrentCombat();
			if (combatState == null)
			{
				return false;
			}
			IReadOnlyList<Player> players = combatState.Players;
			if (players == null)
			{
				return false;
			}
			for (int i = 0; i < players.Count; i++)
			{
				Player player = players[i];
				if (player != null && player.Character != null && !(player.Character.Id == null))
				{
					string entry = player.Character.Id.Entry;
					if (entry != null && entry.IndexOf("VEGETAMOD-", StringComparison.OrdinalIgnoreCase) >= 0)
					{
						return true;
					}
				}
			}
		}
		catch (Exception __caught1) { VegetaMod.VegetaCode.Characters.VegetaLog.Caught(__caught1, "VegetaSfxGate");
		}
		return false;
	}
}
