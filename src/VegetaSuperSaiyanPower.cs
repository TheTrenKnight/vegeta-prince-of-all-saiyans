// VegetaSuperSaiyanPower: the power "Super Saiyan".
// Text: Super Saiyan has 3 stages. Each turn, pay 1, 2 or 4 Ki to keep your stage; if you can't, you drop one stage, and at stage 1
// the form ends. Your first Attack each turn gives 1, 2 or 3 Ki. From stage 2, your first Attack each turn also applies 1 Vulnerable
// to the enemy it targets (for an all-enemies Attack, the first enemy hit). The first time you reach stage 2 each combat you get
// Energy Rings. Stage 3 draws 1 extra card each turn, but adds Ki Exhaustion cards; the first time you reach it each combat you gain
// 5 Vigor. The stages need 2, 3 or 4 Saiyan Supremacy; with 1 more (Mastery), the stage costs 1 less Ki.

using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using VegetaMod.VegetaCode.Cards;
using VegetaMod.VegetaCode.Forms;
using VegetaMod.VegetaCode.Patches;

namespace VegetaMod.VegetaCode.Powers;

public sealed class VegetaSuperSaiyanPower : VegetaPower
{
	public int _tier;

	public int _strengthBonus;

	public int _dexterityBonus;

	public int _appliedStrengthBonus;

	public int _appliedDexterityBonus;

	public int _ss3ExhaustionStreak;

	public bool _firstAttackBonusKiGrantedThisTurn;

	public bool FirstAttackBonusKiGrantedThisTurn => _firstAttackBonusKiGrantedThisTurn;

	public override PowerInstanceType InstanceType => PowerInstanceType.Instanced;

	public override PowerType Type => PowerType.Buff;

	public override PowerStackType StackType => PowerStackType.Counter;

	protected override string SmartDescriptionLocKey => VegetaSmallCode.SsTextKey(this, base.SmartDescriptionLocKey);

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[] { new DynamicVar("Strength", 2m), new DynamicVar("Dexterity", 1m), new DynamicVar("Tier", 1m) };

	public void ConfigureTier(int tier, bool firstAttackBonusKiGrantedThisTurn = false)
	{
		VegetaFormCode.SsConfigure(this, tier, firstAttackBonusKiGrantedThisTurn);
	}

	public override Task BeforeApplied(Creature target, decimal amount, Creature applier, CardModel cardSource)
	{
		return VegetaFormCode.SsApplied(this, target, amount, applier, cardSource);
	}

	public override Task AfterApplied(Creature applier, CardModel cardSource)
	{
		return VegetaSmallCode.RefreshLook(this, applier, cardSource);
	}

	public override Task AfterSideTurnStartLate(CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
	{
		return VegetaFormCode.SsUpkeep(this, side, participants, combatState);
	}

	public override Task AfterPlayerTurnStartEarly(PlayerChoiceContext choiceContext, Player player)
	{
		return VegetaSmallCode.SsTurnStartEarly(this, choiceContext, player);
	}

	public override Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
	{
		return VegetaFormCode.SsKiExhaustion(this, choiceContext, player);
	}

	public override Task AfterCardPlayed(PlayerChoiceContext context, CardPlay cardPlay)
	{
		return VegetaSuperSaiyanAttackHook.SsAfterCard(this, context, cardPlay);
	}

	public override Task AfterRemoved(Creature oldOwner)
	{
		return VegetaFormCode.SsRemoved(this, oldOwner);
	}
}
