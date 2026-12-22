using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.ValueProps;
using VegetaMod.VegetaCode.Cards;
using VegetaMod.VegetaCode.Characters;
using VegetaMod.VegetaCode.Extensions;
using VegetaMod.VegetaCode.Forms;
using VegetaMod.VegetaCode.Patches;

namespace VegetaMod.VegetaCode.Powers
{
	public sealed class VegetaGreatApePower : VegetaPower
	{
		[SpecialName]
		public override string CustomPackedIconPath
		{
			get
			{
				return "vegeta_great_ape_power.png".PowerImagePath();
			}
		}

		[SpecialName]
		public override string CustomBigIconPath
		{
			get
			{
				return "vegeta_great_ape_power.png".BigPowerImagePath();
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
				return (PowerStackType)2;
			}
		}

		[SpecialName]
		protected override IEnumerable<DynamicVar> CanonicalVars
		{
			get
			{
				return (IEnumerable<DynamicVar>)(object)new DynamicVar[3]
				{
					new DynamicVar("Strength", 2m),
					new DynamicVar("Block", 2m),
					new DynamicVar("Break", 15m)
				};
			}
		}

		public override async Task BeforeApplied(Creature target, decimal amount, Creature applier, CardModel cardSource)
		{
			await VegetaRunAndUiHooks.Str(target, 2m, target, cardSource, false);
		}

		public override Task AfterApplied(Creature applier, CardModel cardSource)
		{
			VegetaFormVisuals.Refresh(((PowerModel)this).Owner);
			VegetaMod.VegetaCode.Presentation.VegetaTailCut.Prepare();
			return Task.CompletedTask;
		}

		public override async Task AfterRemoved(Creature oldOwner)
		{
			await VegetaRunAndUiHooks.Str(oldOwner, -2m, oldOwner, null, false);
			VegetaFormVisuals.Refresh(oldOwner);
		}

		public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
		{
			if (player == ((PowerModel)this).Owner.Player)
			{
				if (HasOtherForm(((PowerModel)this).Owner))
				{
					await PowerCmd.Remove<VegetaGreatApePower>(((PowerModel)this).Owner);
					return;
				}
				this.Flash();
				await CreatureCmd.GainBlock(((PowerModel)this).Owner, 2m, (ValueProp)4, (CardPlay)null, false);
			}
		}

		public override Task AfterDamageReceived(PlayerChoiceContext choiceContext, Creature target, DamageResult result, ValueProp props, Creature dealer, CardModel cardSource)
		{
			return VegetaRingsCode.GreatApeBreak((PowerModel)(object)this, choiceContext, target, result, props, dealer, cardSource);
		}

		public override async Task AfterPowerAmountChanged(PlayerChoiceContext choiceContext, PowerModel power, decimal amount, Creature applier, CardModel cardSource)
		{
			if ((object)power != this && power != null && power.Owner == ((PowerModel)this).Owner && amount > 0m && IsForm(power))
			{
				await PowerCmd.Remove<VegetaGreatApePower>(((PowerModel)this).Owner);
			}
		}

		public override async Task AfterCombatEnd(CombatRoom room)
		{
			await PowerCmd.Remove<VegetaGreatApePower>(((PowerModel)this).Owner);
		}

		public static bool IsForm(PowerModel power)
		{
			if (power is VegetaSuperVegetaPower)
			{
				return true;
			}
			if (!(power is VegetaSuperSaiyanPower) && !(power is VegetaSuperSaiyanGodPower) && !(power is VegetaSuperSaiyanBluePower) && !(power is VegetaUltraEgoPower) && !(power is VegetaUltraEgoDestroyerPower) && !(power is VegetaMajinPower))
			{
				return power is VegetaSuperSaiyan4Power;
			}
			return true;
		}

		public static bool HasOtherForm(Creature creature)
		{
			if (VegetaTransformRules.IsSuperVegeta(creature))
			{
				return true;
			}
			if (!creature.HasPower<VegetaSuperSaiyanPower>() && !creature.HasPower<VegetaSuperSaiyanGodPower>() && !VegetaBlueEvolvedRules.BlueOrEvolved(creature) && !creature.HasPower<VegetaUltraEgoPower>() && !creature.HasPower<VegetaUltraEgoDestroyerPower>() && !creature.HasPower<VegetaMajinPower>())
			{
				return creature.HasPower<VegetaSuperSaiyan4Power>();
			}
			return true;
		}
	}
}
