using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using VegetaMod.VegetaCode.Cards;
using VegetaMod.VegetaCode.Patches;

namespace VegetaMod.VegetaCode.Powers
{
	public sealed class VegetaTemporaryDexterityPower : VegetaPower
	{

		[SpecialName]
		public override string CustomPackedIconPath
		{
			get
			{
				return ImageHelper.GetImagePath("atlases/power_atlas.sprites/dexterity_power.tres");
			}
		}

		[SpecialName]
		public override string CustomBigIconPath
		{
			get
			{
				return ImageHelper.GetImagePath("powers/dexterity_power.png");
			}
		}

		[SpecialName]
		public override PowerType Type
		{
			get
			{
				return (PowerType)1;
			}
		}

		[SpecialName]
		public override PowerStackType StackType
		{
			get
			{
				return (PowerStackType)1;
			}
		}

		[SpecialName]
		protected override IEnumerable<DynamicVar> CanonicalVars
		{
			get
			{
				return (IEnumerable<DynamicVar>)(object)new DynamicVar[1]
				{
					new DynamicVar("Dexterity", 0m)
				};
			}
		}

		public override decimal ModifyBlockAdditive(Creature target, decimal block, ValueProp props, CardModel cardSource, CardPlay cardPlay)
		{
			return VegetaHookWorks.LingeringBlock((PowerModel)(object)this, target, block, props, cardSource, cardPlay);
		}

		public override Task BeforeApplied(Creature target, decimal amount, Creature applier, CardModel cardSource)
		{
			((PowerModel)this).DynamicVars["Dexterity"].BaseValue = amount;
			return Task.CompletedTask;
		}

		public override Task AfterApplied(Creature applier, CardModel cardSource)
		{
			((PowerModel)this).DynamicVars["Dexterity"].BaseValue = ((PowerModel)this).Amount;
			return base.AfterApplied(applier, cardSource);
		}

		public override Task AfterPowerAmountChanged(PlayerChoiceContext choiceContext, PowerModel power, decimal amount, Creature applier, CardModel cardSource)
		{
			((PowerModel)this).DynamicVars["Dexterity"].BaseValue = ((PowerModel)this).Amount;
			return base.AfterPowerAmountChanged(choiceContext, power, amount, applier, cardSource);   // same fix as AfterApplied
		}

		public override async Task AfterEnergyReset(Player player)
		{
			if (player == ((PowerModel)this).Owner.Player)
			{
				this.Flash();
				await PowerCmd.Remove((PowerModel)(object)this);
			}
		}
	}
}
