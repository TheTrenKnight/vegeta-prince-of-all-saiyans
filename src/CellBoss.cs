// CellBoss: Cell, the Cell Games boss (Semi-Perfect -> Perfect -> self-destruct -> Super Perfect). Sets his model, HP, sounds and
// name by phase; his move list and decisions are in VegetaCellMind / VegetaCellMoves, his look in CellBossVisuals.

using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using BaseLib.Abstracts;
using Godot;
using MegaCrit.Sts2.Core.Audio;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.ValueProps;
using VegetaMod.VegetaCode.Cards;
using VegetaMod.VegetaCode.Powers;

namespace VegetaMod.VegetaCode.Monsters.Cell;

public sealed class CellBoss : CustomMonsterModel
{
	public const int SemiPerfectHp = 305;

	public const int PerfectHp = 475;

	public const int SuperPerfectHp = 550;

	private int _phase = 1;

	private bool _phaseTransitionPending;

	private int _fullPowerStrengthRemaining;

	public override string CustomVisualPath => "res://Vegeta/Scenes/Cell/CellBossVisual.tscn";

	protected override string VisualsPath => "res://Vegeta/Scenes/Cell/CellBossVisual.tscn";

	public override int MinInitialHp => SemiPerfectHp;

	public override int MaxInitialHp => SemiPerfectHp;

	public override bool HasDeathSfx => false;

	public override DamageSfxType TakeDamageSfxType => DamageSfxType.Magic;

	public int Phase
	{
		get
		{
			return _phase;
		}
		set
		{
			AssertMutable();
			_phase = value;
		}
	}

	public bool PhaseTransitionPending
	{
		get
		{
			return _phaseTransitionPending;
		}
		set
		{
			AssertMutable();
			_phaseTransitionPending = value;
		}
	}

	public int FullPowerStrengthRemaining
	{
		get
		{
			return _fullPowerStrengthRemaining;
		}
		set
		{
			AssertMutable();
			_fullPowerStrengthRemaining = value;
		}
	}

	public bool IsBigBangPending => GetBigBangPower() != null;

	public bool IsAwaitingFullPowerTransformation => VegetaCellMind.IsAwaitingFullPowerTransformation(this);

	public ulong BigBangTargetNetId => VegetaCellMind.BigBangTargetNetId(this);

	public Color PhaseKiColor => VegetaCellMind.PhaseKiColor(this);

	public override LocString Title => VegetaCellMind.CellTitle(this);

	public override Task AfterAddedToRoom()
	{
		return VegetaCellMind.AfterAddedToRoom(this);
	}

	public override Task AfterSideTurnStart(CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
	{
		return VegetaCellMind.AfterSideTurnStart(this, side, participants, combatState);
	}

	protected override MonsterMoveStateMachine GenerateMoveStateMachine()
	{
		return VegetaCellMind.GenerateMoveStateMachine(this);
	}

	public override Task AfterCurrentHpChanged(Creature creature, decimal delta)
	{
		return VegetaCellMind.AfterCurrentHpChanged(this, creature, delta);
	}

	public override bool ShouldDie(Creature creature)
	{
		return VegetaCellMind.ShouldDie(this, creature);
	}

	public override Task AfterPreventingDeath(Creature creature)
	{
		return VegetaCellMind.AfterPreventingDeath(this, creature);
	}

	public override Task AfterCardPlayedLate(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		return VegetaCellMind.AfterCardPlayedLate(this, choiceContext, cardPlay);
	}

	public override Task AfterAttack(PlayerChoiceContext choiceContext, AttackCommand command)
	{
		return VegetaCellMind.AfterAttack(this, choiceContext, command);
	}

	public override Task AfterPotionUsed(PotionModel potion, Creature? target)
	{
		return VegetaCellMind.AfterPotionUsed(this, potion, target);
	}

	public override Task AfterDamageReceivedLate(PlayerChoiceContext choiceContext, Creature target, DamageResult result, ValueProp props, Creature? dealer, CardModel? cardSource)
	{
		return VegetaCellMind.AfterDamageReceivedLate(this, choiceContext, target, result, props, dealer, cardSource);
	}

	public override Task AfterDeath(PlayerChoiceContext choiceContext, Creature creature, CardModel? cardSource, bool wasRemovalPrevented, float deathAnimLength)
	{
		return VegetaCellMind.AfterDeath(this, choiceContext, creature, wasRemovalPrevented, deathAnimLength);
	}

	public override Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
	{
		return VegetaCellMind.AfterSideTurnEnd(this, choiceContext, side, participants);
	}

	public Task SolarKamehamehaDetonate(IReadOnlyList<Creature> _)
	{
		return VegetaCellMoves.SolarKamehamehaDetonate(this, _);
	}

	public Task Attack(int damage, int hits = 1, string hitFx = "vfx/vfx_attack_blunt", string? fallbackSfx = null, bool hitVfxAtBase = false)
	{
		return VegetaCellMoves.Attack(this, damage, hits, hitFx, fallbackSfx, hitVfxAtBase);
	}

	public IEnumerable<Creature> LivingPlayerCreatures()
	{
		return VegetaCellMind.LivingPlayerCreatures(this);
	}

	public CellBigBangAttackPower? GetBigBangPower()
	{
		return VegetaCellMind.GetBigBangPower(this);
	}

	public CellBeamStrugglePower? GetSolarKamehamehaPower()
	{
		return VegetaCellMind.GetSolarKamehamehaPower(this);
	}

	[CompilerGenerated]
	[DebuggerHidden]
	public Task BaseAfterAddedToRoom()
	{
		return base.AfterAddedToRoom();
	}
}
