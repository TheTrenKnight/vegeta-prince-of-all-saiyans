using System;
using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Combat;
using VegetaMod.VegetaCode.Powers;
using VegetaMod.VegetaCode.Cards;

namespace VegetaMod.VegetaCode.Presentation
{
	public static class VegetaSsj3BeamPoses
	{
		private const string Raise = "res://Vegeta/Images/Charui/vegeta_combat_model_final_flash_raise_pose";

		private const string Throw = "res://Vegeta/Images/Charui/vegeta_combat_model_final_flash_throw_pose";

		public static string RaisePoseFor(Sprite2D model)
		{
			if (!IsSsj3(model))
			{
				return VegetaRaiseThrowPoses.RaisePoseFor(model);
			}
			return Pick("res://Vegeta/Images/Charui/vegeta_combat_model_final_flash_raise_pose_ssj3.png", "res://Vegeta/Images/Charui/vegeta_combat_model_final_flash_raise_pose.png");
		}

		public static string ThrowPoseFor(Sprite2D model)
		{
			if (!IsSsj3(model))
			{
				return VegetaRaiseThrowPoses.ThrowPoseFor(model);
			}
			return Pick("res://Vegeta/Images/Charui/vegeta_combat_model_final_flash_throw_pose_ssj3.png", "res://Vegeta/Images/Charui/vegeta_combat_model_final_flash_throw_pose.png");
		}

		public static Vector2 ChargeBack(Sprite2D model)
		{
			return VegetaFrames.FinalFlashBack(model);
		}

		public static Vector2 ChargeFront(Sprite2D model)
		{
			return VegetaFrames.FinalFlashFront(model);
		}

		public static Vector2 Fire(Sprite2D model)
		{
			return VegetaFrames.FinalFlashPalm(model);
		}

		private static string Pick(string own, string fallback)
		{
			if (!ResourceLoader.Exists(own, ""))
			{
				return fallback;
			}
			return own;
		}

		private static bool IsSsj3(Sprite2D model)
		{
			try
			{
				Creature val = CreatureOf((Node)(object)model);
				if (val == null || VegetaRaiseThrowPoses.FormSuffix(val) != "ssj")
				{
					return false;
				}
				VegetaSuperSaiyanPower power = val.GetPower<VegetaSuperSaiyanPower>();
				return power != null && ((PowerModel)power).Amount >= 3;
			}
			catch (Exception ex)
			{
				GD.PrintErr("[Vegeta] Final Flash SSJ3 check skipped: " + ex.Message);
				return false;
			}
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
	}
}
