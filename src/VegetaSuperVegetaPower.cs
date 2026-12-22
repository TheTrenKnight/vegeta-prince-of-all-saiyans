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
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Rooms;
using VegetaMod.VegetaCode.Cards;
using VegetaMod.VegetaCode.Characters;
using VegetaMod.VegetaCode.Forms;
using VegetaMod.VegetaCode.Patches;

namespace VegetaMod.VegetaCode.Powers
{
	public sealed class VegetaSuperVegetaPower : VegetaPower
	{
		private int _appliedStrength;

		private int _appliedDexterity;

		internal bool _firstAttackKiGranted;

		[SpecialName]
		public override PowerInstanceType InstanceType
		{
			get
			{
				return (PowerInstanceType)1;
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
					new DynamicVar("Strength", 3m),
					new DynamicVar("Dexterity", 1m),
					new DynamicVar("Ki", 1m)
				};
			}
		}

		public override async Task BeforeApplied(Creature target, decimal amount, Creature applier, CardModel cardSource)
		{
			StrengthPower s0 = target.GetPower<StrengthPower>();
			int before = ((s0 != null) ? ((PowerModel)s0).Amount : 0);
			await VegetaRunAndUiHooks.Str(target, 3m, target, cardSource, false);
			StrengthPower s1 = target.GetPower<StrengthPower>();
			_appliedStrength = ((s1 != null) ? ((PowerModel)s1).Amount : 0) - before;
			DexterityPower d0 = target.GetPower<DexterityPower>();
			int dBefore = ((d0 != null) ? ((PowerModel)d0).Amount : 0);
			await VegetaRunAndUiHooks.Dex(target, 1m, target, cardSource, false);
			DexterityPower d1 = target.GetPower<DexterityPower>();
			_appliedDexterity = ((d1 != null) ? ((PowerModel)d1).Amount : 0) - dBefore;
		}

		public override Task AfterApplied(Creature applier, CardModel cardSource)
		{
			VegetaFormVisuals.Refresh(((PowerModel)this).Owner);
			return Task.CompletedTask;
		}

		public override async Task AfterRemoved(Creature oldOwner)
		{
			await RemoveBonus(oldOwner, _appliedStrength, true);
			await RemoveBonus(oldOwner, _appliedDexterity, false);
			VegetaFormVisuals.Refresh(oldOwner);
		}

		public override Task AfterSideTurnStartLate(CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
		{
			return VegetaFormUpkeep.SuperVegeta((PowerModel)(object)this, side, participants, combatState);
		}

		public override Task AfterPlayerTurnStartEarly(PlayerChoiceContext choiceContext, Player player)
		{
			if (player == ((PowerModel)this).Owner.Player)
			{
				_firstAttackKiGranted = false;
			}
			return Task.CompletedTask;
		}

		public override async Task AfterCardPlayed(PlayerChoiceContext context, CardPlay cardPlay)
		{
			CardModel card = cardPlay.Card;
			Creature owner = ((PowerModel)this).Owner;
			if (!_firstAttackKiGranted && card != null && owner != null && IsLive(owner) && card.Owner == owner.Player && owner.Player.Character is VegetaMod.VegetaCode.Characters.Vegeta && (int)card.Type == 1)
			{
				_firstAttackKiGranted = true;
				this.Flash();
				await PlayerCmd.GainStars(1m, owner.Player);
			}
		}

		public override async Task AfterCombatEnd(CombatRoom room)
		{
			await PowerCmd.Remove<VegetaSuperVegetaPower>(((PowerModel)this).Owner);
		}

		private bool IsLive(Creature owner)
		{
			return owner.GetPower<VegetaSuperVegetaPower>() == this;
		}

		private static async Task RemoveBonus(Creature owner, int amount, bool strength)
		{
			if (amount == 0 || owner == null)
			{
				return;
			}
			if (strength)
			{
				await VegetaRunAndUiHooks.Str(owner, -amount, owner, null, false);
			}
			else
			{
				await VegetaRunAndUiHooks.Dex(owner, -amount, owner, null, false);
			}
		}
	}
}
