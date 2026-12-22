// VegetaGalickGun: the card "Galick Gun" (Uncommon Attack; 1 Energy, 5 Ki; target: AllEnemies).
// Text: Deal 27 damage to ALL enemies.
// Upgrade: Damage +6.
// Played by VegetaCardPlays.GalickGun.

using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace VegetaMod.VegetaCode.Cards.Uncommon;

public class VegetaGalickGun : VegetaCard
{
	public override int CanonicalStarCost => 5;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[] { new DamageVar(27m, ValueProp.Move) };

	public VegetaGalickGun()
		: base(1, CardType.Attack, CardRarity.Uncommon, TargetType.AllEnemies)
	{
	}

	protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		return VegetaCardPlays.GalickGun(this, choiceContext, cardPlay);
	}

	protected override void OnUpgrade()
	{
		DynamicVars.Damage.UpgradeValueBy(6m);
	}
}
