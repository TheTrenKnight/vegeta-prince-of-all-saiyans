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

		public static Node2D DirtyFireworksHit(Creature enemy)
		{
			try
			{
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
				Sprite2D burst = VegetaKiMoves.Ball(holder, VegetaKiMoves.Purple);
				VegetaKiMoves.Sparks sparks = new VegetaKiMoves.Sparks(holder, VegetaKiMoves.Purple, 30, 420f, 860f, 900f, 0.46f, 21 + num2, 8f, 0.09f);
				Tween val2 = ((Node)holder).CreateTween();
				val2.TweenMethod(Callable.From<float>((Action<float>)delegate(float u)
				{
					if (!GodotObject.IsInstanceValid((GodotObject)(object)holder) || !((Node)holder).IsInsideTree())
					{
						return;
					}
					float go = VegetaKiMoves.Out(u / 0.2f);
					Vector2 at = holder.GlobalPosition + new Vector2(-70f + (float)num2 * 34f + 38f * go, -46f + (float)num2 * 24f - 8f * go);
					VegetaKiMoves.SetBurst(burst, at, 70f, u, 0.36f, u + (float)num2 * 3f);
					sparks.Set(at, u);
				}), (Variant)(0f), (Variant)(0.48f), 0.48);
				val2.TweenCallback(Callable.From((Action)delegate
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
