using System;
using System.Collections.Generic;
using System.Reflection;
using Godot;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using VegetaMod.VegetaCode.Cards.Token;
using VegetaMod.VegetaCode.Characters;
using MegaCrit.Sts2.Core.Nodes.Vfx.Utilities;
using VegetaMod.VegetaCode.Cards;

namespace VegetaMod.VegetaCode.Presentation
{
	public static class VegetaFinalFlashLook
	{
		private sealed class Look
		{
			public bool God;

			public Color[] Orb = (Color[])(object)new Color[3];

			public Color[] Cone = (Color[])(object)new Color[3];
		}

		private static CanvasItemMaterial s_add;

		private static Look MakeLook(bool god)
		{
			Look look = new Look();
			look.God = god;
			if (god)
			{
				look.Orb[0] = new Color(1f, 0.85f, 0.25f, 0.55f);
				look.Orb[1] = new Color(1f, 0.95f, 0.55f, 0.85f);
				look.Orb[2] = new Color(1f, 1f, 1f, 1f);
				look.Cone[0] = new Color(0.95f, 0.88f, 0.12f, 0.65f);
				look.Cone[1] = new Color(1f, 0.97f, 0.55f, 0.9f);
				look.Cone[2] = new Color(1f, 1f, 1f, 1f);
			}
			else
			{
				look.Orb[0] = new Color(1f, 0.85f, 0.25f, 0.55f);
				look.Orb[1] = new Color(1f, 0.95f, 0.55f, 0.85f);
				look.Orb[2] = new Color(1f, 1f, 1f, 1f);
				look.Cone[0] = new Color(1f, 0.78f, 0.15f, 0.6f);
				look.Cone[1] = new Color(1f, 0.93f, 0.5f, 0.9f);
				look.Cone[2] = new Color(1f, 1f, 1f, 1f);
			}
			return look;
		}

		public static void FinalFlashVfx(Player player, CardPlay cardPlay, Node visualsRoot, Sprite2D staticModel)
		{
			bool flag = cardPlay != null && cardPlay.Card is VegetaGodFinalFlash;
			try
			{
				Run(player, cardPlay, visualsRoot, staticModel, MakeLook(flag));
			}
			catch (Exception ex)
			{
				GD.PrintErr("[Vegeta][Vfx] " + (flag ? "God " : "") + "Final Flash failed: " + ex.Message);
			}
		}

		private static void Run(Player player, CardPlay cardPlay, Node visualsRoot, Sprite2D staticModel, Look look)
		{
			float longer = VegetaMod.VegetaCode.Helpers.VegetaVoiceLanguage.FlashExtra;
			Sprite2D staticModel2 = staticModel;
			Node obj = visualsRoot;
			Node2D anchor = (Node2D)(object)((obj is Node2D) ? obj : null);
			if (anchor == null || staticModel2 == null || player == null)
			{
				return;
			}
			object obj2 = Get("ResolvePrimaryBeamTarget", () => VegetaCombatPresentation.ResolvePrimaryBeamTarget(player, cardPlay));
			Creature val = (Creature)((obj2 is Creature) ? obj2 : null);
			if (cardPlay != null && cardPlay.Target != null)
			{
				VegetaFormVisuals.RefreshFacingToTarget(player.Creature, cardPlay.Target);
			}
			float num = (staticModel2.FlipH ? (-1f) : 1f);
			Vector2 back = OnPose(staticModel2, VegetaGreatApeBeamPoses.ChargeBack(staticModel), num);
			Vector2 front = OnPose(staticModel2, VegetaGreatApeBeamPoses.ChargeFront(staticModel), num);
			Vector2 palms = OnPose(staticModel2, VegetaGreatApeBeamPoses.Fire(staticModel), num);
			string throwPose = VegetaGreatApeBeamPoses.ThrowPoseFor(staticModel);
			if (throwPose != VegetaMod.VegetaCode.Characters.VegetaGreatApeVisuals.IdlePath) { palms = VegetaChargeOrb.InFront(staticModel2, throwPose, palms, VegetaStripBeams.FlashBall); }   // in front of his palms, not on them
			else { palms += new Vector2(VegetaStripBeams.FlashBall * 0.85f * (staticModel2.FlipH ? -1f : 1f), 0f); }   // the Great Ape: just outside his jaws
			Vector2 impact = palms + new Vector2(700f * num, 0f);
			Vector2 chest;
			if (val != null && Chest(val, out chest))
			{
				// straight ahead out of his palms; the Great Ape fires from high up, so he aims at the farthest enemy
				impact = (throwPose == VegetaMod.VegetaCode.Characters.VegetaGreatApeVisuals.IdlePath) ? FarChest(player, palms, num, chest) : palms + new Vector2(Math.Max(60f, (chest.X - palms.X) * num) * num, 0f);
			}
			Vector2 val2 = impact - palms;
			if (val2.Length() < 1f)
			{
				val2 = new Vector2(num, 0f);
			}
			val2 = val2.Normalized();
			float num2 = Math.Max(1800f, palms.DistanceTo(impact) + 700f);
			Vector2 far = palms + val2 * num2;
			Node2D val3 = new Node2D();
			((Node)val3).Name = (StringName)("VegetaFinalFlashFx");
			((CanvasItem)val3).ZIndex = 30;
			((Node)anchor).AddChild((Node)(object)val3, false, (Node.InternalMode)0);
			val3.GlobalScale = Vector2.One;
			val3.GlobalPosition = Vector2.Zero;
			Do("TrySwapToPose", () => VegetaCombatPresentation.TrySwapToPose(player.Creature, staticModel2, VegetaGreatApeBeamPoses.RaisePoseFor(staticModel2), 4.35f + longer));
			Node2D orbBack = Orb(val3, back, look);
			Node2D orbFront = Orb(val3, front, look);
			Node2D sparks = new Node2D();
			((Node)val3).AddChild((Node)(object)sparks, false, (Node.InternalMode)0);
			Node2D cone = new Node2D();
			((CanvasItem)cone).Visible = false;
			((Node)val3).AddChild((Node)(object)cone, false, (Node.InternalMode)0);
			Node2D muzzle = Orb(val3, palms, look);
			((CanvasItem)muzzle).Visible = false;
			BuildConeNodes(cone, look);
			RandomNumberGenerator rng = new RandomNumberGenerator();
			rng.Randomize();
			Tween val4 = ((Node)val3).CreateTween();
			val4.SetPauseMode((Tween.TweenPauseMode)2);
			ulong began = Time.GetTicksMsec();
			Action<float, float> fire = delegate(float f, float alpha)
			{
				VegetaStripBeams.SmoothFinalFlash(cone, (Time.GetTicksMsec() - began) / 1000f, palms, val2, num2 * f, num2, alpha, look.God);
			};
			Action<float> grow = delegate(float f)
			{
				float num4 = Mathf.Lerp(30f, 150f, f);
				SetOrb(orbBack, num4, 1f);
				SetOrb(orbFront, num4, 1f);
				UpdateSparks(sparks, rng, back, front, num4 * 0.36f, (int)Mathf.Lerp(3f, 8f, f), look);
			};
			val4.TweenMethod(Callable.From<float>(grow), (Variant)(0f), (Variant)(2.94f / 3.05f), 2.94 + longer);
			val4.TweenCallback(Callable.From((Action)delegate
			{
				Do("PlayFinalFlashThrowMotion", () => VegetaCombatPresentation.PlayFinalFlashThrowMotion(player.Creature, staticModel2));
			}));
			val4.TweenMethod(Callable.From<float>(grow), (Variant)(2.94f / 3.05f), (Variant)(1f), 0.11);
			val4.TweenCallback(Callable.From((Action)delegate
			{
				((CanvasItem)sparks).Visible = false;
			}));
			// the front ball goes to his palms with his hands and swells to the beam's; the back one shrinks away where it is (they used to vanish 0.07 s before the beam)
			val4.TweenMethod(Callable.From<float>((Action<float>)delegate(float f)
			{
				float with = f * f * (3f - 2f * f);
				SetOrb(orbBack, 150f * Mathf.Max(0f, 1f - f / 0.4f), 1f);
				orbFront.GlobalPosition = front.Lerp(palms, with);
				SetOrb(orbFront, Mathf.Lerp(150f, VegetaStripBeams.FlashBall / 0.2f, with), 1f, 1f - Mathf.Min(f / 0.3f, 1f));
			}), (Variant)(0f), (Variant)(1f), 0.07);
			val4.TweenCallback(Callable.From((Action)delegate
			{
				((CanvasItem)orbBack).Visible = false;
				((CanvasItem)orbFront).Visible = false;
				((CanvasItem)cone).Visible = true;
				((CanvasItem)muzzle).Visible = false;   // the smooth beam brings its own burst
				SetOrb(muzzle, 72f, 1f);
			}));
			val4.TweenMethod(Callable.From<float>((Action<float>)delegate(float f)
			{
				fire(f, 1f);
			}), (Variant)(0.05f), (Variant)(1f), 0.28);
			val4.TweenCallback(Callable.From((Action)delegate
			{
				Do("PlayImpactFeedback", () => VegetaCombatPresentation.PlayImpactFeedback((ShakeStrength)4, (ShakeDuration)2, true));
				Do("SpawnRadialBurst", () => VegetaCombatPresentation.SpawnRadialBurst(anchor, impact, 5f, 0.45f));
			}));
			for (int num3 = 0; num3 < 9; num3++)
			{
				val4.TweenInterval(0.05);
				val4.TweenCallback(Callable.From((Action)delegate
				{
					fire(1f, 1f);
				}));
			}
			val4.TweenMethod(Callable.From<float>((Action<float>)delegate(float f)
			{
				fire(1f, 1f - f);
				SetOrb(muzzle, 72f, 1f - f);
			}), (Variant)(0f), (Variant)(1f), 0.3);
			val4.TweenCallback(Callable.From((Action)((Node)val3).QueueFree));
		}

		private static Vector2 OnPose(Sprite2D model, Vector2 canvas, float dir)
		{
			return ((Node2D)model).ToGlobal(new Vector2((canvas.X - 1024f) * dir, canvas.Y - 1024f));
		}

		private static Node2D Orb(Node2D parent, Vector2 at, Look look)
		{
			Node2D val = new Node2D();
			((Node)parent).AddChild((Node)(object)val, false, (Node.InternalMode)0);
			val.GlobalPosition = at;
			VegetaKiBall.On(val, look.God ? VegetaKiBall.Lemon : VegetaKiBall.Gold);
			return val;
		}

		private static void SetOrb(Node2D orb, float sizeGame, float alpha, float rays = 1f)
		{
			VegetaKiBall.Set(((Node)orb).GetNodeOrNull<Sprite2D>("VegetaKiBall"), sizeGame * 0.2f, alpha, rays);
		}

		private static readonly Vector2[] s_orbAt = new Vector2[2];   // the two orbs' spots, reused

		private static void UpdateSparks(Node2D sparks, RandomNumberGenerator rng, Vector2 a, Vector2 b, float size, int perOrb, Look look)
		{
			int num = perOrb * 2;
			int num2 = 0;
			int num3 = ((!look.God) ? 1 : 2);
			while (((Node)sparks).GetChildCount(false) < num * num3)
			{
				AddStroke(sparks, look, true);
			}
			Vector2[] array = s_orbAt;
			array[0] = a; array[1] = b;
			Vector2[] array2 = VegetaMod.VegetaCode.Presentation.VegetaShapePool.Take(4);
			Vector2[] array3 = array;
			foreach (Vector2 val in array3)
			{
				for (int j = 0; j < perOrb; j++)
				{
					float num4 = rng.Randf() * ((float)Math.PI * 2f);
					Vector2 val2 = val + new Vector2(Mathf.Cos(num4), Mathf.Sin(num4)) * size * 1.2f * rng.RandfRange(0.5f, 1f);
					array2[0] = sparks.ToLocal(val2);
					for (int k = 0; k < 3; k++)
					{
						num4 += rng.RandfRange(-0.9f, 0.9f);
						val2 += new Vector2(Mathf.Cos(num4), Mathf.Sin(num4)) * size * 0.42f;
						array2[k + 1] = sparks.ToLocal(val2);
					}
					SetStroke(sparks, num2, array2, look, 3f, 1f, true);
					num2++;
				}
			}
			for (int l = num2; l < ((Node)sparks).GetChildCount(false) / num3; l++)
			{
				for (int m = 0; m < num3; m++)
				{
					((CanvasItem)((Node)sparks).GetChild(l * num3 + m, false)).Visible = false;
				}
			}
		}

		private static void AddStroke(Node2D parent, Look look, bool spark)
		{
			if (!look.God)
			{
				Line2D val = new Line2D();
				val.Width = 3f;
				val.DefaultColor = new Color(1f, 0.92f, 0.35f, 0.95f);
				((CanvasItem)val).Material = (Material)(object)Additive();
				((Node)parent).AddChild((Node)(object)val, false, (Node.InternalMode)0);
			}
			else
			{
				Line2D val2 = new Line2D();
				val2.JointMode = (Line2D.LineJointMode)2;
				Line2D val3 = new Line2D();
				((Node)parent).AddChild((Node)(object)val2, false, (Node.InternalMode)0);
				((Node)parent).AddChild((Node)(object)val3, false, (Node.InternalMode)0);
			}
		}

		private static void SetStroke(Node2D parent, int slot, Vector2[] pts, Look look, float width, float alpha, bool spark)
		{
			if (!look.God)
			{
				Line2D val = (Line2D)((Node)parent).GetChild(slot, false);
				val.Points = pts;
				((CanvasItem)val).Visible = true;
				return;
			}
			Line2D val2 = (Line2D)((Node)parent).GetChild(slot * 2, false);
			Line2D val3 = (Line2D)((Node)parent).GetChild(slot * 2 + 1, false);
			val2.Width = width * 3.2f;
			val2.DefaultColor = new Color(0.35f, 0.65f, 1f, 0.7f * alpha);
			val3.Width = width;
			val3.DefaultColor = new Color(0.95f, 0.99f, 1f, 1f * alpha);
			val2.Points = pts;
			val3.Points = pts;
			((CanvasItem)val2).Visible = true;
			((CanvasItem)val3).Visible = true;
		}

		private static void BuildConeNodes(Node2D cone, Look look)
		{
			for (int i = 0; i < 3; i++)
			{
				Polygon2D val = new Polygon2D();
				((CanvasItem)val).Material = (Material)(object)Additive();
				((Node)cone).AddChild((Node)(object)val, false, (Node.InternalMode)0);
			}
			if (look.God)
			{
				for (int j = 0; j < 6; j++)
				{
					AddStroke(cone, look, false);
				}
			}
		}

		private static void UpdateCone(Node2D cone, RandomNumberGenerator rng, Vector2 from, Vector2 to, float startGame, float endGame, float alpha, Look look)
		{
			VegetaStripBeams.UpdateCone(cone, rng, from, to, startGame, endGame, alpha, look.God);
		}

		private static CanvasItemMaterial Additive()
		{
			if (s_add == null)
			{
				s_add = new CanvasItemMaterial();
				s_add.BlendMode = (CanvasItemMaterial.BlendModeEnum)1;
			}
			return s_add;
		}

		private static ImageTexture Glow()
		{
			return VegetaLookCraft.FinalFlashGlow();
		}

		private static bool Chest(Creature creature, out Vector2 at)
		{
			at = Vector2.Zero;
			try
			{
				return VegetaCombatPresentation.TryGetCreatureChestWorld(creature, out at);
			}
			catch (Exception ex)
			{
				GD.PrintErr("[Vegeta][Vfx] Final Flash helper " + "TryGetCreatureChestWorld skipped: " + ex.Message);
				return false;
			}
		}

		// the chest farthest along the way he faces; the closest enemy's when there is none
		private static Vector2 FarChest(Player player, Vector2 from, float facing, Vector2 closest)
		{
			Vector2 best = closest;
			if (player.Creature == null || player.Creature.CombatState == null)
			{
				return best;
			}
			foreach (Creature enemy in player.Creature.CombatState.HittableEnemies)
			{
				Vector2 at;
				if (enemy != null && enemy.IsAlive && Chest(enemy, out at) && (at.X - from.X) * facing > (best.X - from.X) * facing)
				{
					best = at;
				}
			}
			return best;
		}

		private static void Do(string name, Action call)
		{
			try
			{
				call();
			}
			catch (Exception ex)
			{
				GD.PrintErr("[Vegeta][Vfx] Final Flash helper " + name + " skipped: " + ex.Message);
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
				GD.PrintErr("[Vegeta][Vfx] Final Flash helper " + name + " skipped: " + ex.Message);
				return null;
			}
		}

	}
}
