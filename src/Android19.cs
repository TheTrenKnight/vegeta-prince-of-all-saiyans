using System.Collections.Generic;
using System.Threading.Tasks;
using BaseLib.Abstracts;
using MegaCrit.Sts2.Core.Audio;
using MegaCrit.Sts2.Core.Entities.Ascension;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.ValueProps;
using VegetaMod.VegetaCode.Helpers;
using VegetaMod.VegetaCode.Powers;

namespace VegetaMod.VegetaCode.Monsters.Androids;

public sealed class Android19 : CustomMonsterModel
{
	public const string VisualScene = "res://Vegeta/Scenes/Android19/Android19Visual.tscn";

	public override string CustomVisualPath => VisualScene;

	protected override string VisualsPath => VisualScene;

	public override int MinInitialHp => AscensionHelper.GetValueIfAscension(AscensionLevel.ToughEnemies, 100, 90);

	public override int MaxInitialHp => MinInitialHp;

	public override DamageSfxType TakeDamageSfxType => DamageSfxType.Armor;   // he is a machine

	// the move numbers (Deadly Enemies values first, like the game's own monsters)
	public static int PunchDamage => AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, 22, 20);

	public static int VolleyDamage => AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, 8, 7);

	public const int VolleyHits = 3;

	public static int DrainDamage => AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, 16, 14);

	public static int LifeforceDamage => AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, 12, 10);

	public static int LifeforceBlock => AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, 12, 10);

	public const int LifeforceCards = 2;

	public static int SurgeStrength => AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, 3, 2);

	public const int SurgeBlock = 15;

	public const int KiSteal = 1;

	public override async Task AfterAddedToRoom()
	{
		await base.AfterAddedToRoom();
		await VegetaPowerCmd.Apply<Android19AbsorberPower>(Creature, 1m, Creature, null, false);
		VegetaMod.VegetaCode.Characters.VegetaIdle.Enemy(Creature);
		Android19Voice.Intro(Creature);
	}

	protected override MonsterMoveStateMachine GenerateMoveStateMachine()
	{
		MoveState punch = new MoveState("DRAIN_PUNCH", delegate (IReadOnlyList<Creature> t) { return Android19Moves.DrainPunch(this, t); },
			new AbstractIntent[] { new SingleAttackIntent(PunchDamage), new BuffIntent() });
		MoveState volley = new MoveState("KI_VOLLEY", delegate (IReadOnlyList<Creature> t) { return Android19Moves.KiVolley(this, t); },
			new AbstractIntent[] { new MultiAttackIntent(VolleyDamage, VolleyHits) });
		MoveState drain = new MoveState("ENERGY_ABSORPTION", delegate (IReadOnlyList<Creature> t) { return Android19Moves.EnergyAbsorption(this, t); },
			new AbstractIntent[] { new SingleAttackIntent(DrainDamage), new BuffIntent() });
		MoveState lifeforce = new MoveState("STEAL_LIFEFORCE", delegate (IReadOnlyList<Creature> t) { return Android19Moves.StealLifeforce(this, t); },
			new AbstractIntent[] { new SingleAttackIntent(LifeforceDamage), new DefendIntent(), new BuffIntent() });
		MoveState surge = new MoveState("POWER_SURGE", delegate (IReadOnlyList<Creature> t) { return Android19Moves.PowerSurge(this); },
			new AbstractIntent[] { new BuffIntent(), new DefendIntent() });
		punch.FollowUpState = volley;
		volley.FollowUpState = drain;
		drain.FollowUpState = lifeforce;
		lifeforce.FollowUpState = surge;
		surge.FollowUpState = punch;
		return new MonsterMoveStateMachine(new MonsterState[] { punch, volley, drain, lifeforce, surge }, punch);
	}

	// any HP loss: tipped back, flash, small knock-back (Android19Moves.Hurt) and a hurt sound (Android19Voice.Hurt)
	public override Task AfterDamageReceivedLate(PlayerChoiceContext choiceContext, Creature target, DamageResult result, ValueProp props, Creature? dealer, CardModel? cardSource)
	{
		if (target == null || result == null || VegetaMod.VegetaCode.Presentation.VegetaHitMoment.Seen(result)) { return Task.CompletedTask; }
		if (target == Creature && !result.WasTargetKilled && result.UnblockedDamage > 0 && target.IsAlive) { Android19Moves.Hurt(Creature); Android19Voice.Hurt(Creature); }
		return Task.CompletedTask;
	}

	public override float DeathAnimLengthOverride => Android19Moves.FallSeconds;

	public override Task AfterCurrentHpChanged(Creature creature, decimal delta)
	{
		if (creature != null && creature == Creature && delta < 0m && creature.CurrentHp <= 0) { Android19Moves.Fall(creature); }
		return Task.CompletedTask;
	}

	public override Task AfterDeath(PlayerChoiceContext choiceContext, Creature creature, CardModel? cardSource, bool wasRemovalPrevented, float deathAnimLength)
	{
		if (wasRemovalPrevented || creature == null) { return Task.CompletedTask; }
		if (creature == Creature) { Android19Voice.SayDetached("defeat"); }
		else if (creature.IsPlayer && Creature != null && Creature.IsAlive) { Android19Voice.Victory(); }
		return Task.CompletedTask;
	}

	// Vegeta becomes the Great Ape while he stands: his line about it, once a fight
	public override Task AfterPowerAmountChanged(PlayerChoiceContext choiceContext, PowerModel power, decimal amount, Creature applier, CardModel cardSource)
	{
		if (power is VegetaGreatApePower && amount > 0 && power.Owner != null && power.Owner.IsPlayer) { Android19Voice.GreatApe(Creature); }
		return Task.CompletedTask;
	}
}
