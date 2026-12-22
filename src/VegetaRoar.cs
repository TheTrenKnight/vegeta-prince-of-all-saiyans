// VegetaRoar: the card "Roar" (Uncommon Skill; 2 Energy; target: AllEnemies).
// Text: Remove all Artifact from ALL enemies. Gain 2 Ki.
// Upgrade: energy cost -1.
// Played by VegetaCardMoves.Roar.

using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using System.Linq;
using BaseLib.Utils;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Enchantments;
using MegaCrit.Sts2.Core.Models.Powers;
using VegetaMod.VegetaCode.Cards.Ancient;
using VegetaMod.VegetaCode.Cards.Basic;
using VegetaMod.VegetaCode.Cards.Common;
using VegetaMod.VegetaCode.Cards.Rare;
using VegetaMod.VegetaCode.Cards.Token;
using VegetaMod.VegetaCode.Helpers;
using VegetaMod.VegetaCode.Powers;
using VegetaMod.VegetaCode.Patches;

namespace VegetaMod.VegetaCode.Cards.Uncommon;

public class VegetaRoar : VegetaCard
{
	public override IEnumerable<CardKeyword> CanonicalKeywords => new CardKeyword[] { CardKeyword.Exhaust };

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[] { new DynamicVar("Stars", 2m) };

	protected override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[] { HoverTipFactory.FromPower<ArtifactPower>() };

	public VegetaRoar()
		: base(2, CardType.Skill, CardRarity.Uncommon, TargetType.AllEnemies)
	{
	}

	protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		return VegetaCardMoves.Roar(this, choiceContext, cardPlay);
	}

	protected override void OnUpgrade()
	{
		EnergyCost.UpgradeBy(-1);
	}
}
