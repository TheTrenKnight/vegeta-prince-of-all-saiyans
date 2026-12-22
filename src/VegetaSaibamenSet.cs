// VegetaSaibamenSet: the relic "Saibamen Set" (Event).
// Text: On pickup, add an Upgraded Saibamen Games to your deck.

using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Relics;
using VegetaMod.VegetaCode.Cards;
using VegetaMod.VegetaCode.Presentation;

namespace VegetaMod.VegetaCode.Relics;

public sealed class VegetaSaibamenSet : VegetaRelic
{
	public override RelicRarity Rarity => RelicRarity.Event;

	public override bool IsAllowedInShops => false;

	public override Task AfterObtained()
	{
		return VegetaPoseEventAndVfxFixes.SaibamenObtained(this);
	}
}
