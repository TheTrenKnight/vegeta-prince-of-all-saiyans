// VegetaFatherSonGalickGun: the card "Father-Son Galick Gun" (Ancient Attack; 1 Energy, 5 Ki; target: AllEnemies).
// Text: Deal 32 damage to ALL enemies. Apply 2 Vulnerable and 1 Weak to ALL enemies.
// Upgrade: Damage +5.
// Played by VegetaCardPlays.FatherSonGalickGun.

using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;

namespace VegetaMod.VegetaCode.Cards.Ancient;

public class VegetaFatherSonGalickGun : VegetaCard
{
	public override int CanonicalStarCost => 5;

	public override IEnumerable<CardKeyword> CanonicalKeywords => new CardKeyword[] { CardKeyword.Exhaust };

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[] { new DamageVar(32m, ValueProp.Move), new PowerVar<VulnerablePower>(2m), new PowerVar<WeakPower>(1m) };

	public VegetaFatherSonGalickGun()
		: base(1, CardType.Attack, CardRarity.Ancient, TargetType.AllEnemies)
	{
	}

	protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		return VegetaCardPlays.FatherSonGalickGun(this, choiceContext, cardPlay);
	}

	protected override void OnUpgrade()
	{
		DynamicVars.Damage.UpgradeValueBy(5m);
	}
}
