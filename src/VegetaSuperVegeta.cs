using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using VegetaMod.VegetaCode.Powers;
using VegetaMod.VegetaCode.Forms;

namespace VegetaMod.VegetaCode.Cards.Uncommon
{
	public class VegetaSuperVegeta : VegetaCard
	{
		[SpecialName]
		public override int CanonicalStarCost
		{
			get
			{
				return 4;
			}
		}

		[SpecialName]
		protected override IEnumerable<DynamicVar> CanonicalVars
		{
			get
			{
				return (IEnumerable<DynamicVar>)(object)new DynamicVar[4]
				{
					new DynamicVar("Strength", 3m),
					new DynamicVar("Dexterity", 1m),
					new DynamicVar("Supremacy", 2m),
					new DynamicVar("Ki", 1m)
				};
			}
		}

		[SpecialName]
		protected override bool IsPlayable
		{
			get
			{
				if (!base.IsPlayable)
				{
					return false;
				}
				Creature val = ((((CardModel)this).Owner != null) ? ((CardModel)this).Owner.Creature : null);
				if (val == null)
				{
					return true;
				}
				VegetaSaiyanSupremacyPower power = val.GetPower<VegetaSaiyanSupremacyPower>();
				if (power != null)
				{
					return power.SupremacyCount >= 2;
				}
				return false;
			}
		}

		public VegetaSuperVegeta()
			: base(0, (CardType)2, (CardRarity)3, (TargetType)1)
		{
		}

		protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
		{
			return VegetaFormRules.SuperVegetaPlay((CardModel)(object)this, choiceContext, cardPlay);
		}

		protected override void OnUpgrade()
		{
			this.UpgradeStarCostBy(-1);
		}
	}
}
