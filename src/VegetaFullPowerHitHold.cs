using System;
using System.Collections.Generic;
using System.Reflection;
using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using VegetaMod.VegetaCode.Characters;
using VegetaMod.VegetaCode.Cards;

namespace VegetaMod.VegetaCode.Presentation
{
	public static class VegetaFullPowerHitHold
	{

		public static readonly Dictionary<ulong, ulong> s_holdUntilMs = new Dictionary<ulong, ulong>();

		// the game resets the fight: the holds of the old fight's sprites are let go (the table never removed an entry before)
		public static void ForgetFights() { s_holdUntilMs.Clear(); NoCaster(); }

		public static void NoCaster()
		{
			VegetaCombatPresentation._full_power_final_explosionCaster = null;
			VegetaCombatPresentation._full_power_final_explosionCasterModel = null;
			VegetaCombatPresentation._full_power_final_explosionHitIndex = 0;
		}

		public static Node2D FullPowerHitHeld(Creature enemy)
		{
			try
			{
				Sprite2D val = VegetaCombatPresentation._full_power_final_explosionCasterModel;
				if (val != null && GodotObject.IsInstanceValid((GodotObject)(object)val))
				{
					s_holdUntilMs[((GodotObject)val).GetInstanceId()] = Time.GetTicksMsec() + 449;
				}
			}
			catch (Exception ex)
			{
				GD.PrintErr("[Vegeta][Vfx] full power pose hold failed: " + ex.Message);
			}
			return VegetaFullPowerHitVfx.FullPowerHit(enemy);
		}
	}
}
