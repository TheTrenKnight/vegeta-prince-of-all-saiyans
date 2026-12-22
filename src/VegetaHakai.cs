// VegetaHakai: the card "HAKAI!" (Token Attack; 3 Energy; target: AnyEnemy).
// Text: Deal 60 damage to an enemy. Apply 1 Vulnerable and reduce its Strength by 99 for 1 turn.
// Upgrade: energy cost -1, Damage +15.
// Played by VegetaCardPlays.Hakai.

using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;

namespace VegetaMod.VegetaCode.Cards.Token;

public class VegetaHakai : VegetaCard
{
	public override bool CanBeGeneratedInCombat => false;

	public override bool CanBeGeneratedByModifiers => false;

	protected override bool IsPlayable => VegetaCardRules.HakaiReady(this, base.IsPlayable);

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[] { new DamageVar(60m, ValueProp.Move), new PowerVar<VulnerablePower>(1m), new DynamicVar("StrengthLoss", 99m) };

	public VegetaHakai()
		: base(3, CardType.Attack, CardRarity.Token, TargetType.AnyEnemy)
	{
	}

	public static void UpgradeAllInstancesInCombat(Player player)
	{
		VegetaCardRules.UpgradeHakaiCopies(player);
	}

	public static Task TryRetrieveToHand(Player player, AbstractModel source)
	{
		return VegetaCardRules.HakaiToHand(player, source);
	}

	protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		return VegetaCardPlays.Hakai(this, choiceContext, cardPlay);
	}

	protected override void OnUpgrade()
	{
		EnergyCost.UpgradeBy(-1);
		DynamicVars.Damage.UpgradeValueBy(15m);
	}
}
