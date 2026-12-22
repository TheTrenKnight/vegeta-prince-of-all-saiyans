// VegetaUltraEgoKi: Ultra Ego / Destroyer Ki: gained when an enemy attack damages you (2 / 3), with the power flashing.

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using VegetaMod.VegetaCode.Cards;
using VegetaMod.VegetaCode.Patches;

namespace VegetaMod.VegetaCode.Powers;

public static class VegetaUltraEgoKi
{

	public static async Task OnDamageReceived(PowerModel form, PlayerChoiceContext choiceContext, Creature target, DamageResult result, ValueProp props, Creature dealer, int ki, bool retaliate)
	{
		Creature owner = form.Owner;
		if (owner != null && target == owner && owner.Player != null && dealer != null && dealer.Side != owner.Side && result != null && props.IsPoweredAttack() && CombatManager.Instance != null && CombatManager.Instance.IsInProgress)
		{
			Flash(form);
			await PlayerCmd.GainStars(ki, owner.Player);
			decimal lost = result.UnblockedDamage;
			if (retaliate && lost > 0m && dealer.IsAlive)
			{
				await CreatureCmd.Damage(choiceContext, dealer, lost, ValueProp.Unpowered | ValueProp.SkipHurtAnim, owner);
			}
		}
	}

	private static void Flash(PowerModel form)
	{
		VegetaPowerCode.FlashPower(form);
	}
}
