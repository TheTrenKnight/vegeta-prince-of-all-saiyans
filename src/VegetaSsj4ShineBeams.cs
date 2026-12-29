using System;
using System.Collections.Generic;
using System.Reflection;
using Godot;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Combat;
using VegetaMod.VegetaCode.Characters;
using VegetaMod.VegetaCode.Powers;
using VegetaMod.VegetaCode.Cards;

namespace VegetaMod.VegetaCode.Presentation
{
	public static class VegetaSsj4ShineBeams
	{
		private const string Raise = "res://Vegeta/Images/Charui/vegeta_combat_model_final_flash_raise_pose";

		private const string Throw = "res://Vegeta/Images/Charui/vegeta_combat_model_final_flash_throw_pose";

		private static readonly Vector2 Ssj4Back;

		private static readonly Vector2 Ssj4Front;

		private static readonly Vector2 Ssj4Fire;

		private static CanvasItemMaterial s_add;

		private static string Own(Sprite2D model)
		{
			Creature val = CreatureOf((Node)(object)model);
			if (val == null || val.IsDead || val.HasPower<VegetaGreatApePower>())
			{
				return null;
			}
			if (val.HasPower<VegetaSuperSaiyan4Power>())
			{
				return "ssj4";
			}
			if (val.HasPower<VegetaUltraEgoDestroyerPower>())
			{
				return "destroyer";
			}
			return null;
		}

		private static bool Has(string stem, string own)
		{
			if (own != null)
			{
				return ResourceLoader.Exists(stem + "_" + own + ".png", "");
			}
			return false;
		}

		public static string RaisePoseFor(Sprite2D model)
		{
			string text = Own(model);
			if (!Has("res://Vegeta/Images/Charui/vegeta_combat_model_final_flash_raise_pose", text))
			{
				return VegetaSsj3BeamPoses.RaisePoseFor(model);
			}
			return "res://Vegeta/Images/Charui/vegeta_combat_model_final_flash_raise_pose_" + text + ".png";
		}

		public static string ThrowPoseFor(Sprite2D model)
		{
			string text = Own(model);
			if (!Has("res://Vegeta/Images/Charui/vegeta_combat_model_final_flash_throw_pose", text))
			{
				return VegetaSsj3BeamPoses.ThrowPoseFor(model);
			}
			return "res://Vegeta/Images/Charui/vegeta_combat_model_final_flash_throw_pose_" + text + ".png";
		}

		public static Vector2 ChargeBack(Sprite2D model)
		{
			if (!(Own(model) == "ssj4") || !Has("res://Vegeta/Images/Charui/vegeta_combat_model_final_flash_raise_pose", "ssj4"))
			{
				return VegetaSsj3BeamPoses.ChargeBack(model);
			}
			return Ssj4Back;
		}

		public static Vector2 ChargeFront(Sprite2D model)
		{
			if (!(Own(model) == "ssj4") || !Has("res://Vegeta/Images/Charui/vegeta_combat_model_final_flash_raise_pose", "ssj4"))
			{
				return VegetaSsj3BeamPoses.ChargeFront(model);
			}
			return Ssj4Front;
		}

		public static Vector2 Fire(Sprite2D model)
		{
			if (!(Own(model) == "ssj4") || !Has("res://Vegeta/Images/Charui/vegeta_combat_model_final_flash_throw_pose", "ssj4"))
			{
				return VegetaSsj3BeamPoses.Fire(model);
			}
			return Ssj4Fire;
		}

		public static bool ShineReady(Sprite2D model, CardPlay cardPlay)
		{
			try
			{
				CardModel val = ((cardPlay != null) ? cardPlay.Card : null);
				return val != null && ((AbstractModel)val).Id != (ModelId)null && string.Equals(((AbstractModel)val).Id.Entry, "VEGETAMOD-VEGETA_FINAL_SHINE_ATTACK", StringComparison.OrdinalIgnoreCase) && Own(model) == "ssj4" && Has("res://Vegeta/Images/Charui/vegeta_combat_model_final_flash_raise_pose", "ssj4") && Has("res://Vegeta/Images/Charui/vegeta_combat_model_final_flash_throw_pose", "ssj4");
			}
			catch (Exception __caught1) { VegetaMod.VegetaCode.Characters.VegetaLog.Caught(__caught1, "VegetaSsj4ShineBeams");
				return false;
			}
		}

		public static void GalickSwap(Creature creature, Sprite2D model, CardPlay cardPlay)
		{
			if (!ShineReady(model, cardPlay))
			{
				Do("TrySwapToGalickGunPose", () => VegetaCombatPresentation.TrySwapToGalickGunPose(creature, model));
			}
		}

		public static void GalickBeam(Player player, CardPlay cardPlay, Node visualsRoot, Sprite2D model)
		{
			if (!ShineReady(model, cardPlay))
			{
				Do("TryPlayGalickGunBeamVfx", () => VegetaCombatPresentation.TryPlayGalickGunBeamVfx(player, cardPlay, visualsRoot, model));
				return;
			}
			try
			{
				Shine(player, cardPlay, visualsRoot, model);
			}
			catch (Exception ex)
			{
				GD.PrintErr("[Vegeta][Vfx] Final Shine charge skipped: " + ex.Message);
				Do("TryPlayGalickGunBeamVfx", () => VegetaCombatPresentation.TryPlayGalickGunBeamVfx(player, cardPlay, visualsRoot, model));
			}
		}

		private static void Shine(Player player, CardPlay cardPlay, Node visualsRoot, Sprite2D model)
		{
			Node obj = visualsRoot;
			Node2D val = (Node2D)(object)((obj is Node2D) ? obj : null);
			if (val == null || model == null || player == null)
			{
				return;
			}
			if (cardPlay != null && cardPlay.Target != null)
			{
				VegetaFormVisuals.RefreshFacingToTarget(player.Creature, cardPlay.Target);
			}
			float num = (model.FlipH ? (-1f) : 1f);
			Vector2 at = ((Node2D)model).ToGlobal(new Vector2((Ssj4Back.X - 1024f) * num, Ssj4Back.Y - 1024f));
			Vector2 at2 = ((Node2D)model).ToGlobal(new Vector2((Ssj4Front.X - 1024f) * num, Ssj4Front.Y - 1024f));
			Node2D val2 = new Node2D();
			((Node)val2).Name = (StringName)("VegetaFinalShineFx");
			((CanvasItem)val2).ZIndex = 30;
			((Node)val).AddChild((Node)(object)val2, false, (Node.InternalMode)0);
			val2.GlobalScale = Vector2.One;
			val2.GlobalPosition = Vector2.Zero;
			Do("TrySwapToPose", () => VegetaCombatPresentation.TrySwapToPose(player.Creature, model, "res://Vegeta/Images/Charui/vegeta_combat_model_final_flash_raise_pose_ssj4.png", 1.94f));
			Node2D orbBack = Orb(val2, at);
			Node2D orbFront = Orb(val2, at2);
			Tween val3 = ((Node)val2).CreateTween();
			val3.SetPauseMode((Tween.TweenPauseMode)2);
			val3.TweenMethod(Callable.From<float>((Action<float>)delegate(float f)
			{
				float sizeGame = Mathf.Lerp(30f, 150f, f) * (1f + 0.06f * Mathf.Sin(f * 40f));
				SetOrb(orbBack, sizeGame, 1f);
				SetOrb(orbFront, sizeGame, 1f);
			}), (Variant)(0f), (Variant)(1f), 1.05);
			val3.TweenCallback(Callable.From((Action)delegate
			{
				Texture2D val4 = ResourceLoader.Load<Texture2D>("res://Vegeta/Images/Charui/vegeta_combat_model_final_flash_throw_pose_ssj4.png", (string)null, (ResourceLoader.CacheMode)1);
				if (val4 != null && GodotObject.IsInstanceValid((GodotObject)(object)model))
				{
					Do("CrossfadeTexture", () => VegetaCombatPresentation.CrossfadeTexture(model, val4, 0.1f));
				}
			}));
			// as in Final Flash: the front ball goes to his palms with his hands, the back one shrinks away, and the beam comes out of the ball
			Vector2 palms = VegetaChargeOrb.InFront(model, "res://Vegeta/Images/Charui/vegeta_combat_model_final_flash_throw_pose_ssj4.png", ShineOrigin(model), VegetaStripBeams.GalickBall);
			val3.TweenMethod(Callable.From<float>((Action<float>)delegate(float f)
			{
				float with = f * f * (3f - 2f * f);
				SetOrb(orbBack, 150f * Mathf.Max(0f, 1f - f / 0.4f), 1f);
				orbFront.GlobalPosition = at2.Lerp(palms, with);
				SetOrb(orbFront, Mathf.Lerp(150f, VegetaStripBeams.GalickBall / 0.2f, with), 1f, 1f - Mathf.Min(f / 0.3f, 1f));
			}), (Variant)(0f), (Variant)(1f), 0.07);
			val3.TweenCallback(Callable.From((Action)delegate
			{
				((CanvasItem)orbBack).Visible = false;
				((CanvasItem)orbFront).Visible = false;
				if (GodotObject.IsInstanceValid((GodotObject)(object)model)) { VegetaChargeOrb.Leave(model, palms, VegetaStripBeams.GalickBall); }
				Do("TryPlayGalickGunBeamVfx", () => VegetaCombatPresentation.TryPlayGalickGunBeamVfx(player, cardPlay, visualsRoot, model));
			}));
			val3.TweenInterval(1.2);
			val3.TweenCallback(Callable.From((Action)((Node)val2).QueueFree));
		}

		public static bool UseShineOrigin(Sprite2D model, Creature caster)
		{
			return VegetaFrames.UseShineOrigin(model, caster);
		}

		public static Vector2 ShineOrigin(Sprite2D model)
		{
			float num = (model.FlipH ? (-1f) : 1f);
			return ((Node2D)model).ToGlobal(new Vector2((Ssj4Fire.X - 1024f) * num, Ssj4Fire.Y - 1024f));
		}

		private static Node2D Orb(Node2D parent, Vector2 at)
		{
			Node2D val = new Node2D();
			((Node)parent).AddChild((Node)(object)val, false, (Node.InternalMode)0);
			val.GlobalPosition = at;
			VegetaKiBall.On(val, VegetaKiBall.Green);
			return val;
		}

		private static void SetOrb(Node2D orb, float sizeGame, float alpha, float rays = 1f)
		{
			VegetaKiBall.Set(((Node)orb).GetNodeOrNull<Sprite2D>("VegetaKiBall"), sizeGame * 0.2f, alpha, rays);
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
			return VegetaLookCraft.FinalShineGlow();
		}

		private static Creature CreatureOf(Node node)
		{
			while (node != null)
			{
				NCreature val = (NCreature)(object)((node is NCreature) ? node : null);
				if (val != null)
				{
					return val.Entity;
				}
				node = node.GetParent();
			}
			return null;
		}

		private static void Do(string name, Action call)
		{
			try
			{
				call();
			}
			catch (Exception ex)
			{
				GD.PrintErr("[Vegeta][Vfx] helper " + name + " skipped: " + ex.Message);
			}
		}

		static VegetaSsj4ShineBeams()
		{
			Ssj4Back = new Vector2(665f, 395f);
			Ssj4Front = new Vector2(1550f, 855f);
			Ssj4Fire = new Vector2(1632f, 1147f);
		}
	}
}
