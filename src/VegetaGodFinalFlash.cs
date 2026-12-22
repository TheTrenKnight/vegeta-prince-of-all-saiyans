using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using VegetaMod.VegetaCode.Forms;

namespace VegetaMod.VegetaCode.Cards.Token
{
	public class VegetaGodFinalFlash : VegetaCard
	{
		protected override bool IsPlayable
		{
			get
			{
				if (base.IsPlayable)
				{
					return VegetaGodFinalFlashForm.GodFinalFlashForm((CardModel)(object)this);
				}
				return false;
			}
		}

		protected override bool HasEnergyCostX
		{
			get
			{
				return VegetaFinalFlashEnergy.Yes((CardModel)(object)this);
			}
		}

		public override int CanonicalStarCost
		{
			get
			{
				return VegetaFinalFlashEnergy.ThreeKi((CardModel)(object)this);
			}
		}

		public override IEnumerable<CardKeyword> CanonicalKeywords
		{
			get
			{
				return VegetaFormRules.GodFinalFlashKeywords((CardModel)(object)this);
			}
		}

		[SpecialName]
		public override bool HasStarCostX
		{
			get
			{
				return VegetaFinalFlashEnergy.No((CardModel)(object)this);
			}
		}

		[SpecialName]
		public override bool CanBeGeneratedInCombat
		{
			get
			{
				return false;
			}
		}

		[SpecialName]
		public override bool CanBeGeneratedByModifiers
		{
			get
			{
				return false;
			}
		}

		[SpecialName]
		protected override IEnumerable<DynamicVar> CanonicalVars
		{
			get
			{
				return (IEnumerable<DynamicVar>)(object)new DynamicVar[1]
				{
					new DynamicVar("PerX", 9m)
				};
			}
		}

		public VegetaGodFinalFlash()
			: base(0, (CardType)1, (CardRarity)7, (TargetType)3)
		{
		}

		protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
		{
			return VegetaFinalFlashEnergy.FlashEnergyPlay((CardModel)(object)this, choiceContext, cardPlay);
		}

		protected override void OnUpgrade()
		{
			((CardModel)this).DynamicVars["PerX"].UpgradeValueBy(2m);
		}
	}
}
