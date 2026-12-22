using System;
using System.Collections.Generic;
using System.Reflection;
using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using VegetaMod.VegetaCode.Characters;
using VegetaMod.VegetaCode.Cards;

namespace VegetaMod.VegetaCode.Presentation
{
	public static class VegetaDirtyFireworksVfx
	{

		private static Texture2D s_flashTex;

		private static Material Additive()
		{
			object obj = VegetaCombatPresentation.CreateAdditiveMaterial();
			return (Material)((obj is Material) ? obj : null);
		}

		private static Texture2D FlashTexture()
		{
			if (s_flashTex == null)
			{
				object obj = VegetaCombatPresentation.CreateRadialGlowTexture(128, new Color(0.95f, 0.85f, 1f, 1f), new Color(0.62f, 0.22f, 1f, 1f));
				s_flashTex = (Texture2D)((obj is Texture2D) ? obj : null);
			}
			return s_flashTex;
		}

		public static Node2D DirtyFireworksHit(Creature enemy)
		{
			try
			{
				if (!ResourceLoader.Exists("res://Vegeta/Images/Vfx/vegeta_dirty_fireworks_burst.png", ""))
				{
					GD.PrintErr("[Vegeta][Vfx] burst texture missing: res://Vegeta/Images/Vfx/vegeta_dirty_fireworks_burst.png");
					return null;
				}
				Texture2D val = ResourceLoader.Load<Texture2D>("res://Vegeta/Images/Vfx/vegeta_dirty_fireworks_burst.png", (string)null, (ResourceLoader.CacheMode)1);
				if (val == null)
				{
					return null;
				}
				int num = VegetaCombatPresentation._dirtyFireworksHitIndex;
				VegetaCombatPresentation._dirtyFireworksHitIndex = num + 1;
				int num2 = num & 3;
				Node2D holder = new Node2D();
				((Node)holder).Name = (StringName)("VegetaDirtyFireworksFx");
				((CanvasItem)holder).ZIndex = 31;
				Vector2 chest;
				if (VegetaCombatPresentation.TryGetCreatureChestWorld(enemy, out chest))
				{
					((Node)holder).TreeEntered += delegate
					{
						if (GodotObject.IsInstanceValid((GodotObject)(object)holder))
						{
							holder.GlobalPosition = chest;
						}
					};
				}
				Sprite2D flash = new Sprite2D();
				flash.Texture = FlashTexture();
				flash.Centered = true;
				((CanvasItem)flash).Material = Additive();
				((CanvasItem)flash).Modulate = new Color(1f, 1f, 1f, 0.6f);
				((Node2D)flash).Scale = new Vector2(0.88f, 0.88f);
				((CanvasItem)flash).ZIndex = -1;
				((Node)holder).AddChild((Node)(object)flash, false, (Node.InternalMode)0);
				Tween val2 = ((Node)flash).CreateTween();
				val2.SetParallel(true);
				val2.TweenProperty((GodotObject)(object)flash, (NodePath)("scale"), (Variant)(new Vector2(1.15f, 0.95f)), 0.16).SetTrans((Tween.TransitionType)5).SetEase((Tween.EaseType)1);
				val2.TweenProperty((GodotObject)(object)flash, (NodePath)("modulate:a"), (Variant)(0f), 0.2).SetTrans((Tween.TransitionType)4).SetEase((Tween.EaseType)0);
				val2.Chain().TweenCallback(Callable.From((Action)delegate
				{
					VegetaCombatPresentation.FreeIfValid(flash);
				}));
				float num3 = 390f / (float)Math.Max(val.GetHeight(), 1);
				Vector2 position = default(Vector2);
				position = new Vector2(-70f + (float)num2 * 34f, -46f + (float)num2 * 24f);
				float rotation = Mathf.DegToRad(-10f + (float)num2 * 6f);
				Sprite2D val3 = new Sprite2D();
				val3.Texture = val;
				val3.Centered = true;
				((CanvasItem)val3).Material = Additive();
				((CanvasItem)val3).Modulate = new Color(0.62f, 0.22f, 1f, 1f);
				((Node2D)val3).Scale = new Vector2(num3 * 0.82f, num3 * 0.82f);
				((Node2D)val3).Position = position;
				((Node2D)val3).Rotation = rotation;
				((Node)holder).AddChild((Node)(object)val3, false, (Node.InternalMode)0);
				Sprite2D val4 = new Sprite2D();
				val4.Texture = val;
				val4.Centered = true;
				((CanvasItem)val4).Modulate = new Color(0.95f, 0.85f, 1f, 0.42f);
				((Node2D)val4).Scale = new Vector2(num3 * 0.82f, num3 * 0.82f);
				((Node2D)val4).Position = position;
				((Node2D)val4).Rotation = rotation;
				((Node)holder).AddChild((Node)(object)val4, false, (Node.InternalMode)0);
				Tween val5 = ((Node)holder).CreateTween();
				val5.SetParallel(true);
				val5.TweenProperty((GodotObject)(object)val4, (NodePath)("scale"), (Variant)(new Vector2(num3 * 1.12f, num3 * 1.12f)), 0.2).SetTrans((Tween.TransitionType)7).SetEase((Tween.EaseType)1);
				val5.TweenProperty((GodotObject)(object)val4, (NodePath)("position"), (Variant)(((Node2D)val4).Position + new Vector2(38f, -8f)), 0.2).SetTrans((Tween.TransitionType)1).SetEase((Tween.EaseType)1);
				val5.TweenProperty((GodotObject)(object)val4, (NodePath)("modulate:a"), (Variant)(0f), 0.24).SetDelay(0.06);
				val5.TweenProperty((GodotObject)(object)val3, (NodePath)("scale"), (Variant)(new Vector2(num3 * 1.12f, num3 * 1.12f)), 0.2).SetTrans((Tween.TransitionType)7).SetEase((Tween.EaseType)1);
				val5.TweenProperty((GodotObject)(object)val3, (NodePath)("position"), (Variant)(((Node2D)val3).Position + new Vector2(38f, -8f)), 0.2).SetTrans((Tween.TransitionType)1).SetEase((Tween.EaseType)1);
				val5.TweenProperty((GodotObject)(object)val3, (NodePath)("modulate:a"), (Variant)(0f), 0.24).SetDelay(0.06);
				val5.Chain().TweenCallback(Callable.From((Action)delegate
				{
					if (GodotObject.IsInstanceValid((GodotObject)(object)holder))
					{
						((Node)holder).QueueFree();
					}
				}));
				return holder;
			}
			catch (Exception ex)
			{
				GD.PrintErr("[Vegeta][Vfx] Dirty Fireworks vfx failed: " + ex);
				return null;
			}
		}
	}
}
