using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using VegetaMod.VegetaCode.Powers;

namespace VegetaMod.VegetaCode.Cards.Token
{
	public class VegetaEnergyRings : VegetaCard
	{
		public override int CanonicalStarCost
		{
			get
			{
				return 1;
			}
		}

		public override bool CanBeGeneratedInCombat
		{
			get
			{
				return false;
			}
		}

		public override bool CanBeGeneratedByModifiers
		{
			get
			{
				return false;
			}
		}

		protected override IEnumerable<DynamicVar> CanonicalVars
		{
			get
			{
				return VegetaRingsCode.Vars(this);
			}
		}

		protected override bool IsPlayable
		{
			get
			{
				return VegetaCardRules.RapidBlastReady((CardModel)(object)this, base.IsPlayable);
			}
		}

		public VegetaEnergyRings()
			: base(1, (CardType)1, (CardRarity)7, (TargetType)3)
		{
		}

		protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
		{
			return VegetaCardPlays.EnergyRings((CardModel)(object)this, choiceContext, cardPlay);
		}

		protected override void OnUpgrade()
		{
			DynamicVars["WeakPower"].UpgradeValueBy(1m);
		}

		[SpecialName]
		protected override IEnumerable<IHoverTip> ExtraHoverTips
		{
			get
			{
				return new IHoverTip[] { HoverTipFactory.FromPower<WeakPower>((int?)null), HoverTipFactory.FromPower<VegetaMajinPower>((int?)null) };
			}
		}
	}
}
