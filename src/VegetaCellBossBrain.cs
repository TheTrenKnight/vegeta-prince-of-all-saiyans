using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.ValueProps;
using VegetaMod.VegetaCode.Compatibility;
using VegetaMod.VegetaCode.Helpers;
using VegetaMod.VegetaCode.Monsters.Cell;
using VegetaMod.VegetaCode.Powers;
using VegetaMod.VegetaCode.Cards;
using VegetaMod.VegetaCode.Presentation;
using VegetaMod.VegetaCode.Patches;

namespace VegetaMod.VegetaCode.Monsters.Cell
{
	public static class VegetaCellBossBrain
	{
		private sealed class Mind
		{
			public MoveState SemiKame;

			public MoveState TailDrain;

			public MoveState SolarFlare;

			public MoveState Absorb18;

			public MoveState CellGames;

			public MoveState Watch;

			public MoveState BigBang;

			public MoveState Impact;

			public MoveState Piercing;

			public MoveState Kame;

			public MoveState Inflate;

			public MoveState Blast;

			public MoveState Finger;

			public MoveState SolarStart;

			public MoveState SolarRelease;

			public MoveState PushedBack;

			public int Cycle;

			public bool Absorbing;

			public bool Summoned;

			public bool WatchOver;

			public int Watched;

			public int Marks;

			public bool Destructing;

			public bool Charging;

			public bool Stunned;

			public int Pushes;

			public int BigBangShown = -1;

			public readonly HashSet<Creature> Fallen = new HashSet<Creature>();
		}

		private const int PushesPerPlayer = 4;

		private static readonly ConditionalWeakTable<CellBoss, Mind> s_minds = new ConditionalWeakTable<CellBoss, Mind>();

		private static readonly string[] JuniorSlots = new string[3] { "support1", "support2", "support3" };

		private static MethodInfo s_setProps;

		private static MethodInfo s_redrawAmount;

		private static Mind MindOf(CellBoss self)
		{
			return s_minds.GetOrCreateValue(self);
		}

		private static List<Creature> Players(CellBoss self)
		{
			return self.LivingPlayerCreatures().ToList();
		}

		private static bool JuniorsAlive(CellBoss self)
		{
			foreach (Creature enemy in ((MonsterModel)self).CombatState.Enemies)
			{
				if (enemy.IsAlive && enemy.Monster is CellJuniorBase)
				{
					return true;
				}
			}
			return false;
		}

		private static int LivingPlayerCount(CellBoss self)
		{
			return Math.Max(1, Players(self).Count);
		}

		private static int PushTarget(CellBoss self)
		{
			return PushesPerPlayer * LivingPlayerCount(self);
		}

		private static Task Wait(float secs)
		{
			return Cmd.CustomScaledWait(secs, secs, false, default(CancellationToken));
		}

		private static MoveState Move(string id, Func<IReadOnlyList<Creature>, Task> perform, AbstractIntent[] shows)
		{
			return new MoveState(id, perform, shows);
		}

		internal const string DecisionState = "CELL_DECISION";

		public static MonsterMoveStateMachine GenerateMoveStateMachine(CellBoss self)
		{
			Mind m = MindOf(self);
			m.SemiKame = Move("SEMI_KAMEHAMEHA", (IReadOnlyList<Creature> t) => SemiKamehameha(self), (AbstractIntent[])(object)new AbstractIntent[1] { (AbstractIntent)new SingleAttackIntent(CellBoss.SemiKamehamehaDamage) });
			m.TailDrain = Move("TAIL_DRAIN", (IReadOnlyList<Creature> t) => TailDrain(self), (AbstractIntent[])(object)new AbstractIntent[1] { (AbstractIntent)new MultiAttackIntent(CellBoss.TailDrainDamage, 2) });
			m.SolarFlare = Move("SOLAR_FLARE", (IReadOnlyList<Creature> t) => SolarFlare(self), (AbstractIntent[])(object)new AbstractIntent[3]
			{
				(AbstractIntent)new DebuffIntent(false),
				(AbstractIntent)new DefendIntent(),
				(AbstractIntent)new BuffIntent()
			});
			m.Absorb18 = Move("ABSORB_ANDROID_18", (IReadOnlyList<Creature> t) => BecomePerfect(self), (AbstractIntent[])(object)new AbstractIntent[2]
			{
				(AbstractIntent)new HealIntent(),
				(AbstractIntent)new BuffIntent()
			});
			m.Absorb18.MustPerformOnceBeforeTransitioning = true;
			m.CellGames = Move("CELL_GAMES", (IReadOnlyList<Creature> t) => CellGames(self), (AbstractIntent[])(object)new AbstractIntent[1] { (AbstractIntent)new SummonIntent() });
			m.Watch = Move("WATCH_THE_SHOW", (IReadOnlyList<Creature> t) => WatchTheShow(self), (AbstractIntent[])(object)new AbstractIntent[1] { (AbstractIntent)new BuffIntent() });
			m.BigBang = Move("BIG_BANG_ATTACK", (IReadOnlyList<Creature> t) => MarkBigBang(self), (AbstractIntent[])(object)new AbstractIntent[1] { (AbstractIntent)new DebuffIntent(false) });
			m.Impact = Move("BIG_BANG_IMPACT", (IReadOnlyList<Creature> t) => BigBangImpact(self), (AbstractIntent[])(object)new AbstractIntent[1] { (AbstractIntent)new CellImpactIntent(() => ImpactIntent(self), () => ShownImpactDamage(self)) });
			m.Piercing = Move("SPECIAL_BEAM_CANNON", (IReadOnlyList<Creature> t) => PiercingBeam(self), (AbstractIntent[])(object)new AbstractIntent[1] { (AbstractIntent)new CellPiercingIntent(CellBoss.SpecialBeamCannonDamage) });
			m.Kame = Move("KAMEHAMEHA", (IReadOnlyList<Creature> t) => PerfectKamehameha(self), (AbstractIntent[])(object)new AbstractIntent[1] { (AbstractIntent)new SingleAttackIntent(CellBoss.KamehamehaDamage) });
			m.Inflate = Move("SELF_DESTRUCT", (IReadOnlyList<Creature> t) => InflateTurn(self), (AbstractIntent[])(object)new AbstractIntent[1] { (AbstractIntent)new BuffIntent() });
			Mind mind = m;
			Func<IReadOnlyList<Creature>, Task> perform = (IReadOnlyList<Creature> t) => Explode(self);
			AbstractIntent[] array = (AbstractIntent[])(object)new AbstractIntent[1];
			array[0] = (AbstractIntent)new DeathBlowIntent(() => 55m);
			mind.Blast = Move("EXPLOSION", perform, array);
			m.Finger = Move("FINGER_BEAM", (IReadOnlyList<Creature> t) => FingerBeam(self), (AbstractIntent[])(object)new AbstractIntent[1] { (AbstractIntent)new MultiAttackIntent(CellBoss.FingerBeamDamage, 2) });
			m.SolarStart = Move("SOLAR_KAMEHAMEHA_START", (IReadOnlyList<Creature> t) => ChargeSolar(self), (AbstractIntent[])(object)new AbstractIntent[2]
			{
				(AbstractIntent)new DefendIntent(),
				(AbstractIntent)new BuffIntent()
			});
			Mind mind2 = m;
			Func<IReadOnlyList<Creature>, Task> perform2 = (IReadOnlyList<Creature> t) => ReleaseSolar(self, t);
			AbstractIntent[] array2 = (AbstractIntent[])(object)new AbstractIntent[1];
			array2[0] = (AbstractIntent)new DeathBlowIntent(() => (decimal)CellBoss.SolarKamehamehaDamage);
			mind2.SolarRelease = Move("SOLAR_KAMEHAMEHA_DETONATE", perform2, array2);
			m.PushedBack = Move("PUSHED_BACK", (IReadOnlyList<Creature> t) => Recover(self), (AbstractIntent[])(object)new AbstractIntent[1] { (AbstractIntent)new StunIntent() });
			m.PushedBack.MustPerformOnceBeforeTransitioning = true;
			MoveState[] array3 = (MoveState[])(object)new MoveState[16]
			{
				m.SemiKame, m.TailDrain, m.SolarFlare, m.Absorb18, m.CellGames, m.Watch, m.BigBang, m.Impact, m.Piercing, m.Kame,
				m.Inflate, m.Blast, m.Finger, m.SolarStart, m.SolarRelease, m.PushedBack
			};
			ConditionalBranchState val = new ConditionalBranchState(DecisionState);
			MoveState[] array4 = array3;
			foreach (MoveState val2 in array4)
			{
				val2.FollowUpState = (MonsterState)(object)val;
			}
			val.AddState((MonsterState)(object)m.Absorb18, (Func<bool>)(() => self.Phase == 1 && m.Absorbing));
			val.AddState((MonsterState)(object)m.Inflate, (Func<bool>)(() => m.Destructing && ((MonsterModel)self).Creature.GetPowerAmount<CellSelfDestructPower>() > 1));
			val.AddState((MonsterState)(object)m.Blast, (Func<bool>)(() => m.Destructing));
			val.AddState((MonsterState)(object)m.PushedBack, (Func<bool>)(() => self.Phase == 3 && m.Stunned));
			val.AddState((MonsterState)(object)m.SolarRelease, (Func<bool>)(() => self.Phase == 3 && m.Charging));
			val.AddState((MonsterState)(object)m.CellGames, (Func<bool>)(() => self.Phase == 2 && !m.Summoned));
			val.AddState((MonsterState)(object)m.Watch, (Func<bool>)(() => self.Phase == 2 && JuniorsAlive(self)));
			val.AddState((MonsterState)(object)m.SemiKame, (Func<bool>)(() => self.Phase == 1 && m.Cycle % 3 == 0));
			val.AddState((MonsterState)(object)m.TailDrain, (Func<bool>)(() => self.Phase == 1 && m.Cycle % 3 == 1));
			val.AddState((MonsterState)(object)m.SolarFlare, (Func<bool>)(() => self.Phase == 1));
			val.AddState((MonsterState)(object)m.BigBang, (Func<bool>)(() => self.Phase == 2 && m.Cycle % 4 == 0));
			val.AddState((MonsterState)(object)m.Impact, (Func<bool>)(() => self.Phase == 2 && m.Cycle % 4 == 1 && self.GetBigBangPower() != null));
			val.AddState((MonsterState)(object)m.Piercing, (Func<bool>)(() => self.Phase == 2 && m.Cycle % 4 <= 2));
			val.AddState((MonsterState)(object)m.Kame, (Func<bool>)(() => self.Phase == 2));
			val.AddState((MonsterState)(object)m.Finger, (Func<bool>)(() => m.Cycle % 2 == 0));
			MoveState solarStart = m.SolarStart;
			val.AddState((MonsterState)(object)solarStart, () => true);
			MonsterState[] array5 = (MonsterState[])(object)new MonsterState[array3.Length + 1];
			array5[0] = (MonsterState)(object)val;
			Array.Copy(array3, 0, array5, 1, array3.Length);
			return new MonsterMoveStateMachine((IEnumerable<MonsterState>)array5, (MonsterState)(object)val);
		}

		private static async Task SemiKamehameha(CellBoss self)
		{
			Mind m = MindOf(self);
			VegetaCellVoice.Say(((MonsterModel)self).Creature, "semi_kamehameha");
			VegetaKiSfx.Play(((MonsterModel)self).Creature, "cell_semi_kamehameha");
			float due = VegetaCellSemiMoves.Kamehameha(((MonsterModel)self).Creature, self.LivingPlayerCreatures());
			await Cmd.CustomScaledWait(due, due, false, default(CancellationToken));
			await VegetaFinalExplosionVfx.Attack(self, CellBoss.SemiKamehamehaDamage, 1, "vfx/vfx_starry_impact", null, false);
			m.Cycle++;
		}

		private static async Task TailDrain(CellBoss self)
		{
			Mind m = MindOf(self);
			Creature boss = ((MonsterModel)self).Creature;
			VegetaCellVoice.Say(boss, "tail_drain");
			List<Creature> prey = Players(self);
			VegetaKiSfx.Play(boss, "cell_tail_drain");
			float stab = VegetaCellSemiMoves.TailDrain(boss, (prey.Count > 0) ? prey[0] : null);
			await Cmd.CustomScaledWait(stab, stab, false, default(CancellationToken));
			await VegetaFinalExplosionVfx.Attack(self, CellBoss.TailDrainDamage, 2, "vfx/vfx_attack_blunt", null, false);
			foreach (Creature item in Players(self))
			{
				VegetaCellMoveEffects.TailDrain(boss, item);
			}
			m.Cycle++;
		}

		private static async Task SolarFlare(CellBoss self)
		{
			Mind m = MindOf(self);
			Creature boss = ((MonsterModel)self).Creature;
			VegetaCellVoice.Say(boss, "solar_flare");
			VegetaKiSfx.Play(boss, "cell_solar_flare");
			VegetaCellSemiMoves.SolarFlare(boss);
			await Cmd.CustomScaledWait(0.6f, 0.6f, false, default(CancellationToken));
			VegetaCellMoveEffects.SolarFlare(boss);
			List<Creature> foes = Players(self);
			if (foes.Count > 0)
			{
				await VegetaPowerCmd.Apply<WeakPower>((IEnumerable<Creature>)foes, 2m, boss, (CardModel)null, false);
			}
			await CreatureCmd.GainBlock(boss, 15m, (ValueProp)8, (CardPlay)null, false);
			await VegetaPowerCmd.Apply<StrengthPower>(boss, 3m, boss, (CardModel)null, false);
			m.Cycle++;
		}

		private static async Task ShedForm(CellBoss self)
		{
			Creature boss = ((MonsterModel)self).Creature;
			await VegetaCellMind.WithdrawSummons(self);
			if (boss.Block > 0)
			{
				await VegetaBetaCompat.LoseBlock((PlayerChoiceContext)new BlockingPlayerChoiceContext(), boss, boss.Block);
			}
			await VegetaCellMind.ClearPhasePowers(self);
			CellBossVisuals.ClearBigBangTarget();
		}

		private static async Task BecomePerfect(CellBoss self)
		{
			Mind m = MindOf(self);
			float up = VegetaCellHurt.GetUp(((MonsterModel)self).Creature);
			if (up > 0f)
			{
				await Wait(up);
			}
			VegetaCellVoice.Say(((MonsterModel)self).Creature, "absorb_18");
			m.Absorbing = false;
			self.PhaseTransitionPending = false;
			await ShedForm(self);
			Creature boss = ((MonsterModel)self).Creature;
			float swap = VegetaCellAbsorb18.Play(boss);
			VegetaKiSfx.Play(boss, "cell_absorb_18");
			ulong began = Time.GetTicksMsec();
			self.Phase = 2;
			m.Cycle = 0;
			await VegetaCellMind.SetPhaseHp(self, CellBoss.PerfectHp);
			await VegetaPowerCmd.Apply<CellJuniorsGuardPower>(boss, 1m, boss, (CardModel)null, false);
			if (swap > 0f)
			{
				float left = swap + 0.05f - (float)(Time.GetTicksMsec() - began) / 1000f;
				if (left > 0f)
				{
					await Wait(left);
				}
				CellBossVisuals.SetPhase(boss, 2, false);
			}
			else
			{
				CellBossVisuals.SetPhase(boss, 2);
				CellBossVisuals.PlayTransformationFlash(boss, 2);
			}
		}

		private static async Task CellGames(CellBoss self)
		{
			Mind m = MindOf(self);
			m.Summoned = true;
			Creature boss = ((MonsterModel)self).Creature;
			VegetaCellVoice.Say(boss, "cell_games");
			CellBossVisuals.PlayCastMotion(boss, new Color(0.35f, 1.4f, 0.5f, 1f));
			VegetaCellPerfectMoves.CellGames(boss);
			VegetaKiSfx.Play(boss, "cell_juniors_arrive");
			List<Creature> joined = new List<Creature>();
			foreach (string slot in JuniorSlots)
			{
				joined.Add(await CreatureCmd.Add<CellJunior>(((MonsterModel)self).CombatState, slot));
			}
			foreach (Creature item in joined)
			{
				if (item != null)
				{
					CellBossVisuals.PlaySummonEffect(item);
				}
			}
		}

		private static async Task WatchTheShow(CellBoss self)
		{
			Mind m = MindOf(self);
			Creature boss = ((MonsterModel)self).Creature;
			VegetaCellVoice.Say(boss, "watch");
			CellBossVisuals.PlayCastMotion(boss, new Color(0.6f, 1.45f, 0.4f, 1f));
			VegetaCellPerfectMoves.WatchTheShow(boss);
			CellJuniorsGuardPower guard = boss.GetPower<CellJuniorsGuardPower>();
			if (guard != null)
			{
				guard.FlashNow();
			}
			await VegetaPowerCmd.Apply<StrengthPower>(boss, 2m, boss, (CardModel)null, false);
			m.Watched += 2;
		}

		private static async Task EndWatch(CellBoss self)
		{
			Mind m = MindOf(self);
			if (self.Phase == 2 && m.Summoned && !m.WatchOver && !m.Destructing)
			{
				m.WatchOver = true;
				Creature boss = ((MonsterModel)self).Creature;
				await PowerCmd.Remove<CellJuniorsGuardPower>(boss);
				if (m.Watched > 0)
				{
					self.FullPowerStrengthRemaining = m.Watched;
					await VegetaPowerCmd.Apply<CellFullPowerSurgePower>(boss, (decimal)m.Watched, boss, (CardModel)null, false);
					VegetaCellFullPower.Play(boss);
					VegetaCellVoice.Say(boss, "full_power_shout");
					VegetaKiSfx.Play(boss, "cell_full_power");
				}
				if (((MonsterModel)self).NextMove == m.Watch)
				{
					((MonsterModel)self).SetMoveImmediate(m.BigBang, true);
				}
			}
		}

		private static async Task MarkBigBang(CellBoss self)
		{
			Mind m = MindOf(self);
			Creature boss = ((MonsterModel)self).Creature;
			IReadOnlyList<Player> seats = ((MonsterModel)self).CombatState.Players;
			List<int> living = new List<int>();
			for (int i = 0; i < seats.Count; i++)
			{
				if (seats[i].Creature.IsAlive)
				{
					living.Add(i);
				}
			}
			m.Cycle++;
			if (living.Count != 0)
			{
				int seat = living[m.Marks % living.Count];
				m.Marks++;
				m.BigBangShown = -1;
				VegetaCellVoice.Say(boss, "big_bang");
				await VegetaPowerCmd.Apply((PowerModel)(object)(CellBigBangAttackPower)(object)((PowerModel)ModelDb.Power<CellBigBangAttackPower>()).ToMutable(0), boss, 1m, boss, null);
				CellBigBangAttackPower disc = self.GetBigBangPower();
				if (disc != null)
				{
					disc.SetProgress(seat, 0, 1);
				}
				CellBossVisuals.PlayCastMotion(boss, new Color(0.45f, 1.25f, 1.1f, 1f));
				VegetaKiSfx.Play(boss, "cell_big_bang");
				VegetaCellOrbHold.Begin(self);
				await Wait(1.40f);
				CellBossVisuals.SyncBigBangTarget(self);
			}
		}

		// he stands there with the orb exactly while Impact is what he does next (or the marking itself still runs): not stunned, not broken, not dead
		internal static bool ChargesBigBang(CellBoss self)
		{
			Creature me = ((MonsterModel)self).Creature;
			MoveState next = ((MonsterModel)self).NextMove;
			return me != null && me.IsAlive && self.Phase == 2 && !self.PhaseTransitionPending && !MindOf(self).Destructing && self.IsBigBangPending
				&& next != null && (next.Id == "BIG_BANG_ATTACK" || next.Id == "BIG_BANG_IMPACT");
		}

		private static Player Marked(CellBoss self)
		{
			CellBigBangAttackPower bigBangPower = self.GetBigBangPower();
			IReadOnlyList<Player> players = ((MonsterModel)self).CombatState.Players;
			if (bigBangPower != null && bigBangPower.TargetIndex < players.Count && players[bigBangPower.TargetIndex].Creature.IsAlive)
			{
				return players[bigBangPower.TargetIndex];
			}
			foreach (Player item in players)
			{
				if (item.Creature.IsAlive)
				{
					return item;
				}
			}
			return null;
		}

		private static int HandSize(Player p, ICombatState fight)
		{
			PlayerCombatState val = ((p == null) ? null : p.PlayerCombatState);
			if (val == null || val.Hand == null)
			{
				return 0;
			}
			if (fight == null || fight.CurrentSide != CombatSide.Player)
			{
				return val.Hand.Cards.Count;
			}
			bool flush = MegaCrit.Sts2.Core.Hooks.Hook.ShouldFlush(fight, p);
			int kept = 0;
			foreach (CardModel card in val.Hand.Cards)
			{
				if (card.HasTurnEndInHandEffect || (card.Keywords.Contains(CardKeyword.Ethereal) && MegaCrit.Sts2.Core.Hooks.Hook.ShouldEtherealTrigger(fight, card))) { continue; }
				if (!flush || card.ShouldRetainThisTurn) { kept++; }
			}
			return kept;
		}

		public static int ImpactDamage(CellBoss self)
		{
			try
			{
				return CellBoss.BigBangDamage + 5 * HandSize(Marked(self), ((MonsterModel)self).CombatState);
			}
			catch (Exception __caught1) { VegetaMod.VegetaCode.Characters.VegetaLog.Caught(__caught1, "VegetaCellBossBrain");
				return CellBoss.BigBangDamage;
			}
		}

		private static decimal ImpactIntent(CellBoss self)
		{
			int damage = ImpactDamage(self);
			try
			{
				CellBigBangAttackPower disc = self.GetBigBangPower();
				if (disc != null)
				{
					Mind m = MindOf(self);
					int shown = ShownImpactDamage(self);
					if (shown != m.BigBangShown)
					{
						m.BigBangShown = shown;
						if (s_redrawAmount == null)
						{
							s_redrawAmount = VegetaGameInternals.PowerDisplayAmountChanged;
						}
						if (s_redrawAmount != null)
						{
							s_redrawAmount.Invoke(disc, null);
						}
					}
				}
			}
			catch (Exception ex)
			{
				GD.PrintErr("[Vegeta][Cell] Big Bang icon redraw skipped: " + ex.Message);
			}
			return (decimal)damage;
		}

		public static int ShownImpactDamage(CellBoss self)
		{
			int num = ImpactDamage(self);
			try
			{
				Player val = Marked(self);
				if (val == null || val.Creature == null)
				{
					return num;
				}
				IEnumerable<AbstractModel> enumerable = default(IEnumerable<AbstractModel>);
				decimal num2 = VegetaBetaCompat.ModifyDamage(val.RunState, ((MonsterModel)self).CombatState, val.Creature, ((MonsterModel)self).Creature, (decimal)num, (ValueProp)8, (CardModel)null, (ModifyDamageHookType)14, (CardPreviewMode)0, out enumerable);
				return Math.Max(0, (int)num2);
			}
			catch (Exception __caught2) { VegetaMod.VegetaCode.Characters.VegetaLog.Caught(__caught2, "VegetaCellBossBrain");
				return num;
			}
		}

		// what Solar Kamehameha does to the player who is looking, as on his icon
		public static int ShownSolarDamage(Creature boss)
		{
			try
			{
				Player me = LocalContext.GetMe(boss.CombatState.Players);
				if (me == null || me.Creature == null)
				{
					return CellBoss.SolarKamehamehaDamage;
				}
				IEnumerable<AbstractModel> used = default(IEnumerable<AbstractModel>);
				return Math.Max(0, (int)VegetaBetaCompat.ModifyDamage(me.RunState, boss.CombatState, me.Creature, boss, (decimal)CellBoss.SolarKamehamehaDamage, (ValueProp)8, (CardModel)null, (ModifyDamageHookType)14, (CardPreviewMode)0, out used));
			}
			catch (Exception ex) { VegetaMod.VegetaCode.Characters.VegetaLog.Caught(ex, "VegetaCellBossBrain");
				return CellBoss.SolarKamehamehaDamage;
			}
		}

		private static async Task BigBangImpact(CellBoss self)
		{
			Mind m = MindOf(self);
			Creature boss = ((MonsterModel)self).Creature;
			Player target = Marked(self);
			int amount = ImpactDamage(self);
			CellBossVisuals.ClearBigBangTarget();
			m.Cycle++;
			if (target != null)
			{
				VegetaCellVoice.Say(boss, "big_bang_impact");
				VegetaKiSfx.Play(boss, "cell_big_bang_impact");
				VegetaCellPerfectMoves.BigBangImpact(boss, target.Creature);
				await Wait(0.8f);
				await CreatureCmd.Damage((PlayerChoiceContext)new BlockingPlayerChoiceContext(), target.Creature, (decimal)amount, (ValueProp)8, boss);
			}
			await PowerCmd.Remove<CellBigBangAttackPower>(boss);
			await VegetaCellMoves.FinishFullPowerMove(self);
		}

		private static async Task PiercingBeam(CellBoss self)
		{
			Mind m = MindOf(self);
			VegetaCellVoice.Say(((MonsterModel)self).Creature, "special_beam_cannon");
			List<Creature> foes = Players(self);
			VegetaKiSfx.Play(((MonsterModel)self).Creature, "cell_special_beam_cannon");
			float due = VegetaCellPerfectMoves.SpecialBeamCannon(((MonsterModel)self).Creature, (foes.Count > 0) ? foes[0] : null);
			await Wait(due);
			AttackCommand shot = DamageCmd.Attack((decimal)CellBoss.SpecialBeamCannonDamage).WithHitCount(1);
			shot = shot.FromMonster((MonsterModel)(object)self).WithNoAttackerAnim().WithHitFx((string)null, (string)null, (string)null);
			shot = shot.WithHitVfxNode(VegetaCellMoves.ResolveHitVfx(self, "vfx/vfx_attack_lightning"));
			Pierce(shot);
			await shot.Execute((PlayerChoiceContext)null);
			m.Cycle++;
			await VegetaCellMoves.FinishFullPowerMove(self);
		}

		private static void Pierce(AttackCommand shot)
		{
			if (s_setProps == null)
			{
				s_setProps = VegetaGameInternals.AttackDamagePropsSetter;
			}
			if (s_setProps == null)
			{
				GD.PrintErr("[Vegeta][Cell] Piercing Special Beam Cannon: no DamageProps setter");
				return;
			}
			s_setProps.Invoke(shot, new object[1] { (object)(ValueProp)(shot.DamageProps | (ValueProp)2) });
		}

		private static async Task PerfectKamehameha(CellBoss self)
		{
			Mind m = MindOf(self);
			VegetaCellVoice.Say(((MonsterModel)self).Creature, "kamehameha");
			VegetaKiSfx.Play(((MonsterModel)self).Creature, "cell_perfect_kamehameha");
			float due = VegetaStripBeams.CellKamehameha(((MonsterModel)self).Creature, self.LivingPlayerCreatures());
			await Cmd.CustomScaledWait(due, due, false, default(CancellationToken));
			await VegetaFinalExplosionVfx.Attack(self, CellBoss.KamehamehaDamage, 1, "vfx/vfx_starry_impact", null, false);
			m.Cycle++;
			await VegetaCellMoves.FinishFullPowerMove(self);
		}

		private static async Task StartSelfDestruct(CellBoss self, bool ownTurn)
		{
			Mind m = MindOf(self);
			if (!m.Destructing)
			{
				m.Destructing = true;
				self.PhaseTransitionPending = false;
				await ShedForm(self);
				Creature boss = ((MonsterModel)self).Creature;
				boss.HpDisplay = (HpDisplay)2;
				await CreatureCmd.SetMaxAndCurrentHp(boss, 999999999m);
				if (ownTurn)
				{
					// beaten at the start of his own turn: this turn he swells (InflateTurn), the next one he explodes
					await VegetaPowerCmd.Apply<CellSelfDestructPower>(boss, 2m, boss, (CardModel)null, false);
					((MonsterModel)self).SetMoveImmediate(m.Inflate, true);
					return;
				}
				await VegetaPowerCmd.Apply<CellSelfDestructPower>(boss, 1m, boss, (CardModel)null, false);
				VegetaCellVoice.Say(boss, "self_destruct_1");
				VegetaCellMoveEffects.Inflate(boss, 2);
				VegetaKiSfx.Play(boss, "cell_swell");
				((MonsterModel)self).SetMoveImmediate(m.Blast, true);
			}
		}

		private static async Task InflateTurn(CellBoss self)
		{
			Creature boss = ((MonsterModel)self).Creature;
			CellSelfDestructPower power = boss.GetPower<CellSelfDestructPower>();
			VegetaCellVoice.Say(boss, "self_destruct_1");
			VegetaCellMoveEffects.Inflate(boss, 2);
			VegetaKiSfx.Play(boss, "cell_swell");
			if (power != null)
			{
				await PowerCmd.Decrement((PowerModel)(object)power);
			}
			await Wait(0.8f);
		}

		private static async Task Explode(CellBoss self)
		{
			Mind m = MindOf(self);
			Creature boss = ((MonsterModel)self).Creature;
			await VegetaCellVoice.Finish("self_destruct_1", VegetaMod.VegetaCode.Helpers.VegetaVoiceLanguage.Japanese ? 3.6f : 4.3f);
			VegetaKiSfx.Play(boss, "cell_self_destruct");
			VegetaCellMoveEffects.Explode(boss);
			VegetaCellVoice.Say(boss, "explosion");
			await Wait(0.15f);
			List<Creature> foes = Players(self);
			if (foes.Count > 0)
			{
				await CreatureCmd.Damage((PlayerChoiceContext)new BlockingPlayerChoiceContext(), (IEnumerable<Creature>)foes, 55m, (ValueProp)8, boss);
			}
			await PowerCmd.Remove<CellSelfDestructPower>(boss);
			await Wait(0.6f);
			self.Phase = 3;
			m.Cycle = 0;
			m.Destructing = false;
			boss.HpDisplay = (HpDisplay)0;
			await VegetaCellMind.SetPhaseHp(self, CellBoss.SuperPerfectHp);
			await VegetaPowerCmd.Apply<CellRegenerationPower>(boss, 15m, boss, (CardModel)null, false);
			await VegetaPowerCmd.Apply<CellAdaptationPower>(boss, 1m, boss, (CardModel)null, false);
			CellBossVisuals.SetPhase(boss, 3, false);
			VegetaCellMoveEffects.Reform(boss);
			VegetaKiSfx.PlayOn(boss, "cell_reform", 1);
			VegetaCellVoice.SayAfter(boss, "reform", "explosion");
		}

		private static async Task FingerBeam(CellBoss self)
		{
			Mind m = MindOf(self);
			VegetaCellVoice.Say(((MonsterModel)self).Creature, "finger_beam");
			List<Creature> foes = Players(self);
			VegetaKiSfx.Play(((MonsterModel)self).Creature, "cell_finger_beam");
			float due = VegetaCellPerfectMoves.FingerBeam(((MonsterModel)self).Creature, (foes.Count > 0) ? foes[0] : null);
			await Wait(due);
			await VegetaFinalExplosionVfx.Attack(self, CellBoss.FingerBeamDamage, 2, "vfx/vfx_attack_lightning", null, false);
			m.Cycle++;
		}

		private static async Task ChargeSolar(CellBoss self)
		{
			Mind m = MindOf(self);
			Creature boss = ((MonsterModel)self).Creature;
			VegetaCellVoice.Say(boss, "solar_charge");
			VegetaKiSfx.Play(boss, "cell_solar_charge");
			m.Cycle++;
			await CreatureCmd.GainBlock(boss, 25m, (ValueProp)8, (CardPlay)null, false);
			await VegetaPowerCmd.Apply<StrengthPower>(boss, 4m, boss, (CardModel)null, false);
			await VegetaPowerCmd.Apply((PowerModel)(object)(CellBeamStrugglePower)(object)((PowerModel)ModelDb.Power<CellBeamStrugglePower>()).ToMutable(0), boss, 1m, boss, null);
			CellBeamStrugglePower charge = self.GetSolarKamehamehaPower();
			if (charge != null)
			{
				charge.SetProgress(1, 0, PushTarget(self));
			}
			m.Charging = true;
			m.Pushes = 0;
			VegetaCellSolarKamehamehaBeam.PlayCharge(boss, 1);
		}

		private static async Task ReleaseSolar(CellBoss self, IReadOnlyList<Creature> targets)
		{
			Mind m = MindOf(self);
			if (!m.Charging) { return; }   // pushed back: there is nothing left to fire
			VegetaCellVoice.Say(((MonsterModel)self).Creature, "solar_kamehameha");
			VegetaKiSfx.Play(((MonsterModel)self).Creature, "cell_solar_release");
			m.Charging = false;
			await self.SolarKamehamehaDetonate(targets);
		}

		private static Task Recover(CellBoss self)
		{
			MindOf(self).Stunned = false;
			return Task.CompletedTask;
		}

		private static async Task Push(CellBoss self, CardPlay play)
		{
			Mind m = MindOf(self);
			CardModel card = ((play == null) ? null : play.Card);
			if (self.Phase != 3 || !m.Charging || card == null || (int)card.Type != 1 || card.Owner == null)
			{
				return;
			}
			CellBeamStrugglePower charge = self.GetSolarKamehamehaPower();
			if (charge == null)
			{
				m.Charging = false;
				return;
			}
			m.Pushes++;
			await CheckPush(self);
		}

		private static async Task CheckPush(CellBoss self)
		{
			Mind m = MindOf(self);
			CellBeamStrugglePower charge = self.GetSolarKamehamehaPower();
			if (self.Phase != 3 || !m.Charging || charge == null || Players(self).Count == 0 || !((MonsterModel)self).Creature.IsAlive)
			{
				return;
			}
			int need = PushTarget(self);
			charge.SetProgress(1, m.Pushes, need);
			if (m.Pushes >= need)
			{
				m.Charging = false;
				m.Stunned = true;
				Creature boss = ((MonsterModel)self).Creature;
				VegetaCellMoveEffects.PushBack(boss, self.LivingPlayerCreatures());
				VegetaCellVoice.Say(boss, "pushed_back");
				await Wait(1f);
				await PowerCmd.Remove<CellBeamStrugglePower>(boss);
				await CreatureCmd.Damage((PlayerChoiceContext)new BlockingPlayerChoiceContext(), boss, 40m, (ValueProp)4, (Creature)null);
				if (boss.IsAlive && ((MonsterModel)self).MoveStateMachine != null)
				{
					((MonsterModel)self).SetMoveImmediate(m.PushedBack, true);
				}
			}
		}

		public static int BigBangDisplay(CellBigBangAttackPower power)
		{
			try
			{
				CellBoss cellBoss = ((((PowerModel)power).Owner == null) ? null : (((PowerModel)power).Owner.Monster as CellBoss));
				return (cellBoss != null) ? ShownImpactDamage(cellBoss) : 0;
			}
			catch (Exception __caught3) { VegetaMod.VegetaCode.Characters.VegetaLog.Caught(__caught3, "VegetaCellBossBrain");
				return 0;
			}
		}

		public static int SolarDisplay(CellBeamStrugglePower power)
		{
			return power.Damage;
		}

		public static async Task AfterAddedToRoom(CellBoss self)
		{
			await self.BaseAfterAddedToRoom();
			Creature me = ((MonsterModel)self).Creature;
			VegetaMod.VegetaCode.Characters.VegetaIdle.Enemy(me);
			VegetaCellVoice.Say(me, "intro");
			await VegetaPowerCmd.Apply<CellAbsorptionPower>(me, 1m, me, (CardModel)null, false);
		}

		public static Task AfterSideTurnStart(CellBoss self, CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
		{
			if (combatState != ((MonsterModel)self).CombatState)
			{
				return Task.CompletedTask;
			}
			if (!MindOf(self).Destructing)
			{
				CellBossVisuals.SetPhase(((MonsterModel)self).Creature, self.Phase, false);
			}
			CellBossVisuals.EnsureBreathing(((MonsterModel)self).Creature, 3.5f);
			CellBossVisuals.SyncBigBangTarget(self);
			return Task.CompletedTask;
		}

		public static async Task AfterSideTurnStartLate(CellBoss self, CombatSide side, ICombatState combatState)
		{
			if (combatState != ((MonsterModel)self).CombatState || !self.PhaseTransitionPending || !((MonsterModel)self).Creature.IsAlive)
			{
				return;
			}
			bool ownTurn = side == CombatSide.Enemy;
			if (ownTurn && self.Phase == 1 && !MindOf(self).Absorbing)
			{
				await Wait(VegetaCellHurt.FallSeconds);   // he is still falling
			}
			await ResolvePendingAtActionBoundary(self, ownTurn);
		}

		private static bool Unkillable(CellBoss self, Creature who)
		{
			if (who == ((MonsterModel)self).Creature)
			{
				return self.Phase < 3;
			}
			return false;
		}

		public static decimal ModifyHpLostAfterOsty(CellBoss self, Creature target, decimal amount, ValueProp props, Creature dealer, CardModel cardSource)
		{
			if (target != ((MonsterModel)self).Creature)
			{
				return amount;
			}
			if (MindOf(self).Destructing)
			{
				return 0m;
			}
			if (!Unkillable(self, target))
			{
				return amount;
			}
			if (self.PhaseTransitionPending)
			{
				return 0m;
			}
			int num = Math.Max(0, ((MonsterModel)self).Creature.CurrentHp - 1);
			return Math.Min(amount, num);
		}

		public static Task AfterCurrentHpChanged(CellBoss self, Creature creature, decimal delta)
		{
			if (creature != null && creature.IsPlayer && delta > 0m) { MindOf(self).Fallen.Remove(creature); }
			if (Unkillable(self, creature) && delta < 0m && ((MonsterModel)self).Creature.CurrentHp <= 1)
			{
				self.PhaseTransitionPending = true;
			}
			if (creature != null && delta < 0m && creature.CurrentHp <= 0 && creature.Monster is CellJuniorBase)
			{
				VegetaCellJrPoses.Hit(creature, true);
			}
			if (creature != null && delta < 0m && creature.CurrentHp <= 0 && creature == ((MonsterModel)self).Creature && self.Phase >= 3)
			{
				VegetaCellHurt.Fall(creature);
			}
			if (creature != null && creature.IsPlayer && delta > 0m && creature.CurrentHp == delta)
			{
				return CheckPush(self);
			}
			return Task.CompletedTask;
		}

		public static bool ShouldDie(CellBoss self, Creature creature)
		{
			if (creature == ((MonsterModel)self).Creature)
			{
				return self.Phase >= 3;
			}
			return true;
		}

		public static async Task AfterPreventingDeath(CellBoss self, Creature creature)
		{
			if (Unkillable(self, creature))
			{
				self.PhaseTransitionPending = true;
				if (((MonsterModel)self).Creature.CurrentHp <= 0)
				{
					await CreatureCmd.SetCurrentHp(((MonsterModel)self).Creature, 1m);
				}
				await ResolvePendingAtActionBoundary(self);
			}
		}

		public static async Task AfterCardPlayedLate(CellBoss self, PlayerChoiceContext choiceContext, CardPlay cardPlay)
		{
			await Push(self, cardPlay);
			await ResolvePendingAtActionBoundary(self);
		}

		public static async Task AfterAttack(CellBoss self, PlayerChoiceContext choiceContext, AttackCommand command)
		{
			if (!(command.ModelSource is CardModel) && command.Attacker != ((MonsterModel)self).Creature)
			{
				await ResolvePendingAtActionBoundary(self);
			}
		}

		public static async Task AfterPotionUsed(CellBoss self, PotionModel potion, Creature target)
		{
			await ResolvePendingAtActionBoundary(self);
		}

		public static async Task AfterSideTurnEnd(CellBoss self, PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
		{
			await ResolvePendingAtActionBoundary(self);
		}

		public static Task AfterDamageReceivedLate(CellBoss self, PlayerChoiceContext choiceContext, Creature target, DamageResult result, ValueProp props, Creature dealer, CardModel cardSource)
		{
			if (VegetaMod.VegetaCode.Presentation.VegetaHitMoment.Seen(result)) { return Task.CompletedTask; }
			if (target != null && target == ((MonsterModel)self).Creature && result != null)
			{
				VegetaCellHurt.Hit(target, result.UnblockedDamage, self.PhaseTransitionPending);
			}
			else if (target != null && result != null && target.Monster is CellJuniorBase && result.UnblockedDamage > 0 && target.IsAlive)
			{
				VegetaCellJrPoses.Hit(target, false);
			}
			return Task.CompletedTask;
		}

		public static async Task AfterDeath(CellBoss self, PlayerChoiceContext choiceContext, Creature creature, bool wasRemovalPrevented, float deathAnimLength)
		{
			if (creature != null && creature.IsPlayer)
			{
				if (wasRemovalPrevented) { MindOf(self).Fallen.Remove(creature); } else { MindOf(self).Fallen.Add(creature); }
			}
			if (!wasRemovalPrevented && creature != null)
			{
				if (creature == ((MonsterModel)self).Creature)
				{
					VegetaCellVoice.SayDetached("defeat");
				}
				else if (creature.IsPlayer && ((MonsterModel)self).Creature.IsAlive && Players(self).Count == 0)
				{
					if (((MonsterModel)self).CombatState.Players.All(p => p.Creature.IsDead && MindOf(self).Fallen.Contains(p.Creature)))
					{
						VegetaCellVoice.SayDetached("victory");
					}
				}
				else if (creature.IsPlayer)
				{
					await CheckPush(self);
				}
				else if (creature.Monster is CellJuniorBase && !JuniorsAlive(self))
				{
					await EndWatch(self);
				}
			}
		}

		public static async Task ResolvePendingAtActionBoundary(CellBoss self, bool ownTurn = false)
		{
			if (!CombatManager.Instance.IsInProgress || !self.PhaseTransitionPending)
			{
				return;
			}
			Mind m = MindOf(self);
			if (self.Phase == 1)
			{
				if (!m.Absorbing)
				{
					m.Absorbing = true;
					await VegetaCellMind.WithdrawSummons(self);
					((MonsterModel)self).SetMoveImmediate(m.Absorb18, true);
				}
			}
			else if (self.Phase == 2)
			{
				await StartSelfDestruct(self, ownTurn);
			}
		}
	}
}
