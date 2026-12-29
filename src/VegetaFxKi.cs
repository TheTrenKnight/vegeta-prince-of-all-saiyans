using System;
using Godot;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using VegetaMod.VegetaCode.Cards;
using VegetaMod.VegetaCode.Presentation;
using VegetaMod.VegetaCode.Patches;

namespace VegetaMod.VegetaCode.Characters
{
	public static class VegetaFxKi
	{
		private static readonly Color KiOrange;

		private static int _hitCount;

		private static readonly Vector2 DefaultOrigin;

		private static Vector2 FormOrigin(Creature caster)
		{
			if (caster != null)
			{
				switch (VegetaAura.CurrentForm(caster))
				{
				case VegetaAuraForm.SuperSaiyan3:
					return new Vector2(105f, -58f);
				case VegetaAuraForm.SuperSaiyan4:
					return new Vector2(50f, -43f);
				}
			}
			return DefaultOrigin;
		}

		public static Vector2 BeamOrigin(Sprite2D model, Creature caster)
		{
			if (VegetaRapidFirePose.UseOrbOrigin(model, caster))
			{
				return VegetaRapidFirePose.OrbOrigin(model);
			}
			if (VegetaSsj4GalickOrigin.UseSsj4GalickOrigin(model, caster))
			{
				return VegetaSsj4GalickOrigin.Ssj4GalickOrigin(model);
			}
			if (VegetaSsj4ShineBeams.UseShineOrigin(model, caster))
			{
				return VegetaSsj4ShineBeams.ShineOrigin(model);
			}
			if (VegetaEvolvedGalickOrigin.UseEvolvedGalickOrigin(model, caster))
			{
				return VegetaEvolvedGalickOrigin.EvolvedGalickOrigin(model);
			}
			Vector2 origin;
			if (VegetaChargeAndGalickPoses.TryOrigin(model, caster, out origin))
			{
				return origin;
			}
			Vector2 val = FormOrigin(caster);
			return ((Node2D)model).GlobalPosition + new Vector2(val.X * (model.FlipH ? (-1f) : 1f), val.Y);
		}

		public static Vector2 BeamEnd(Sprite2D model, Creature target, Vector2 origin, Player player)
		{
			return VegetaKiArt.BeamTip(model, target, origin, player);
		}

		public static Func<Creature, Node2D> HitMaker(KiHitStyle style, float size, Color? ki, float facing)
		{
			Color colour = (ki.HasValue ? ki.Value : KiOrange);
			return delegate(Creature enemy)
			{
				return Hit(enemy, style, size, colour, facing);
			};
		}

		// Vegeta's palm hit, its sparks flying away from him
		public static Func<Creature, Node2D> PalmFrom(Creature me, float size)
		{
			return delegate(Creature enemy)
			{
				try
				{
					Node2D val = HolderAtChest("VegetaKiHitFx", enemy);
					Palm(val, size, KiOrange.Lerp(Colors.White, 0.72f), KiOrange, SideOf(me, enemy));
					return val;
				}
				catch (Exception ex)
				{
					GD.PrintErr("[Vegeta][Vfx] Ki hit vfx failed: " + ex);
					return null;
				}
			};
		}

		// -1: <foe> stands to the left of <me>; else 1
		public static float SideOf(Creature me, Creature foe)
		{
			NCombatRoom room = NCombatRoom.Instance;
			NCreature a = ((room == null || me == null) ? null : room.GetCreatureNode(me));
			NCreature b = ((room == null || foe == null) ? null : room.GetCreatureNode(foe));
			return (a != null && b != null && ((Control)b).GlobalPosition.X < ((Control)a).GlobalPosition.X) ? (-1f) : 1f;
		}

		public static Func<Creature, Node2D> BlastHitMaker(bool echo)
		{
			return (Creature enemy) => BlastHit(enemy, echo);
		}

		public static Node2D HolderAtChest(string name, Creature enemy)
		{
			return VegetaRunAndUiHooks.HolderAtChest(name, enemy);
		}

		public static Node2D Hit(Creature enemy, KiHitStyle style, float size, Color ki, float facing)
		{
			try
			{
				Color core = ki.Lerp(Colors.White, 0.72f);
				int n = _hitCount++;
				Node2D val = HolderAtChest("VegetaKiHitFx", enemy);
				if (facing < 0f)
				{
					Color pale = ki.Lerp(Colors.White, 0.62f);
					VegetaKiHits.Punch(val, size, new Vector3[] { new Vector3(ki.R, ki.G, ki.B), new Vector3(pale.R, pale.G, pale.B) }, facing);
					return val;
				}
				switch (style)
				{
				case KiHitStyle.Palm:
					Palm(val, size, core, ki, facing);
					break;
				case KiHitStyle.Slash:
					Slash(val, size, core, ki, n, facing);
					break;
				default:
					Fist(val, size, core, ki, n, facing);
					break;
				}
				return val;
			}
			catch (Exception ex)
			{
				GD.PrintErr("[Vegeta][Vfx] Ki hit vfx failed: " + ex);
				return null;
			}
		}

		public static void Fist(Node2D holder, float size, Color core, Color ki, int n, float facing)
		{
			VegetaKiArt.KiFist(holder, size, core, ki, n, facing);
		}

		public static void Palm(Node2D holder, float size, Color core, Color ki, float facing)
		{
			VegetaKiArt.KiPalm(holder, size, core, ki, facing);
		}

		public static void Slash(Node2D holder, float size, Color core, Color ki, int n, float facing)
		{
			VegetaKiArt.KiSlash(holder, size, core, ki, n, facing);
		}

		public static Node2D BlastHit(Creature enemy, bool echo)
		{
			return VegetaKiArt.KiBlastImpact(enemy, echo);
		}

		public static void Shot(Player player, CardPlay cardPlay, bool echo)
		{
			VegetaKiArt.KiBlastShot(player, cardPlay, echo);
		}

		static VegetaFxKi()
		{
			KiOrange = new Color(1f, 0.62f, 0.16f, 1f);
			DefaultOrigin = new Vector2(50f, -58f);
		}
	}
}
