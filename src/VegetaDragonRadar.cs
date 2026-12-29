// VegetaDragonRadar: the relic "Dragon Radar" (Rare).
// Text: After 7 combats, collect all 7 Dragon Balls: add an Upgraded Dragon Ball Wish: Immortality to your deck.

using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Saves.Runs;
using VegetaMod.VegetaCode.Cards;

namespace VegetaMod.VegetaCode.Relics;

public sealed class VegetaDragonRadar : VegetaRelic
{
	public override RelicRarity Rarity => RelicRarity.Rare;

	public override bool IsAllowedInShops => false;

	[SavedProperty(SerializationCondition.SaveIfNotTypeDefault)]
	public int VegetaRadarCombats
	{
		get { return _combats; }
		set
		{
			AssertMutable();
			_combats = value;
			if (IsUsedUp) { Status = RelicStatus.Disabled; }
		}
	}

	private int _combats;

	public override Task AfterCombatEnd(CombatRoom room)
	{
		return VegetaRadarCapsuleAndEvents.RadarCombatEnd(this, room);
	}

	public override int DisplayAmount
	{
		get
		{
			return VegetaRadarCapsuleAndEvents.RadarDisplay(this);
		}
	}

	public override bool ShowCounter
	{
		get
		{
			return VegetaRadarCapsuleAndEvents.RadarShowCounter(this);
		}
	}

	public override bool IsUsedUp
	{
		get
		{
			return VegetaRadarCapsuleAndEvents.RadarUsedUp(this);
		}
	}
}
