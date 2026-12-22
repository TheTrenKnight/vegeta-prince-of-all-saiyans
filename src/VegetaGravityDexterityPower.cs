// VegetaGravityDexterityPower: gravity's Dexterity on Vegeta in a fight, one number (Train's gains minus the level's loss), added to
// the Block of his cards like the game's Dexterity; nothing removes it.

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

public sealed class VegetaGravityDexterityPower : VegetaPower
{
	// its own picture once it is in the pack; the game's Dexterity icon until then (the shared fallback is the Strength icon)
	public override string CustomPackedIconPath
	{
		get
		{
			string own = VegetaPowerCode.PowerIcon(this);
			return own.Contains("strength_power") ? ImageHelper.GetImagePath("atlases/power_atlas.sprites/dexterity_power.tres") : own;
		}
	}

	public override string CustomBigIconPath
	{
		get
		{
			string own = VegetaPowerCode.PowerBigIcon(this);
			return own.Contains("strength_power") ? ImageHelper.GetImagePath("powers/dexterity_power.png") : own;
		}
	}

	public override PowerType Type => PowerType.Buff;

	public override PowerStackType StackType => PowerStackType.Counter;

	private int Net => IsMutable ? VegetaGravityRoom.NetDexterity(Owner) : 0;

	public override int DisplayAmount => Net;

	public override Color AmountLabelColor => Net < 0 ? _debuffAmountLabelColor : _normalAmountLabelColor;

	public override LocString Description => VegetaGravityStatText.For(this, Net, IsMutable ? VegetaGravityRoom.DexterityLossOf(Owner) : 0);

	// the same rule as the game's DexterityPower
	public override decimal ModifyBlockAdditive(Creature target, decimal block, ValueProp props, CardModel cardSource, CardPlay cardPlay)
	{
		if (cardSource != null)
		{
			if (cardSource.Owner.Creature != Owner) { return 0m; }
		}
		else if (Owner != target)
		{
			return 0m;
		}
		if (!props.IsPoweredCardOrMonsterMoveBlock()) { return 0m; }
		return Net;
	}
}
