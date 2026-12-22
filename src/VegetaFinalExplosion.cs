// VegetaFinalExplosion: the card "Final Explosion" (Uncommon Skill; 1 Energy, 3 Ki; target: AllEnemies).
// Text: Deal 30 damage to ALL enemies. Lose 15 HP. If this card is Exhausted, gain 2 Ki and 1 Saiyan Supremacy.
// Upgrade: Damage +5, ExhaustKi +1.
// Played by VegetaCardPlays.FinalExplosion.

using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.ValueProps;
using VegetaMod.VegetaCode.Powers;

namespace VegetaMod.VegetaCode.Cards.Uncommon;

public class VegetaFinalExplosion : VegetaCard
{
	public override int CanonicalStarCost => 3;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[] { new DamageVar(30m, ValueProp.Move), new DynamicVar("ExhaustKi", 2m), new DynamicVar("Supremacy", 1m) };

	protected override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[] { HoverTipFactory.FromPower<VegetaSaiyanSupremacyPower>() };

	public VegetaFinalExplosion()
		: base(1, CardType.Skill, CardRarity.Uncommon, TargetType.AllEnemies)
	{
	}

	protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		return VegetaCardPlays.FinalExplosion(this, choiceContext, cardPlay);
	}

	public override Task AfterCardExhausted(PlayerChoiceContext choiceContext, CardModel card, bool causedByEthereal)
	{
		return VegetaFinalExplosionCards.FinalExplosionExhausted(this, choiceContext, card, causedByEthereal);
	}

	protected override void OnUpgrade()
	{
		DynamicVars.Damage.UpgradeValueBy(5m);
		DynamicVars["ExhaustKi"].UpgradeValueBy(1m);
	}
}
