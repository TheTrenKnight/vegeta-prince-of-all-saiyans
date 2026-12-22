// VegetaBerserkRampagePower: the power "Berserk Rampage".
// Text: Your next Attack is played 1 extra time per stack.

using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using VegetaMod.VegetaCode.Cards;
using VegetaMod.VegetaCode.Patches;

namespace VegetaMod.VegetaCode.Powers;

public sealed class VegetaBerserkRampagePower : VegetaPower
{
	public override PowerType Type => PowerType.Buff;

	public override PowerStackType StackType => PowerStackType.Counter;

	public override int ModifyCardPlayCount(CardModel card, Creature target, int playCount)
	{
		return VegetaSmallCode.DoubleNextAttack(this, card, target, playCount);
	}

	public override Task AfterModifyingCardPlayCount(CardModel card)
	{
		return VegetaPowerCode.UsedUp(this, card);
	}

	public override Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
	{
		return VegetaPowerCode.GoneAtMyTurnEnd(this, choiceContext, side, participants);
	}
}
