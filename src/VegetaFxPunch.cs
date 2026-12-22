using System;
using Godot;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Nodes.Vfx.Utilities;
using VegetaMod.VegetaCode.Cards;
using VegetaMod.VegetaCode.Presentation;

namespace VegetaMod.VegetaCode.Characters
{
	public static class VegetaFxPunch
	{

		public static void Feedback(ShakeStrength strength, ShakeDuration duration, bool hitStop)
		{
			VegetaFxCraft.Feedback(strength, duration, hitStop);
		}

		public static void Schedule(Sprite2D model, Node visualsRoot, Player player, CardPlay cardPlay, int punches)
		{
			SceneTree val = ((model != null) ? ((Node)model).GetTree() : null);
			Node2D anchor = (Node2D)(object)((visualsRoot is Node2D) ? visualsRoot : null);
			if (val == null || anchor == null)
			{
				return;
			}
			int num = Math.Max(1, Math.Min(5, punches));
			for (int i = 0; i < num; i++)
			{
				val.CreateTimer((double)(0.06f + (float)i * 0.21f), true, false, false).Timeout += delegate
				{
					try
					{
						if (GodotObject.IsInstanceValid((GodotObject)(object)model) && GodotObject.IsInstanceValid((GodotObject)(object)anchor))
						{
							WindStreak(anchor, model, model.FlipH ? (-1f) : 1f);
						}
					}
					catch (Exception __caught1) { VegetaMod.VegetaCode.Characters.VegetaLog.Caught(__caught1, "VegetaFxPunch");
					}
				};
				val.CreateTimer((double)(0.115f + (float)i * 0.21f), true, false, false).Timeout += delegate
				{
					try
					{
						Feedback((ShakeStrength)1, (ShakeDuration)1, false);
						foreach (Creature item in VegetaFxKit.BeamVictims(player, cardPlay))
						{
							VegetaPoseEventAndVfxFixes.MeleeImpact(item);
						}
					}
					catch (Exception __caught2) { VegetaMod.VegetaCode.Characters.VegetaLog.Caught(__caught2, "VegetaFxPunch");
					}
				};
			}
		}

		public static void WindStreak(Node2D anchor, Sprite2D model, float dir)
		{
			VegetaFxCraft.WindStreak(anchor, model, dir);
		}

		public static void Impact(Creature enemy)
		{
			VegetaFxCraft.Impact(enemy);
		}
	}
}
