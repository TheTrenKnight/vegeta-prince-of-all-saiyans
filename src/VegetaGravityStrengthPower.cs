// VegetaGravityStrengthPower / VegetaGravityDexterityPower: gravity's Strength and Dexterity on Vegeta in a fight.
// Why nothing can take them off or block them:
// - the number is not kept in the power at all. It is read from the Saiyan Scouter's saved counters each time it is needed
//   (VegetaGravityRoom.NetStrength / NetDexterity); the power itself always holds the plain amount 1;
// - the game calls a power a debuff when its own amount is below zero (PowerModel.GetTypeForAmount), and that is what a debuff
//   cleanse and Artifact look at. An amount of 1 on a buff is never a debuff, so neither touches these;
// - should all his powers be wiped (he falls and is revived in co-op), the Scouter puts them back the moment he is healed back up
//   (its AfterCurrentHpChanged; for anything else that takes them off, at the start of his next turn: VegetaGravityRoom.ShowLevel),
//   and the number is still right because it never left the Scouter.
// Ordinary Strength and Dexterity from cards, forms, relics and enemies are untouched and still go up and down as always, under the
// game's own icons beside these; the two simply add up. (That also keeps gravity's number out of the forms' own Strength
// bookkeeping.) Shown whenever the level takes that stat or Train has given some, also at exactly 0 (the loss trained away).
// Icons: Vegeta/Images/Powers/vegeta_gravity_strength_power.png and vegeta_gravity_dexterity_power.png (and Powers/Big/), found by
// the class name. Until those pictures are in the pack, the game's own Strength and Dexterity icons are shown instead.
// Text: powers.json, <id>.title / .description, .more / .less / .even for the three cases ({Change}, {Loss}, {Trained}), and
// .trained for a level that takes nothing ({Change} only).

using Godot;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using VegetaMod.VegetaCode.Gravity;
using VegetaMod.VegetaCode.Patches;

namespace VegetaMod.VegetaCode.Powers;

public sealed class VegetaGravityStrengthPower : VegetaPower
{
	public override PowerType Type => PowerType.Buff;

	public override PowerStackType StackType => PowerStackType.Counter;

	private int Net => IsMutable ? VegetaGravityRoom.NetStrength(Owner) : 0;

	public override int DisplayAmount => Net;

	public override Color AmountLabelColor => Net < 0 ? _debuffAmountLabelColor : _normalAmountLabelColor;

	public override LocString Description => VegetaGravityStatText.For(this, Net, IsMutable ? VegetaGravityRoom.StrengthLossOf(Owner) : 0);

	// the same rule as the game's StrengthPower
	public override decimal ModifyDamageAdditive(Creature target, decimal amount, ValueProp props, Creature dealer, CardModel cardSource, CardPlay cardPlay)
	{
		if (Owner != dealer || !props.IsPoweredAttack()) { return 0m; }
		return Net;
	}
}
