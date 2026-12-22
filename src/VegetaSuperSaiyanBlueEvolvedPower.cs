using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using VegetaMod.VegetaCode.Cards;
using VegetaMod.VegetaCode.Characters;
using VegetaMod.VegetaCode.Forms;

namespace VegetaMod.VegetaCode.Powers
{
	public sealed class VegetaSuperSaiyanBlueEvolvedPower : VegetaPower
	{
		private const string EvolvedIcon = "vegeta_super_saiyan_blue_evolved_power.png";

		[SpecialName]
		public override string CustomPackedIconPath
		{
			get
			{
				return VegetaGodPride.EvolvedIcon((PowerModel)(object)this);
			}
		}

		[SpecialName]
		public override string CustomBigIconPath
		{
			get
			{
				return VegetaGodPride.EvolvedBigIcon((PowerModel)(object)this);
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
				return VegetaGodPride.EvolvedVars((PowerModel)(object)this);
			}
		}

		public override Task BeforeApplied(Creature target, decimal amount, Creature applier, CardModel cardSource)
		{
			return VegetaGodPride.EvolvedApplied((PowerModel)(object)this, target, amount, applier, cardSource);
		}

		public override Task AfterApplied(Creature applier, CardModel cardSource)
		{
			VegetaFormVisuals.Refresh(((PowerModel)this).Owner);
			return Task.CompletedTask;
		}

		public override Task AfterRemoved(Creature oldOwner)
		{
			return VegetaGodPride.EvolvedRemoved((PowerModel)(object)this, oldOwner);
		}

		public override async Task AfterPowerAmountChanged(PlayerChoiceContext choiceContext, PowerModel power, decimal amount, Creature applier, CardModel cardSource)
		{
			if ((object)power != this && power != null && power.Owner == ((PowerModel)this).Owner && !(amount <= 0m) && !(power is VegetaSuperSaiyanBluePower) && (VegetaGreatApePower.IsForm(power) || power is VegetaGreatApePower))
			{
				await PowerCmd.Remove<VegetaSuperSaiyanBlueEvolvedPower>(((PowerModel)this).Owner);
			}
		}

		public override async Task AfterCombatEnd(CombatRoom room)
		{
			await PowerCmd.Remove<VegetaSuperSaiyanBlueEvolvedPower>(((PowerModel)this).Owner);
		}

		public static bool IsEvolved(Creature creature)
		{
			return VegetaBlueEvolvedRules.IsEvolved(creature);
		}

		public override decimal ModifyMaxEnergy(Player player, decimal amount)
		{
			return VegetaGodEnergy.GodMaxEnergy((PowerModel)(object)this, player, amount);
		}

		public override Task AfterSideTurnStartLate(CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
		{
			return VegetaFormUpkeep.Evolved((PowerModel)(object)this, side, participants, combatState);
		}
	}
}
