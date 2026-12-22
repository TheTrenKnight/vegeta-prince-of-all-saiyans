// VegetaCoopColorlessCard: Parent class of Vegeta's co-op cards (grey pool): playable only with a teammate, never generated in
// combat or by modifiers, own picture paths.

using BaseLib.Abstracts;
using BaseLib.Utils;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models.CardPools;
using VegetaMod.VegetaCode.Patches;

namespace VegetaMod.VegetaCode.Cards;

[Pool(typeof(ColorlessCardPool))]
public abstract class VegetaCoopColorlessCard : CustomCardModel
{
	public override CardMultiplayerConstraint MultiplayerConstraint => CardMultiplayerConstraint.MultiplayerOnly;

	public override bool CanBeGeneratedInCombat => true;

	public override bool CanBeGeneratedByModifiers => true;

	protected override bool IsPlayable => VegetaSmallCode.CoopPlayable(this, base.IsPlayable);

	public override string CustomPortraitPath => VegetaBasics.BigPortrait(this);

	public override string PortraitPath => VegetaBasics.ColorlessPortrait(this);

	public override string BetaPortraitPath => PortraitPath;

	protected VegetaCoopColorlessCard(int cost, CardType type, CardRarity rarity, TargetType target)
		: base(cost, type, rarity, target)
	{
	}
}
