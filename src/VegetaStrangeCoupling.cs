// VegetaStrangeCoupling: the card "Strange Coupling" (Common Skill; 1 Energy; target: Self).
// Text: Gain 9 Block. Give an Attack in your Hand 2 Sharp this combat.
// Upgrade: Block +3.
// Played by VegetaCardMoves.StrangeCoupling.

using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Enchantments;
using MegaCrit.Sts2.Core.ValueProps;

namespace VegetaMod.VegetaCode.Cards.Common;

public class VegetaStrangeCoupling : VegetaCard
{

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[] { new BlockVar(9m, ValueProp.Move) };

	public VegetaStrangeCoupling()
		: base(1, CardType.Skill, CardRarity.Common, TargetType.Self)
	{
	}

	protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		return VegetaCardMoves.StrangeCoupling(this, choiceContext, cardPlay);
	}

	protected override void OnUpgrade()
	{
		DynamicVars.Block.UpgradeValueBy(3m);
	}

	protected override IEnumerable<IHoverTip> ExtraHoverTips
	{
		get
		{
			return HoverTipFactory.FromEnchantment<Sharp>(2);
		}
	}
}
