using System;
using VegetaMod.VegetaCode.Compatibility;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Combat.History;
using MegaCrit.Sts2.Core.Combat.History.Entries;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Vfx.Utilities;
using MegaCrit.Sts2.Core.ValueProps;
using VegetaMod.VegetaCode.Characters;
using VegetaMod.VegetaCode.Presentation;
using VegetaMod.VegetaCode.Patches;

namespace VegetaMod.VegetaCode.Cards.Token
{
	public class VegetaGogetaStardustBreaker : VegetaGogetaCard
	{
		private sealed class Sphere
		{
			public Vector2 Hand;

			// Vegito's Big Bang Flash has its own animation (VegetaVegitoMoves) and none of this.
			private Vector2 _palm;

			private float _lean;

			private bool _held;

			private Vector2 _pos;

			private Node _layer;

			private const float Full = 0.62f, Unit = 66f;   // _size when full; the ball's radius then, in screen units

			private Sprite2D _ball;

			private ShaderMaterial _paint;

			private VegetaMod.VegetaCode.Presentation.VegetaKiPen _gather, _tail;

			private float _unit = 1f;

			private float _time;

			public float Time { get { return _time; } }

			public float Scale { get { return _unit; } }

			private float _size;

			private float _grow;

			public static Sphere Make(Creature me, Texture2D raised)
			{
				try
				{
					Node val = Layer();
					Sprite2D val2 = ModelOf(me);
					if (val == null || val2 == null || val2.Texture == null)
					{
						return null;
					}
					Rect2 rect = val2.GetRect();
					Vector2 val3 = ((Node2D)val2).ToGlobal(new Vector2(rect.GetCenter().X, rect.Position.Y));
					Sphere sphere = new Sphere();
					sphere._layer = val;
					sphere.Hand = val3 + new Vector2(16f, -50f);
					sphere._unit = VegetaMod.VegetaCode.Presentation.VegetaKiScene.Unit(val2);
					if (raised != null)
					{
						bool fourth = raised.ResourcePath.Contains("_ssj4_");
						sphere._held = true;
						sphere._palm = fourth ? OnPicture(val2, raised, 862f, 112f) : OnPicture(val2, raised, 692f, 285f);
						sphere._lean = (fourth ? 18f : 22f) * (val2.FlipH ? -1f : 1f) * sphere._unit;
						sphere.Hand = sphere._palm;
					}
					sphere._pos = sphere.Hand;
					sphere._tail = new VegetaMod.VegetaCode.Presentation.VegetaKiPen(val, "VegetaStardustTail", 46);
					sphere._gather = new VegetaMod.VegetaCode.Presentation.VegetaKiPen(val, "VegetaStardustGather", 46);
					sphere._paint = VegetaMod.VegetaCode.Presentation.VegetaChargeOrb.Paint(VegetaMod.VegetaCode.Presentation.VegetaKiBall.White, 1f);
					sphere._paint.SetShaderParameter("rainbow", 1f);
					sphere._ball = VegetaMod.VegetaCode.Presentation.VegetaChargeOrb.Make("VegetaStardustBall", sphere._paint);
					((CanvasItem)sphere._ball).ZIndex = 47;
					GodotTreeExtensions.AddChildSafely(val, (Node)(object)sphere._ball);
					Tween val4 = val.CreateTween();
					val4.TweenMethod(Callable.From<float>((Action<float>)sphere.ChargeStep), (Variant)(0f), (Variant)(0.55f), 0.550000011920929);
					return sphere;
				}
				catch (Exception ex)
				{
					GD.PrintErr("[Vegeta] Stardust Breaker charge fx skipped: " + ex.Message);
					return null;
				}
			}

			private void ChargeStep(float t)
			{
				_grow = EaseOut(t / 0.55f);
				_size = 0.62f * (0.15f + 0.85f * _grow);
				if (_held)
				{
					float k = _size / Full * (1f + 0.06f * Mathf.Sin(t * 18f));   // as large as Draw makes it
					Hand = _palm + new Vector2(_lean * k, -0.97f * Unit * k);
				}
				if (_gather.Alive) { VegetaMod.VegetaCode.Presentation.VegetaKiGogetaFx.StardustGather(_gather, Hand, _unit, t); }
				Draw(t, Hand, 1f);
			}

			private static bool Valid(Node n)
			{
				if (n != null)
				{
					return GodotObject.IsInstanceValid((GodotObject)(object)n);
				}
				return false;
			}

			private void Draw(float t, Vector2 pos, float shrink)
			{
				_time = t;
				_pos = pos;
				float num = _size * shrink * (1f + 0.06f * Mathf.Sin(t * 18f));
				if (Valid((Node)(object)_ball) && ((Node)_ball).IsInsideTree())
				{
					((CanvasItem)_ball).Visible = num > 0.01f;
					VegetaMod.VegetaCode.Presentation.VegetaChargeOrb.Place(_ball, _paint, pos, Unit, t, num / Full, 1f);
				}
			}

			public void Fling(Vector2 to)
			{
				try
				{
					_gather.Free();
					Vector2 from = _pos;
					float t0 = _time;
					Tween val = _layer.CreateTween();
					val.TweenMethod(Callable.From<float>((Action<float>)delegate(float u)
					{
						Vector2 at = from.Lerp(to, EaseIn(u));
						Draw(t0 + u * 0.2f, at, 1f);
						if (_tail.Alive) { VegetaMod.VegetaCode.Presentation.VegetaKiGogetaFx.StardustTail(_tail, from, at, _unit, u, _time); }
					}), (Variant)(0f), (Variant)(1f), 0.2);
				}
				catch (Exception ex)
				{
					GD.PrintErr("[Vegeta] Stardust Breaker fling fx skipped: " + ex.Message);
				}
			}

			public void Crush()
			{
				try
				{
					_gather.Free();
					float t0 = _time;
					Vector2 at = _pos;
					Tween val = _layer.CreateTween();
					val.TweenMethod(Callable.From<float>((Action<float>)delegate(float u)
					{
						Draw(t0 + u * 0.08f, at, 1f - u);
					}), (Variant)(0f), (Variant)(1f), 0.08);
					val.TweenCallback(Callable.From((Action)Free));
					VegetaMod.VegetaCode.Presentation.VegetaKiGogetaFx.StardustCrush(_layer, _unit, at, t0);
				}
				catch (Exception ex)
				{
					GD.PrintErr("[Vegeta] Stardust Breaker crush fx skipped: " + ex.Message);
				}
			}

			public void Free()
			{
				_gather.Free(); _tail.Free();
				if (Valid((Node)(object)_ball))
				{
					GodotTreeExtensions.QueueFreeSafely((Node)(object)_ball);
				}
			}
		}

		public const string CardId = "VEGETAMOD-VEGETA_GOGETA_STARDUST_BREAKER";

		private static PropertyInfo s_round;

		[SpecialName]
		public override int CanonicalStarCost
		{
			get
			{
				return 3;
			}
		}

		[SpecialName]
		protected override IEnumerable<DynamicVar> CanonicalVars
		{
			get
			{
				return (IEnumerable<DynamicVar>)(object)new DynamicVar[2]
				{
					(DynamicVar)new DamageVar(24m, (ValueProp)8),
					(DynamicVar)new DamageVar("AllDamage", 12m, (ValueProp)8)
				};
			}
		}

		public VegetaGogetaStardustBreaker()
			: base(2, (CardType)1, (TargetType)2)
		{
		}

		protected override void OnUpgrade()
		{
		}

		public override bool TryModifyEnergyCostInCombat(CardModel card, decimal originalCost, out decimal modifiedCost)
		{
			modifiedCost = originalCost;
			if ((object)card != this || originalCost <= 0m || !PunisherDrivePlayedThisTurn())
			{
				return false;
			}
			modifiedCost = Math.Max(0m, originalCost - 1m);
			return true;
		}

		private static int RoundOf(CombatHistoryEntry e)
		{
			if (s_round == null)
			{
				s_round = VegetaGameInternals.CombatHistoryRound;
			}
			if (!(s_round != null))
			{
				return -1;
			}
			return (int)s_round.GetValue(e, null);
		}

		private static int s_seenCount = -1, s_seenRound = -1, s_seenTurn = -1;
		private static object s_seenOwner;
		private static bool s_seenAnswer;

		// the game resets the fight (VegetaFightReset): the history starts again, so the kept answer goes (a new fight could reach the same
		// round and history length)
		public static void ForgetDiscount() { s_seenCount = -1; s_seenRound = -1; s_seenTurn = -1; s_seenOwner = null; s_seenAnswer = false; }

		private bool IsOwnDrive(CombatHistoryEntry entry)
		{
			CardPlayFinishedEntry done = entry as CardPlayFinishedEntry;
			if (done == null || done.CardPlay == null) { return false; }
			CardModel card = done.CardPlay.Card;
			return VegetaFusionCards.IsPunisherDrive(card) && card.Owner == ((CardModel)this).Owner;
		}

		private bool PunisherDrivePlayedThisTurn()
		{
			try
			{
				Creature val = ((((CardModel)this).Owner == null) ? null : ((CardModel)this).Owner.Creature);
				CombatManager instance = CombatManager.Instance;
				ICombatState val2 = ((val == null) ? null : val.CombatState);
				if (instance == null || instance.History == null || val2 == null)
				{
					return false;
				}
				int roundNumber = val2.RoundNumber;
				int turnNumber = ((CardModel)this).Owner.PlayerCombatState == null ? -1 : ((CardModel)this).Owner.PlayerCombatState.TurnNumber;
				IEnumerable<CombatHistoryEntry> entries = instance.History.Entries;
				IList<CombatHistoryEntry> list = entries as IList<CombatHistoryEntry>;
				object owner = ((CardModel)this).Owner;
				if (list != null && list.Count == s_seenCount && roundNumber == s_seenRound && turnNumber == s_seenTurn && owner == s_seenOwner) { return s_seenAnswer; }
				bool found = false;
				if (list != null)
				{
					for (int i = list.Count - 1; i >= 0 && !found; i--)
					{
						CombatHistoryEntry entry = list[i];
						int r = RoundOf(entry);
						if (r < roundNumber) { break; }
						found = r == roundNumber && IsOwnDrive(entry) && entry.HappenedThisTurn(val2);
					}
					s_seenCount = list.Count; s_seenRound = roundNumber; s_seenTurn = turnNumber; s_seenOwner = owner; s_seenAnswer = found;
				}
				else
				{
					foreach (CombatHistoryEntry entry in entries) { if (IsOwnDrive(entry) && entry.HappenedThisTurn(val2)) { found = true; break; } }
				}
				return found;
			}
			catch (Exception __caught1) { VegetaMod.VegetaCode.Characters.VegetaLog.Caught(__caught1, "VegetaGogetaStardustBreaker");
			}
			return false;
		}

		protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
		{
			Creature me = ((((CardModel)this).Owner == null) ? null : ((CardModel)this).Owner.Creature);
			Creature foe = cardPlay.Target;
			if (me == null || ((CardModel)this).CombatState == null)
			{
				return;
			}
			CardModel fling = (CardModel)(object)((CardModel)this).CombatState.CreateCard<VegetaStardustFling>(((CardModel)this).Owner);
			((DynamicVar)fling.DynamicVars.Damage).BaseValue = ((DynamicVar)((CardModel)this).DynamicVars.Damage).BaseValue;
			VegetaMod.VegetaCode.Cards.Token.VegetaChoiceDamage shownHit = fling.DynamicVars.Damage as VegetaMod.VegetaCode.Cards.Token.VegetaChoiceDamage;
			if (shownHit != null) { shownHit.Aimed = foe; }
			CardModel scatter = (CardModel)(object)((CardModel)this).CombatState.CreateCard<VegetaStardustScatter>(((CardModel)this).Owner);
			((DynamicVar)scatter.DynamicVars.Damage).BaseValue = ((CardModel)this).DynamicVars["AllDamage"].BaseValue;
			bool all = await CardSelectCmd.FromChooseACardScreen(choiceContext, (IReadOnlyList<CardModel>)new List<CardModel> { fling, scatter }, ((CardModel)this).Owner, false) == scatter || foe == null || foe.IsDead;
			if (me.IsDead || !VegetaMod.VegetaCode.Powers.VegetaGogetaPower.IsFused(me)) { return; }
			if (foe != null)
			{
				VegetaFormVisuals.RefreshFacingToTarget(me, foe);
			}
			Texture2D[] raise = MovePictures(me, "sb", VegetaGogetaVisuals.StardustNames);
			Sphere sphere = Sphere.Make(me, raise == null ? null : raise[0]);
			bool released = false;
			try
			{
			VegetaKiSfx.Play(me, "gogeta_stardust_breaker");
			Texture2D[] punch = VegetaGogetaCard.PunchPictures(me);
			// the raised hand until he throws it (0.47 s) or crushes it (0.55 s)
			if (raise == null) { Pose(me, punch, 0, 0.47000003f); } else { Pose(me, raise, 0, 0.60f); }
			await Wait(0.42000002f);
			if (raise == null) { Pose(me, punch, 1, all ? 0.13f : 0.05f); }
			if (all)
			{
				await Wait(0.13f);
			}
			else
			{
				await Wait(0.05f);
				Pose(me, punch, 3, 0.25f);
				await Wait(0.08f);
			}
			if (!all)
			{
				if (sphere != null)
				{
					sphere.Fling(BodyOf(foe));
				}
				await Wait(0.2f);
				if (sphere != null)
				{
					sphere.Free();
				}
				released = true;
				Explosion(foe, sphere == null ? 1f : sphere.Scale, sphere == null ? 0.75f : sphere.Time);
				await DamageCmd.Attack(((DynamicVar)((CardModel)this).DynamicVars.Damage).BaseValue).FromVegetaCard((CardModel)(object)this, cardPlay).Targeting(foe)
					.Execute(choiceContext);
				await Wait(0.3f);
				return;
			}
			if (sphere != null)
			{
				sphere.Crush();
			}
			released = true;
			Pose(me, punch, 2, 0.16f);
			await Wait(0.16f);
			Pose(me, punch, 4, 0.06f);
			List<Creature> foes = ((CardModel)this).CombatState.HittableEnemies.ToList();
			if (sphere != null)
			{
				Scatter(sphere.Hand, foes, sphere.Scale);
			}
			await Wait(0.28f + 0.03f * (float)Math.Max(0, foes.Count - 1));
			foreach (Creature item in foes)
			{
				Pop(item, sphere == null ? 1f : sphere.Scale);
			}
			await DamageCmd.Attack(((CardModel)this).DynamicVars["AllDamage"].BaseValue).FromVegetaCard((CardModel)(object)this, cardPlay).TargetingAllOpponents(((CardModel)this).CombatState)
				.Execute(choiceContext);
			await Wait(0.25f);
			}
			finally
			{
				if (!released && sphere != null) { sphere.Free(); }
			}
		}

		private static void Pose(Creature me, Texture2D[] punch, int n, float secs)
		{
			try
			{
				if (punch != null && punch[n] != null && me != null)
				{
					Sprite2D val = ModelOf(me);
					if (val != null)
					{
						VegetaHakaiVfx.SwapPose(me, val, ((Resource)punch[n]).ResourcePath, secs);
					}
				}
			}
			catch (Exception ex)
			{
				GD.PrintErr("[Vegeta] Stardust Breaker pose skipped: " + ex.Message);
			}
		}

		private static Task Wait(float secs)
		{
			return Cmd.CustomScaledWait(secs, secs, false, default(CancellationToken));
		}

		private static Node Layer()
		{
			NCombatRoom instance = NCombatRoom.Instance;
			if (instance != null)
			{
				return (Node)(object)instance.CombatVfxContainer;
			}
			return null;
		}

		private static Vector2 BodyOf(Creature c)
		{
			NCombatRoom instance = NCombatRoom.Instance;
			NCreature val = ((instance == null || c == null) ? null : instance.GetCreatureNode(c));
			if (val != null)
			{
				return val.VfxSpawnPosition;
			}
			return Vector2.Zero;
		}

		private static Sprite2D ModelOf(Creature c)
		{
			NCombatRoom instance = NCombatRoom.Instance;
			NCreature val = ((instance == null || c == null) ? null : instance.GetCreatureNode(c));
			NCreatureVisuals val2 = ((val == null) ? null : val.Visuals);
			if (val2 != null)
			{
				return ((Node)val2).GetNodeOrNull<Sprite2D>(new NodePath("StaticModel"));
			}
			return null;
		}

		private static float EaseOut(float x)
		{
			x = Mathf.Clamp(x, 0f, 1f);
			return 1f - (1f - x) * (1f - x);
		}

		private static float EaseIn(float x)
		{
			x = Mathf.Clamp(x, 0f, 1f);
			return x * x;
		}

		private static NCreature NodeOf(Creature c)
		{
			NCombatRoom room = NCombatRoom.Instance;
			return room == null || c == null ? null : room.GetCreatureNode(c);
		}

		private static void Explosion(Creature foe, float unit, float t0)
		{
			try { if (Layer() != null) { VegetaMod.VegetaCode.Presentation.VegetaKiGogetaFx.StardustBoom(Layer(), unit, NodeOf(foe), BodyOf(foe), t0); } }
			catch (Exception ex) { GD.PrintErr("[Vegeta] Stardust Breaker explosion fx skipped: " + ex.Message); }
		}

		private static void Scatter(Vector2 hand, List<Creature> foes, float unit)
		{
			try { if (Layer() != null) { VegetaMod.VegetaCode.Presentation.VegetaKiGogetaFx.StardustScatter(Layer(), unit, hand, foes.Select(BodyOf).ToList()); } }
			catch (Exception ex) { GD.PrintErr("[Vegeta] Stardust Breaker scatter fx skipped: " + ex.Message); }
		}

		private static void Pop(Creature foe, float unit)
		{
			try { if (Layer() != null) { VegetaMod.VegetaCode.Presentation.VegetaKiGogetaFx.StardustPop(Layer(), unit, NodeOf(foe), BodyOf(foe)); } }
			catch (Exception ex) { GD.PrintErr("[Vegeta] Stardust Breaker pop fx skipped: " + ex.Message); }
		}
	}
}
