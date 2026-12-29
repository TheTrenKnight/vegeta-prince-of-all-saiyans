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

namespace VegetaMod.VegetaCode.Monsters.FriezaForce;

public sealed class Dodoria : CustomMonsterModel
{
	public const string VisualScene = "res://Vegeta/Scenes/Dodoria/DodoriaVisual.tscn";

	public override string CustomVisualPath => VisualScene;

	protected override string VisualsPath => VisualScene;

	public override int MinInitialHp => AscensionHelper.GetValueIfAscension(AscensionLevel.ToughEnemies, 130, 120);

	public override int MaxInitialHp => MinInitialHp;

	public override DamageSfxType TakeDamageSfxType => DamageSfxType.Armor;

	// the move numbers (Deadly Enemies values first, like the game's own monsters)
	private static int Deadly(int high, int normal) { return AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, high, normal); }

	public static int HeadBreakerDamage => Deadly(17, 15);

	public static int BusterDamage => Deadly(22, 20);

	public static int SpikeDamage => Deadly(6, 5);

	public const int SpikeHits = 3;

	public static int HuntDamage => Deadly(9, 8);

	public const int HuntVulnerable = 2;

	public static int WaveDamage => Deadly(20, 18);

	public static int TantrumDamage => Deadly(9, 8);

	public const int TantrumStrength = 2;

	public const int PleaAt = 20;

	public const int PleaBlock = 10;

	private bool _scouterGone, _begged;

	private MoveState _plea;

	// his scouter has blown up in this fight
	internal bool ScouterGone
	{
		get { return _scouterGone; }
		set { AssertMutable(); _scouterGone = value; }
	}

	// he has started to beg: his knees are on the ground
	internal bool Begged
	{
		get { return _begged; }
		set { AssertMutable(); _begged = value; }
	}

	public override async Task AfterAddedToRoom()
	{
		await base.AfterAddedToRoom();
		VegetaMod.VegetaCode.Characters.VegetaIdle.Enemy(Creature);
		DodoriaVoice.SayAfter(Creature, "intro", 0.1f);
	}

	protected override MonsterMoveStateMachine GenerateMoveStateMachine()
	{
		MoveState rush = new MoveState("HEAD_BREAKER", delegate (IReadOnlyList<Creature> t) { return DodoriaMoves.HeadBreaker(this, t); }, new AbstractIntent[] { new SingleAttackIntent(HeadBreakerDamage) });
		MoveState buster = new MoveState("MAXIMUM_BUSTER", delegate (IReadOnlyList<Creature> t) { return DodoriaMoves.MaximumBuster(this, t); }, new AbstractIntent[] { new SingleAttackIntent(BusterDamage) });
		MoveState spikes = new MoveState("SPIKE_BARRAGE", delegate (IReadOnlyList<Creature> t) { return DodoriaMoves.SpikeBarrage(this, t); }, new AbstractIntent[] { new MultiAttackIntent(SpikeDamage, SpikeHits) });
		MoveState hunt = new MoveState("SCOUTER_HUNT", delegate (IReadOnlyList<Creature> t) { return DodoriaMoves.ScouterHunt(this, t); }, new AbstractIntent[] { new SingleAttackIntent(HuntDamage), new DebuffIntent() });
		MoveState wave = new MoveState("MOUTH_ENERGY_WAVE", delegate (IReadOnlyList<Creature> t) { return DodoriaMoves.MouthWave(this, t); }, new AbstractIntent[] { new SingleAttackIntent(WaveDamage) });
		MoveState tantrum = new MoveState("TANTRUM", delegate (IReadOnlyList<Creature> t) { return DodoriaMoves.Tantrum(this, t); }, new AbstractIntent[] { new SingleAttackIntent(TantrumDamage), new BuffIntent() });
		MoveState plea = new MoveState("PLEA", async delegate (IReadOnlyList<Creature> t) { Begged = true; await DodoriaMoves.Plea(this, t); }, new AbstractIntent[] { new DefendIntent() });
		MoveState escape = new MoveState("ESCAPE", delegate (IReadOnlyList<Creature> t) { return DodoriaMoves.FlyAway(this, t); }, new AbstractIntent[] { new EscapeIntent() });
		ConditionalBranchState fourth = new ConditionalBranchState("FOURTH_TURN");
		fourth.AddState(hunt, delegate { return !ScouterGone; });
		fourth.AddState(tantrum, delegate { return ScouterGone; });
		rush.FollowUpState = buster;
		buster.FollowUpState = spikes;
		spikes.FollowUpState = fourth;
		hunt.FollowUpState = wave;
		tantrum.FollowUpState = wave;
		wave.FollowUpState = rush;
		plea.MustPerformOnceBeforeTransitioning = true;   // nothing may put an attack back in its place
		plea.FollowUpState = escape;
		escape.FollowUpState = escape;
		_plea = plea;
		return new MonsterMoveStateMachine(new MonsterState[] { rush, buster, spikes, fourth, hunt, wave, tantrum, plea, escape }, rush);
	}

	public override Task AfterCurrentHpChanged(Creature creature, decimal delta)
	{
		if (creature == null || creature != Creature || delta >= 0m) { return Task.CompletedTask; }
		if (creature.CurrentHp <= 0) { DodoriaMoves.Fall(this); }
		else if (creature.CurrentHp <= PleaAt && !_begged && _plea != null && NextMove != _plea)
		{
			// the plea takes the place of whatever he is showing, at once; he speaks on his own turn
			SetMoveImmediate(_plea, true);
		}
		return Task.CompletedTask;
	}

	public override Task AfterDamageReceivedLate(PlayerChoiceContext choiceContext, Creature target, DamageResult result, ValueProp props, Creature? dealer, CardModel? cardSource)
	{
		if (target != null && result != null && target == Creature && !VegetaMod.VegetaCode.Presentation.VegetaHitMoment.Seen(result) && !result.WasTargetKilled && result.UnblockedDamage > 0 && target.IsAlive) { DodoriaMoves.Hurt(this); }
		return Task.CompletedTask;
	}

	// the killing hit: he crashes on his back (DodoriaMoves.Fall); the game's dust starts once he lies there
	public override float DeathAnimLengthOverride => DodoriaMoves.FallSeconds;

	// a Vegeta who stands over him has the last word. Declared with the source card like CellBoss.AfterDeath; VegetaGameVersionBridges runs it on a game whose AfterDeath has none
	public override async Task AfterDeath(PlayerChoiceContext choiceContext, Creature creature, CardModel? cardSource, bool wasRemovalPrevented, float deathAnimLength)
	{
		if (wasRemovalPrevented || creature == null || creature != Creature) { return; }
		await DodoriaVoice.LastWord(creature);
	}
}
