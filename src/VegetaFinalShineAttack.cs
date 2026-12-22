// VegetaFinalShineAttack: the card "Final Shine Attack" (Token Attack; 3 Energy, 2 Ki; target: AllEnemies).
// Text: Deal 28 damage to ALL enemies. Apply 1 Weak to ALL enemies.
// Upgrade: Damage +5.
// Played by VegetaEgoCards.FinalShine.

using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;

namespace VegetaMod.VegetaCode.Cards.Token;

public class VegetaFinalShineAttack : VegetaCard
{
	public override int CanonicalStarCost => 2;

	public override bool CanBeGeneratedInCombat => false;

	public override bool CanBeGeneratedByModifiers => false;

	public override IEnumerable<CardKeyword> CanonicalKeywords => VegetaCardsTamagamiRestorationInterrogation.NoKeywords(this);

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[] { new DamageVar(28m, ValueProp.Move) };

	protected override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[] { HoverTipFactory.FromPower<WeakPower>() };

	protected override bool IsPlayable => VegetaCardMoves.FinalShineReady(this, base.IsPlayable);

	protected override bool ShouldGlowGoldInternal => VegetaEgoCards.FinalShineNoGlow(this);

	public VegetaFinalShineAttack()
		: base(3, CardType.Attack, CardRarity.Token, TargetType.AllEnemies)
	{
	}

	protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		return VegetaEgoCards.FinalShine(this, choiceContext, cardPlay);
	}

	protected override void OnUpgrade()
	{
		DynamicVars.Damage.UpgradeValueBy(5m);
	}
}
