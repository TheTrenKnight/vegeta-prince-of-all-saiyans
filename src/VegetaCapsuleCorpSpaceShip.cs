// VegetaCapsuleCorpSpaceShip: the relic "Capsule Corp Space Ship" (Common).
// Text: When you enter a Rest Site, gain 1 extra Energy on your first turn of the next combat.

using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Saves.Runs;
using VegetaMod.VegetaCode.Cards;

namespace VegetaMod.VegetaCode.Relics;

public sealed class VegetaCapsuleCorpSpaceShip : VegetaRelic
{
	public override RelicRarity Rarity => RelicRarity.Common;

	[SavedProperty(SerializationCondition.SaveIfNotTypeDefault)]
	public bool VegetaCapsuleEnergy
	{ get; set; }

	public override Task AfterRoomEntered(AbstractRoom room)
	{
		return VegetaRadarCapsuleAndEvents.CapsuleRoom(this, room);
	}

	public override Task AfterEnergyReset(Player player)
	{
		return VegetaRadarCapsuleAndEvents.CapsuleEnergy(this, player);
	}
}
