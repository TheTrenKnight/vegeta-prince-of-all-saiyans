using System;
using System.Collections.Generic;
using System.Reflection;
using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using VegetaMod.VegetaCode.Characters;
using MegaCrit.Sts2.Core.Nodes.Vfx.Utilities;
using VegetaMod.VegetaCode.Cards;

namespace VegetaMod.VegetaCode.Presentation
{
	public static class VegetaCounterBlastVfx
	{

		private static readonly Color Ki;

		private static readonly Color Core;

		public static void CounterBlast(Node visualsRoot, Sprite2D staticModel, Player player, CardPlay cardPlay)
		{
			VegetaCounterBlastTarget.RememberBlastTarget(cardPlay);
			try
			{
				Creature val = ((player != null) ? player.Creature : null);
				if (val != null)
				{
					Creature val2 = ((cardPlay != null) ? cardPlay.Target : null);
					if (val2 != null)
					{
						VegetaFormVisuals.RefreshFacingToTarget(val, val2);
					}
					else
					{
						VegetaFormVisuals.RefreshFacing(val);
					}
					Play(val, visualsRoot, staticModel);
				}
			}
			catch (Exception ex)
			{
				GD.PrintErr("[Vegeta][Vfx] Counter Blast failed: " + ex.Message);
			}
		}

		private static void Play(Creature caster, Node visualsRoot, Sprite2D staticModel)
		{
			Node2D anchor = (Node2D)(object)((visualsRoot is Node2D) ? visualsRoot : null);
			if (anchor == null || staticModel == null)
			{
				return;
			}
			string text = VegetaFormVisuals.ResolveAttackPosePath(caster);
			Do("TrySwapToPose", () => VegetaCombatPresentation.TrySwapToPose(caster, staticModel, text, 0.55f));
			Vector2 fist = VegetaKiFistFlight.FistFor(text);
			SceneTree tree = ((Node)staticModel).GetTree();
			if (tree == null)
			{
				return;
			}
			float num = (staticModel.FlipH ? (-1f) : 1f);
			SpawnCharge(anchor, ((Node2D)staticModel).ToGlobal(new Vector2((fist.X - 1024f) * num, fist.Y - 1024f)));
			List<Creature> targets = new List<Creature>();
			ICombatState combatState = caster.CombatState;
			if (combatState != null && combatState.HittableEnemies != null)
			{
				foreach (Creature hittableEnemy in combatState.HittableEnemies)
				{
					if (hittableEnemy != null && hittableEnemy.CurrentHp > 0)
					{
						targets.Add(hittableEnemy);
					}
				}
			}
			List<Creature> list = targets;
			VegetaCounterBlastTarget.KeepBlastTarget(list);
			if (list.Count == 0)
			{
				return;
			}
			tree.CreateTimer(0.15000000596046448, true, false, false).Timeout += delegate
			{
				try
				{
					if (!GodotObject.IsInstanceValid((GodotObject)(object)staticModel) || !GodotObject.IsInstanceValid((GodotObject)(object)anchor))
					{
						return;
					}
					float num2 = (staticModel.FlipH ? (-1f) : 1f);
					Vector2 val = ((Node2D)staticModel).ToGlobal(new Vector2((fist.X - 1024f) * num2, fist.Y - 1024f));
					SpawnMuzzle(anchor, val);
					bool shake = true;
					foreach (Creature item in targets)
					{
						object obj = Get("ResolveKiBlastImpactWorld", () => VegetaCombatPresentation.ResolveKiBlastImpactWorld(item, val, num2));
						Vector2 impact = (Vector2)((obj is Vector2) ? ((Vector2)obj) : (val + new Vector2(560f * num2, 0f)));
						SpawnBall(anchor, val, impact, num2, shake);
						shake = false;
					}
				}
				catch (Exception ex)
				{
					GD.PrintErr("[Vegeta][Vfx] Counter Blast failed: " + ex.Message);
				}
			};
		}

		private static void SpawnCharge(Node2D anchor, Vector2 origin)
		{
			Color ki = Ki;
			Color core = Core;
			Color val = default(Color);
			val = new Color(ki.R, ki.G, ki.B, 0f);
			float num = 200f;
			Node2D holder = new Node2D();
			((Node)holder).Name = (StringName)("VegetaCounterBlastCharge");
			((CanvasItem)holder).ZIndex = 27;
			((Node)anchor).AddChild((Node)(object)holder, false, (Node.InternalMode)0);
			holder.GlobalScale = Vector2.One;
			holder.GlobalPosition = origin;
			Sprite2D val2 = new Sprite2D();
			object obj = Get("CreateSoftGlowTexture", () => VegetaCombatPresentation.CreateSoftGlowTexture(128, ki, val, 0.3f, 1.5f));
			val2.Texture = (Texture2D)((obj is Texture2D) ? obj : null);
			val2.Centered = true;
			((CanvasItem)val2).Material = (Material)(object)Additive();
			((CanvasItem)val2).Modulate = new Color(1f, 1f, 1f, 0f);
			((Node2D)val2).Scale = new Vector2(0.3f, 0.3f);
			((CanvasItem)val2).ZIndex = 0;
			((Node)holder).AddChild((Node)(object)val2, false, (Node.InternalMode)0);
			Sprite2D val3 = new Sprite2D();
			object obj2 = Get("CreateSoftGlowTexture", () => VegetaCombatPresentation.CreateSoftGlowTexture(96, new Color(1f, 1f, 1f, 1f), core, 0.5f, 2f));
			val3.Texture = (Texture2D)((obj2 is Texture2D) ? obj2 : null);
			val3.Centered = true;
			((CanvasItem)val3).Material = (Material)(object)Additive();
			((Node2D)val3).Scale = new Vector2(0.15f, 0.15f);
			((CanvasItem)val3).ZIndex = 1;
			((Node)holder).AddChild((Node)(object)val3, false, (Node.InternalMode)0);
			object[] array = new object[11];
			object obj3 = Get("GetParticleDotTexture", () => VegetaCombatPresentation.GetParticleDotTexture());
			array[0] = ((obj3 is Texture2D) ? obj3 : null);
			array[1] = core;
			array[2] = ki;
			array[3] = 24;
			array[4] = 0.16f;
			array[5] = 0.13f;
			array[6] = -520f;
			array[7] = num * 0.6f;
			array[8] = 0.5f;
			array[9] = 1.4f;
			array[10] = Vector2.Zero;
			object obj4 = Get("CreateStream", () => VegetaCombatPresentation.CreateStream((Texture2D)array[0], (Color)array[1], (Color)array[2], (int)array[3], (float)array[4], (float)array[5], (float)array[6], (float)array[7], (float)array[8], (float)array[9], (Vector2)array[10]));
			Node val4 = (Node)((obj4 is Node) ? obj4 : null);
			if (val4 != null)
			{
				((Node)holder).AddChild(val4, false, (Node.InternalMode)0);
			}
			Tween val5 = ((Node)holder).CreateTween();
			val5.SetParallel(true);
			Variant val6 = (Variant)(new Vector2(num * 1.25f / 128f, num * 1.25f / 128f));
			Variant val7 = (Variant)(0.9f);
			Variant val8 = (Variant)(new Vector2(num * 0.55f / 96f, num * 0.55f / 96f));
			val5.TweenProperty((GodotObject)(object)val2, (NodePath)("scale"), val6, 0.15000000596046448).SetTrans((Tween.TransitionType)1).SetEase((Tween.EaseType)1);
			val5.TweenProperty((GodotObject)(object)val2, (NodePath)("modulate:a"), val7, 0.06).SetTrans((Tween.TransitionType)1).SetEase((Tween.EaseType)1);
			val5.TweenProperty((GodotObject)(object)val3, (NodePath)("scale"), val8, 0.15000000596046448).SetTrans((Tween.TransitionType)4).SetEase((Tween.EaseType)0);
			val5.Chain().TweenCallback(Callable.From((Action)delegate
			{
				Free((Node)(object)holder);
			}));
		}

		private static void SpawnMuzzle(Node2D anchor, Vector2 origin)
		{
			float num = 200f;
			Sprite2D muzzle = new Sprite2D();
			Sprite2D obj = muzzle;
			object obj2 = Get("CreateSoftGlowTexture", () => VegetaCombatPresentation.CreateSoftGlowTexture(128, new Color(1f, 1f, 1f, 1f), Ki, 0.45f, 1.9f));
			obj.Texture = (Texture2D)((obj2 is Texture2D) ? obj2 : null);
			muzzle.Centered = true;
			((CanvasItem)muzzle).Material = (Material)(object)Additive();
			((CanvasItem)muzzle).Modulate = new Color(1f, 1f, 1f, 0.95f);
			((CanvasItem)muzzle).ZIndex = 27;
			((Node)anchor).AddChild((Node)(object)muzzle, false, (Node.InternalMode)0);
			((Node2D)muzzle).GlobalScale = Vector2.One * (num * 0.35f / 128f);
			((Node2D)muzzle).GlobalPosition = origin;
			Tween val = ((Node)muzzle).CreateTween();
			val.SetParallel(true);
			Variant val2 = (Variant)(new Vector2(num * 1.15f / 128f, num * 1.15f / 128f));
			Variant val3 = (Variant)(0f);
			val.TweenProperty((GodotObject)(object)muzzle, (NodePath)("scale"), val2, 0.14).SetTrans((Tween.TransitionType)7).SetEase((Tween.EaseType)1);
			val.TweenProperty((GodotObject)(object)muzzle, (NodePath)("modulate:a"), val3, 0.18);
			val.Chain().TweenCallback(Callable.From((Action)delegate
			{
				Free((Node)(object)muzzle);
			}));
		}

		private static void SpawnBall(Node2D anchor, Vector2 origin, Vector2 impact, float dir, bool shake)
		{
			Color ki = Ki;
			Color core = Core;
			Color val = default(Color);
			val = new Color(ki.R, ki.G, ki.B, 0f);
			float num = 200f;
			float num2 = 0.2f;
			Node2D holder = new Node2D();
			((Node)holder).Name = (StringName)("VegetaCounterBlastBall");
			((CanvasItem)holder).ZIndex = 26;
			((Node)anchor).AddChild((Node)(object)holder, false, (Node.InternalMode)0);
			holder.GlobalScale = Vector2.One;
			holder.GlobalPosition = origin;
			Node2D obj = holder;
			Vector2 val2 = impact - origin;
			obj.GlobalRotation = val2.Angle();
			Sprite2D val3 = new Sprite2D();
			object obj2 = Get("CreateSoftGlowTexture", () => VegetaCombatPresentation.CreateSoftGlowTexture(128, ki, val, 0f, 1.6f));
			val3.Texture = (Texture2D)((obj2 is Texture2D) ? obj2 : null);
			val3.Centered = true;
			((CanvasItem)val3).Material = (Material)(object)Additive();
			((CanvasItem)val3).Modulate = new Color(1f, 1f, 1f, 0.85f);
			((Node2D)val3).Scale = new Vector2(num * 1.55f / 128f, num * 1.4f / 128f);
			((CanvasItem)val3).ZIndex = -1;
			((Node)holder).AddChild((Node)(object)val3, false, (Node.InternalMode)0);
			Sprite2D val4 = new Sprite2D();
			object obj3 = Get("CreateSoftGlowTexture", () => VegetaCombatPresentation.CreateSoftGlowTexture(112, ki, val, 0.34f, 1.4f));
			val4.Texture = (Texture2D)((obj3 is Texture2D) ? obj3 : null);
			val4.Centered = true;
			((CanvasItem)val4).Material = (Material)(object)Additive();
			((Node2D)val4).Scale = new Vector2(num * 1.1f / 112f, num / 112f);
			((CanvasItem)val4).ZIndex = 0;
			((Node)holder).AddChild((Node)(object)val4, false, (Node.InternalMode)0);
			Sprite2D val5 = new Sprite2D();
			object obj4 = Get("CreateSoftGlowTexture", () => VegetaCombatPresentation.CreateSoftGlowTexture(96, new Color(1f, 1f, 1f, 1f), core, 0.5f, 2f));
			val5.Texture = (Texture2D)((obj4 is Texture2D) ? obj4 : null);
			val5.Centered = true;
			((CanvasItem)val5).Material = (Material)(object)Additive();
			((Node2D)val5).Scale = new Vector2(num * 0.62f / 96f, num * 0.58f / 96f);
			((CanvasItem)val5).ZIndex = 1;
			((Node)holder).AddChild((Node)(object)val5, false, (Node.InternalMode)0);
			object[] array = new object[11];
			object obj5 = Get("GetParticleDotTexture", () => VegetaCombatPresentation.GetParticleDotTexture());
			array[0] = ((obj5 is Texture2D) ? obj5 : null);
			array[1] = core;
			array[2] = ki;
			array[3] = 30;
			array[4] = 0.26f;
			array[5] = num2;
			array[6] = 0f;
			array[7] = num * 0.3f;
			array[8] = 0.6f;
			array[9] = 1.9f;
			array[10] = Vector2.Zero;
			object obj6 = Get("CreateStream", () => VegetaCombatPresentation.CreateStream((Texture2D)array[0], (Color)array[1], (Color)array[2], (int)array[3], (float)array[4], (float)array[5], (float)array[6], (float)array[7], (float)array[8], (float)array[9], (Vector2)array[10]));
			GpuParticles2D val6 = (GpuParticles2D)((obj6 is GpuParticles2D) ? obj6 : null);
			if (val6 != null)
			{
				val6.LocalCoords = false;
				val6.VisibilityRect = new Rect2(-2200f, -1200f, 4400f, 2400f);
				((Node)anchor).AddChild((Node)(object)val6, false, (Node.InternalMode)0);
				((Node2D)val6).GlobalPosition = origin;
				Tween val7 = ((Node)val6).CreateTween();
				Variant val8 = (Variant)(impact);
				val7.TweenProperty((GodotObject)(object)val6, (NodePath)("global_position"), val8, (double)num2).SetTrans((Tween.TransitionType)4).SetEase((Tween.EaseType)0);
			}
			Tween val9 = ((Node)holder).CreateTween();
			Variant val10 = (Variant)(impact);
			Variant val11 = (Variant)(new Vector2(num * 0.88f / 96f, num * 0.46f / 96f));
			Variant val12 = (Variant)(new Vector2(num * 1.45f / 112f, num * 0.82f / 112f));
			val9.TweenProperty((GodotObject)(object)holder, (NodePath)("global_position"), val10, (double)num2).SetTrans((Tween.TransitionType)4).SetEase((Tween.EaseType)0);
			val9.Parallel().TweenProperty((GodotObject)(object)val5, (NodePath)("scale"), val11, (double)num2).SetTrans((Tween.TransitionType)4)
				.SetEase((Tween.EaseType)0);
			val9.Parallel().TweenProperty((GodotObject)(object)val4, (NodePath)("scale"), val12, (double)num2).SetTrans((Tween.TransitionType)4)
				.SetEase((Tween.EaseType)0);
			val9.TweenCallback(Callable.From((Action)delegate
			{
				Free((Node)(object)holder);
				try
				{
					if (GodotObject.IsInstanceValid((GodotObject)(object)anchor))
					{
						SpawnHit(anchor, impact, dir);
					}
				}
				catch (Exception ex)
				{
					GD.PrintErr("[Vegeta][Vfx] Counter Blast hit failed: " + ex.Message);
				}
				if (shake)
				{
					Do("PlayImpactFeedback", () => VegetaCombatPresentation.PlayImpactFeedback((ShakeStrength)2, (ShakeDuration)1, false));
				}
			}));
		}

		private static void SpawnHit(Node2D anchor, Vector2 impact, float dir)
		{
			Color ki = Ki;
			Color core = Core;
			Color val = default(Color);
			val = new Color(ki.R, ki.G, ki.B, 0f);
			float num = 200f;
			float num2 = ((dir < 0f) ? ((float)Math.PI) : 0f);
			Node2D holder = new Node2D();
			((Node)holder).Name = (StringName)("VegetaCounterBlastHit");
			((CanvasItem)holder).ZIndex = 31;
			((Node)anchor).AddChild((Node)(object)holder, false, (Node.InternalMode)0);
			holder.GlobalScale = Vector2.One;
			holder.GlobalPosition = impact;
			Sprite2D halo = new Sprite2D();
			Sprite2D obj = halo;
			object obj2 = Get("CreateSoftGlowTexture", () => VegetaCombatPresentation.CreateSoftGlowTexture(128, ki, val, 0f, 1.6f));
			obj.Texture = (Texture2D)((obj2 is Texture2D) ? obj2 : null);
			halo.Centered = true;
			((CanvasItem)halo).Material = (Material)(object)Additive();
			((CanvasItem)halo).Modulate = new Color(1f, 1f, 1f, 0.9f);
			((Node2D)halo).Scale = new Vector2(num * 0.9f / 128f, num * 0.9f / 128f);
			((CanvasItem)halo).ZIndex = 0;
			((Node)holder).AddChild((Node)(object)halo, false, (Node.InternalMode)0);
			Tween val2 = ((Node)halo).CreateTween();
			val2.SetParallel(true);
			Variant val3 = (Variant)(new Vector2(num * 2.3f / 128f, num * 2.3f / 128f));
			Variant val4 = (Variant)(0f);
			val2.TweenProperty((GodotObject)(object)halo, (NodePath)("scale"), val3, 0.22).SetTrans((Tween.TransitionType)7).SetEase((Tween.EaseType)1);
			val2.TweenProperty((GodotObject)(object)halo, (NodePath)("modulate:a"), val4, 0.3).SetTrans((Tween.TransitionType)1).SetEase((Tween.EaseType)0);
			val2.Chain().TweenCallback(Callable.From((Action)delegate
			{
				Free((Node)(object)halo);
			}));
			Sprite2D ball = new Sprite2D();
			Sprite2D obj3 = ball;
			object obj4 = Get("GetKiGlowTexture", () => VegetaCombatPresentation.GetKiGlowTexture());
			obj3.Texture = (Texture2D)((obj4 is Texture2D) ? obj4 : null);
			ball.Centered = true;
			((CanvasItem)ball).Material = (Material)(object)Additive();
			((CanvasItem)ball).Modulate = new Color(core.R, core.G, core.B, 1f);
			((Node2D)ball).Scale = new Vector2(0.2f, 0.2f);
			((CanvasItem)ball).ZIndex = 2;
			((Node)holder).AddChild((Node)(object)ball, false, (Node.InternalMode)0);
			Tween val5 = ((Node)ball).CreateTween();
			Variant val6 = (Variant)(new Vector2(1.15f, 1.15f));
			val5.TweenProperty((GodotObject)(object)ball, (NodePath)("scale"), val6, 0.09).SetTrans((Tween.TransitionType)5).SetEase((Tween.EaseType)1);
			val5.Parallel().TweenProperty((GodotObject)(object)ball, (NodePath)("modulate:a"), val4, 0.22).SetTrans((Tween.TransitionType)4)
				.SetEase((Tween.EaseType)0);
			val5.TweenCallback(Callable.From((Action)delegate
			{
				Free((Node)(object)ball);
			}));
			Do("SpawnBlastRing", () => VegetaCombatPresentation.SpawnBlastRing(holder, core, ki, 1.8f, 0.62f, 0.3f));
			Do("SpawnKiSparks", () => VegetaCombatPresentation.SpawnKiSparks(holder, 7, 0.5f, core, num2, Mathf.DegToRad(75f), 140f, 360f, 0.24f));
			object[] array = new object[13];
			object obj5 = Get("GetParticleDotTexture", () => VegetaCombatPresentation.GetParticleDotTexture());
			array[0] = ((obj5 is Texture2D) ? obj5 : null);
			array[1] = core;
			array[2] = ki;
			array[3] = 24;
			array[4] = 0.36f;
			array[5] = 120f;
			array[6] = 360f;
			array[7] = 0.5f;
			array[8] = 1.3f;
			array[9] = num2;
			array[10] = Mathf.DegToRad(100f);
			array[11] = (object)new Vector2(0f, 280f);
			array[12] = 0f;
			object obj6 = Get("CreateBurst", () => VegetaCombatPresentation.CreateBurst((Texture2D)array[0], (Color)array[1], (Color)array[2], (int)array[3], (float)array[4], (float)array[5], (float)array[6], (float)array[7], (float)array[8], (float)array[9], (float)array[10], (Vector2)array[11], (float)array[12]));
			Node val7 = (Node)((obj6 is Node) ? obj6 : null);
			if (val7 != null)
			{
				((Node)holder).AddChild(val7, false, (Node.InternalMode)0);
			}
			SceneTree tree = ((Node)holder).GetTree();
			if (tree != null)
			{
				tree.CreateTimer(0.9, true, false, false).Timeout += delegate
				{
					Free((Node)(object)holder);
				};
			}
		}

		private static void Free(Node node)
		{
			if (node != null && GodotObject.IsInstanceValid((GodotObject)(object)node))
			{
				node.QueueFree();
			}
		}

		private static CanvasItemMaterial Additive()
		{
			object obj = Get("CreateAdditiveMaterial", () => VegetaCombatPresentation.CreateAdditiveMaterial());
			CanvasItemMaterial val = (CanvasItemMaterial)((obj is CanvasItemMaterial) ? obj : null);
			if (val == null)
			{
				val = new CanvasItemMaterial();
				val.BlendMode = (CanvasItemMaterial.BlendModeEnum)1;
			}
			return val;
		}

		private static void Do(string name, Action call)
		{
			try
			{
				call();
			}
			catch (Exception ex)
			{
				GD.PrintErr("[Vegeta][Vfx] Counter Blast helper " + name + " skipped: " + ex.Message);
			}
		}

		private static object Get(string name, Func<object> call)
		{
			try
			{
				return call();
			}
			catch (Exception ex)
			{
				GD.PrintErr("[Vegeta][Vfx] Counter Blast helper " + name + " skipped: " + ex.Message);
				return null;
			}
		}

		static VegetaCounterBlastVfx()
		{
			Ki = new Color(0.62f, 0.22f, 1f, 1f);
			Core = new Color(0.95f, 0.85f, 1f, 1f);
		}
	}
}
