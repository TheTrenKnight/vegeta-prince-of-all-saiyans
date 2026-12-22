// VegetaAttackBall: the relic "Attack Ball" (Uncommon).
// Text: The first time you play an Attack each combat, draw 2 cards.

using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Rooms;
using VegetaMod.VegetaCode.Cards;
using VegetaMod.VegetaCode.Patches;

namespace VegetaMod.VegetaCode.Relics;

public sealed class VegetaAttackBall : VegetaRelic
{
	public bool _triggeredThisCombat;

	public override RelicRarity Rarity => RelicRarity.Uncommon;

	public override Task AfterRoomEntered(AbstractRoom room)
	{
		return VegetaSmallCode.AttackBallRoom(this, room);
	}

	public override Task AfterCombatEnd(CombatRoom room)
	{
		_triggeredThisCombat = false;
		base.Status = RelicStatus.Normal;
		return Task.CompletedTask;
	}

	public override Task AfterCardPlayed(PlayerChoiceContext context, CardPlay cardPlay)
	{
		return VegetaRelicCode.AttackBall(this, context, cardPlay);
	}
}
