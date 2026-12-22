// VegetaMedicalMachine: the relic "Medical Machine" (Common).
// Text: Each time you enter a Rest Site, heal 6 HP.

using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Rooms;
using VegetaMod.VegetaCode.Cards;

namespace VegetaMod.VegetaCode.Relics;

public sealed class VegetaMedicalMachine : VegetaRelic
{
	public override RelicRarity Rarity => RelicRarity.Common;

	public override Task AfterRoomEntered(AbstractRoom room)
	{
		return VegetaRelicCode.MedicalMachine(this, room);
	}
}
