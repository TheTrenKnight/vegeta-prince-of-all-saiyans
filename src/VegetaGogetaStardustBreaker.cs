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

			private Vector2 _pos;

			private Node _layer;

			private Sprite2D _rim;

			private Sprite2D _core;

			private readonly List<Sprite2D> _dots = new List<Sprite2D>();

			private readonly List<Sprite2D> _glints = new List<Sprite2D>();

			private readonly List<Sprite2D> _motes = new List<Sprite2D>();

			private readonly List<Sprite2D> _trail = new List<Sprite2D>();

			private float _time;

			private float _size;

			private float _grow;

			public static Sphere Make(Creature me)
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
					sphere._pos = sphere.Hand;
					for (int i = 0; i < 6; i++)
					{
						sphere._trail.Add(Add(val, Radial(), true, 44));
					}
					sphere._rim = Add(val, RingTex(), false, 45);
					for (int j = 0; j < 8; j++)
					{
						sphere._dots.Add(Add(val, Radial(), false, 46));
					}
					sphere._core = Add(val, Radial(), true, 47);
					for (int k = 0; k < 2; k++)
					{
						sphere._glints.Add(Add(val, Glint(), true, 48));
					}
					for (int l = 0; l < 10; l++)
					{
						sphere._motes.Add(Add(val, Radial(), false, 46));
					}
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
				for (int i = 0; i < _motes.Count; i++)
				{
					float num = (float)i / (float)_motes.Count;
					float num2 = num * 0.3f;
					float num3 = Mathf.Clamp((t - num2) / 0.25f, 0f, 1f);
					Sprite2D val = _motes[i];
					if (Valid((Node)(object)val))
					{
						bool flag = t >= num2 && num3 < 1f;
						float num4 = num * ((float)Math.PI * 2f) + num3 * 2.5f;
						((Node2D)val).GlobalPosition = Hand + new Vector2(Mathf.Cos(num4), Mathf.Sin(num4)) * 140f * (1f - EaseOut(num3));
						((Node2D)val).Scale = Vector2.One * 0.24f;
						((CanvasItem)val).Modulate = Hue(num + t, flag ? 0.9f : 0f);
					}
				}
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
				float num2 = t * 3f;
				if (Valid((Node)(object)_rim))
				{
					((Node2D)_rim).GlobalPosition = pos;
					((Node2D)_rim).Scale = Vector2.One * num * 0.62f * 2f;
					((CanvasItem)_rim).Modulate = Hue(t * 1.4f, 0.9f);
				}
				if (Valid((Node)(object)_core))
				{
					((Node2D)_core).GlobalPosition = pos;
					((Node2D)_core).Scale = Vector2.One * num * 0.75f * 2f;
					((CanvasItem)_core).Modulate = new Color(1f, 1f, 1f, 0.95f);
				}
				for (int i = 0; i < _dots.Count; i++)
				{
					Sprite2D val = _dots[i];
					if (Valid((Node)(object)val))
					{
						float num3 = (float)i / (float)_dots.Count * ((float)Math.PI * 2f) + num2;
						((Node2D)val).GlobalPosition = pos + new Vector2(Mathf.Cos(num3), Mathf.Sin(num3)) * 128f * num * 0.45f * 2f;
						((Node2D)val).Scale = Vector2.One * num * 0.32f * 2f;
						((CanvasItem)val).Modulate = Hue((float)i / (float)_dots.Count + t * 0.5f, 0.9f);
					}
				}
				for (int j = 0; j < _glints.Count; j++)
				{
					Sprite2D val2 = _glints[j];
					if (Valid((Node)(object)val2))
					{
						((Node2D)val2).GlobalPosition = pos;
						((Node2D)val2).Rotation = num2 * ((j == 0) ? 1f : (-0.6f)) + (float)j * (float)Math.PI / 2f;
						((Node2D)val2).Scale = new Vector2(2.6f * num / 0.62f * 2f, 0.12f);
						((CanvasItem)val2).Modulate = new Color(1f, 0.95f, 0.75f, 0.9f * _grow * shrink);
					}
				}
			}

			public void Fling(Vector2 to)
			{
				try
				{
					foreach (Sprite2D mote in _motes)
					{
						if (Valid((Node)(object)mote))
						{
							GodotTreeExtensions.QueueFreeSafely((Node)(object)mote);
						}
					}
					Vector2 from = _pos;
					float t0 = _time;
					Tween val = _layer.CreateTween();
					val.TweenMethod(Callable.From<float>((Action<float>)delegate(float u)
					{
						Draw(t0 + u * 0.2f, from.Lerp(to, EaseIn(u)), 1f);
						for (int i = 0; i < _trail.Count; i++)
						{
							Sprite2D val2 = _trail[i];
							if (Valid((Node)(object)val2))
							{
								float num = u - (float)(i + 1) * 0.125f;
								((Node2D)val2).GlobalPosition = from.Lerp(to, EaseIn(Mathf.Clamp(num, 0f, 1f)));
								((Node2D)val2).Scale = Vector2.One * 0.62f * (1.2f - (float)i * 0.15f) * 2f;
								((CanvasItem)val2).Modulate = Hue((t0 + u * 0.2f) * 1.4f + (float)i * 0.12f, (num > 0f) ? (0.5f - (float)i * 0.07f) : 0f);
							}
						}
					}), (Variant)(0f), (Variant)(1f), 0.2);
				}
				catch (Exception ex)
				{
					GD.PrintErr("[Vegeta] Stardust Breaker fling fx skipped: " + ex.Message);
				}
			}

			public unsafe void Crush()
			{
				try
				{
					foreach (Sprite2D mote in _motes)
					{
						if (Valid((Node)(object)mote))
						{
							GodotTreeExtensions.QueueFreeSafely((Node)(object)mote);
						}
					}
					float t0 = _time;
					Vector2 at = _pos;
					Tween val = _layer.CreateTween();
					val.TweenMethod(Callable.From<float>((Action<float>)delegate(float u)
					{
						Draw(t0 + u * 0.08f, at, 1f - u);
					}), (Variant)(0f), (Variant)(1f), 0.08);
					val.TweenCallback(Callable.From((Action)Free));
					Sprite2D ring = Add(_layer, RingTex(), true, 47);
					((Node2D)ring).GlobalPosition = at;
					Tween val2 = ((Node)ring).CreateTween();
					val2.TweenMethod(Callable.From<float>((Action<float>)delegate(float u)
					{
						if (Valid((Node)(object)ring))
						{
							((Node2D)ring).Scale = Vector2.One * Mathf.Lerp(0.1f, 0.9f, EaseOut(u)) * 2f;
							((CanvasItem)ring).Modulate = Hue(t0 * 2f + u, 0.9f * (1f - u));
						}
					}), (Variant)(0f), (Variant)(1f), 0.25);
					val2.TweenCallback(Callable.From(new Action(ring.QueueFreeSafely)));
				}
				catch (Exception ex)
				{
					GD.PrintErr("[Vegeta] Stardust Breaker crush fx skipped: " + ex.Message);
				}
			}

			public void Free()
			{
				foreach (Sprite2D item in _trail.Concat(_dots).Concat(_glints).Concat(_motes))
				{
					if (Valid((Node)(object)item))
					{
						GodotTreeExtensions.QueueFreeSafely((Node)(object)item);
					}
				}
				if (Valid((Node)(object)_rim))
				{
					GodotTreeExtensions.QueueFreeSafely((Node)(object)_rim);
				}
				if (Valid((Node)(object)_core))
				{
					GodotTreeExtensions.QueueFreeSafely((Node)(object)_core);
				}
			}
		}

		public const string CardId = "VEGETAMOD-VEGETA_GOGETA_STARDUST_BREAKER";

		private static Texture2D s_radial;

		private static Texture2D s_ring;

		private static Texture2D s_glint;

		private static Texture2D s_shard;

		private static PropertyInfo s_round;

		private static CanvasItemMaterial s_additive;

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
			if ((object)card != this || originalCost <= 0m || originalCost < 2m || !PunisherDrivePlayedThisTurn())
			{
				return false;
			}
			modifiedCost = originalCost - 1m;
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
			CardModel scatter = (CardModel)(object)((CardModel)this).CombatState.CreateCard<VegetaStardustScatter>(((CardModel)this).Owner);
			((DynamicVar)scatter.DynamicVars.Damage).BaseValue = ((CardModel)this).DynamicVars["AllDamage"].BaseValue;
			bool all = await CardSelectCmd.FromChooseACardScreen(choiceContext, (IReadOnlyList<CardModel>)new List<CardModel> { fling, scatter }, ((CardModel)this).Owner, false) == scatter || foe == null || foe.IsDead;
			if (foe != null)
			{
				VegetaFormVisuals.RefreshFacingToTarget(me, foe);
			}
			Sphere sphere = Sphere.Make(me);
			bool released = false;
			try
			{
			VegetaKiSfx.Play(me, "gogeta_stardust_breaker");
			Texture2D[] punch = VegetaGogetaCard.PunchPictures(me);
			Pose(me, punch, 0, 0.47000003f);
			await Wait(0.42000002f);
			Pose(me, punch, 1, all ? 0.13f : 0.05f);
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
				Explosion(BodyOf(foe));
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
				Scatter(sphere.Hand, foes);
			}
			await Wait(0.28f + 0.03f * (float)Math.Max(0, foes.Count - 1));
			foreach (Creature item in foes)
			{
				Pop(BodyOf(item));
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

		private static CanvasItemMaterial Additive()
		{
			if (s_additive == null)
			{
				s_additive = new CanvasItemMaterial();
				s_additive.BlendMode = (CanvasItemMaterial.BlendModeEnum)1;
			}
			return s_additive;
		}

		private static Color Hue(float h, float a)
		{
			float num = h - Mathf.Floor(h);
			return Color.FromHsv(num, 0.85f, 1f, a);
		}

		private static Gradient Ramp(Color start, Color end)
		{
			Gradient val = new Gradient();
			val.SetColor(0, start);
			val.SetOffset(0, 0f);
			val.SetColor(1, end);
			val.SetOffset(1, 1f);
			return val;
		}

		private static Texture2D MakeTex(Gradient g, bool radial, Vector2 from, Vector2 to, int size)
		{
			GradientTexture2D val = new GradientTexture2D();
			val.Gradient = g;
			val.Fill = (GradientTexture2D.FillEnum)(radial ? 1 : 0);
			val.FillFrom = from;
			val.FillTo = to;
			val.Width = size;
			val.Height = size;
			return (Texture2D)(object)val;
		}

		private static Texture2D Radial()
		{
			if (s_radial != null)
			{
				return s_radial;
			}
			Gradient val = Ramp(new Color(1f, 1f, 1f, 1f), new Color(1f, 1f, 1f, 0f));
			val.AddPoint(0.45f, new Color(1f, 1f, 1f, 0.55f));
			s_radial = MakeTex(val, true, new Vector2(0.5f, 0.5f), new Vector2(1f, 0.5f), 128);
			return s_radial;
		}

		private static Texture2D RingTex()
		{
			if (s_ring != null)
			{
				return s_ring;
			}
			Gradient val = Ramp(new Color(1f, 1f, 1f, 0f), new Color(1f, 1f, 1f, 0f));
			val.AddPoint(0.6f, new Color(1f, 1f, 1f, 0f));
			val.AddPoint(0.8f, new Color(1f, 1f, 1f, 1f));
			s_ring = MakeTex(val, true, new Vector2(0.5f, 0.5f), new Vector2(1f, 0.5f), 256);
			return s_ring;
		}

		private static Texture2D Glint()
		{
			if (s_glint != null)
			{
				return s_glint;
			}
			Gradient val = Ramp(new Color(1f, 1f, 1f, 0f), new Color(1f, 1f, 1f, 0f));
			val.AddPoint(0.5f, new Color(1f, 1f, 1f, 1f));
			s_glint = MakeTex(val, false, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), 64);
			return s_glint;
		}

		private static Texture2D ShardTex()
		{
			if (s_shard != null)
			{
				return s_shard;
			}
			Gradient val = Ramp(new Color(1f, 1f, 1f, 0f), new Color(1f, 1f, 1f, 1f));
			val.AddPoint(0.8f, new Color(1f, 1f, 1f, 0.9f));
			s_shard = MakeTex(val, false, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), 64);
			return s_shard;
		}

		private static Sprite2D Add(Node layer, Texture2D tex, bool additive, int z)
		{
			Sprite2D val = new Sprite2D();
			val.Texture = tex;
			((CanvasItem)val).ZIndex = z;
			if (additive)
			{
				((CanvasItem)val).Material = (Material)(object)Additive();
			}
			((CanvasItem)val).Modulate = new Color(1f, 1f, 1f, 0f);
			GodotTreeExtensions.AddChildSafely(layer, (Node)(object)val);
			return val;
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

		private static void Shake(ShakeStrength strength)
		{
			NGame instance = NGame.Instance;
			if (instance != null)
			{
				instance.ScreenShake(strength, (ShakeDuration)1, 180f);
			}
		}

		private static void Explosion(Vector2 at)
		{
			try
			{
				Node val = Layer();
				if (val == null)
				{
					return;
				}
				Sprite2D flash = Add(val, Radial(), true, 49);
				Sprite2D fire = Add(val, Radial(), true, 47);
				Sprite2D ring = Add(val, RingTex(), true, 48);
				List<Sprite2D> rings = new List<Sprite2D>();
				for (int i = 0; i < 3; i++)
				{
					rings.Add(Add(val, RingTex(), false, 46));
				}
				((Node2D)flash).GlobalPosition = at;
				((Node2D)fire).GlobalPosition = at;
				((Node2D)ring).GlobalPosition = at;
				foreach (Sprite2D item in rings)
				{
					((Node2D)item).GlobalPosition = at;
				}
				Tween val2 = val.CreateTween();
				val2.TweenMethod(Callable.From<float>((Action<float>)delegate(float e)
				{
					float num = Mathf.Clamp(e / 0.7f, 0f, 1f);
					if (GodotObject.IsInstanceValid((GodotObject)(object)flash))
					{
						((Node2D)flash).Scale = Vector2.One * 30f;
						((CanvasItem)flash).Modulate = new Color(1f, 1f, 1f, 0.85f * (1f - Mathf.Clamp(e / 0.3f, 0f, 1f)));
					}
					if (GodotObject.IsInstanceValid((GodotObject)(object)fire))
					{
						((Node2D)fire).Scale = Vector2.One * Mathf.Lerp(0.5f, 2.6f, EaseOut(num)) * 2f;
						((CanvasItem)fire).Modulate = Hue(e * 2f, 0.9f * (1f - num));
					}
					if (GodotObject.IsInstanceValid((GodotObject)(object)ring))
					{
						((Node2D)ring).Scale = Vector2.One * Mathf.Lerp(0.3f, 3.4f, EaseOut(num)) * 2f;
						((CanvasItem)ring).Modulate = Hue(e * 2f + 0.5f, 0.85f * (1f - num));
					}
					for (int j = 0; j < rings.Count; j++)
					{
						Sprite2D val3 = rings[j];
						if (GodotObject.IsInstanceValid((GodotObject)(object)val3))
						{
							float x = Mathf.Clamp((e - (float)j * 0.05f) / 0.7f, 0f, 1f);
							((Node2D)val3).Scale = Vector2.One * Mathf.Lerp(0.2f, 2.2f + (float)j * 0.6f, EaseOut(x)) * 2f;
							((CanvasItem)val3).Modulate = Hue((float)j / 3f, 0.8f * (1f - num));
						}
					}
				}), (Variant)(0f), (Variant)(0.7f), 0.7);
				val2.TweenCallback(Callable.From((Action)delegate
				{
					GodotTreeExtensions.QueueFreeSafely((Node)(object)flash);
					GodotTreeExtensions.QueueFreeSafely((Node)(object)fire);
					GodotTreeExtensions.QueueFreeSafely((Node)(object)ring);
					foreach (Sprite2D item2 in rings)
					{
						GodotTreeExtensions.QueueFreeSafely((Node)(object)item2);
					}
				}));
				Shake((ShakeStrength)4);
			}
			catch (Exception ex)
			{
				GD.PrintErr("[Vegeta] Stardust Breaker explosion fx skipped: " + ex.Message);
			}
		}

		private unsafe static void Scatter(Vector2 hand, List<Creature> foes)
		{
			try
			{
				Node val = Layer();
				if (val == null)
				{
					return;
				}
				for (int i = 0; i < foes.Count; i++)
				{
					Vector2 to = BodyOf(foes[i]);
					Vector2 val2 = to - hand;
					Vector2 dir = val2.Normalized();
					for (int j = 0; j < 6; j++)
					{
						Sprite2D s = Add(val, ShardTex(), false, 46);
						((Node2D)s).Rotation = dir.Angle();
						((Node2D)s).Scale = new Vector2(2.6f, 0.32f);
						((Node2D)s).GlobalPosition = hand;
						int idx = j;
						Tween val3 = ((Node)s).CreateTween();
						val3.TweenInterval((double)((float)idx * 0.02f + (float)i * 0.03f));
						val3.TweenMethod(Callable.From<float>((Action<float>)delegate(float u)
						{
							if (GodotObject.IsInstanceValid((GodotObject)(object)s))
							{
								float num = Mathf.Clamp(u / 0.18f, 0f, 1f);
								Vector2 val4 = new Vector2(0f, ((float)idx - 3f) * 44f) * Mathf.Sin(num * (float)Math.PI);
								((Node2D)s).GlobalPosition = hand.Lerp(to, EaseIn(num)) + val4 - dir * 80f;
								((CanvasItem)s).Modulate = Hue((float)idx / 6f, 0.95f * (1f - Mathf.Clamp((u - 0.18f) / 0.12f, 0f, 1f)));
							}
						}), (Variant)(0f), (Variant)(0.3f), 0.3);
						val3.TweenCallback(Callable.From(new Action(s.QueueFreeSafely)));
					}
				}
			}
			catch (Exception ex)
			{
				GD.PrintErr("[Vegeta] Stardust Breaker scatter fx skipped: " + ex.Message);
			}
		}

		private unsafe static void Pop(Vector2 at)
		{
			try
			{
				Node val = Layer();
				if (val == null)
				{
					return;
				}
				Sprite2D p = Add(val, RingTex(), false, 47);
				((Node2D)p).GlobalPosition = at;
				Tween val2 = ((Node)p).CreateTween();
				val2.TweenMethod(Callable.From<float>((Action<float>)delegate(float u)
				{
					if (GodotObject.IsInstanceValid((GodotObject)(object)p))
					{
						((Node2D)p).Scale = Vector2.One * Mathf.Lerp(0.2f, 1.3f, EaseOut(u)) * 2f;
						((CanvasItem)p).Modulate = Hue(u * 0.7f, 0.9f * (1f - u));
					}
				}), (Variant)(0f), (Variant)(1f), 0.36);
				val2.TweenCallback(Callable.From(new Action(p.QueueFreeSafely)));
				Shake((ShakeStrength)2);
			}
			catch (Exception ex)
			{
				GD.PrintErr("[Vegeta] Stardust Breaker pop fx skipped: " + ex.Message);
			}
		}
	}
}
