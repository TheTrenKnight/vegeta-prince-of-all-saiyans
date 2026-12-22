// VegetaSenzuBeanBag: The Senzu Bean Bag potion: adds a Senzu Bean card to your hand in combat.

using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Potions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using VegetaMod.VegetaCode.Cards;
using VegetaMod.VegetaCode.Patches;

namespace VegetaMod.VegetaCode.Potions;

public sealed class VegetaSenzuBeanBag : VegetaPotion
{
	public override PotionRarity Rarity => PotionRarity.Rare;

	public override PotionUsage Usage => PotionUsage.CombatOnly;

	public override TargetType TargetType => TargetType.Self;

	protected override Task OnUse(PlayerChoiceContext choiceContext, Creature target)
	{
		return VegetaBasics.SenzuBag(this, choiceContext, target);
	}
}
