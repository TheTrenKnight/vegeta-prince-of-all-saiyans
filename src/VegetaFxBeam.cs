using System;
using Godot;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using VegetaMod.VegetaCode.Cards;
using VegetaMod.VegetaCode.Presentation;

namespace VegetaMod.VegetaCode.Characters
{
	public static class VegetaFxBeam
	{

		private static readonly Color DefaultBeam;

		private static readonly Color DefaultCore;

		private static readonly Color Purple;

		private static readonly Color PurpleCore;

		private static readonly Color Green;

		private static readonly Color GreenCore;

		public static bool Beam(Node container, Vector2 from, Vector2 to, Color beamColor, Color coreColor, float thickness, float grow, float hold, float fade, bool dark, float orbScale)
		{
			return VegetaKiArt.ShaderBeam(container, from, to, beamColor, coreColor, thickness, grow, hold, fade, dark, orbScale);
		}

		private static void Colours(string cardId, out Color beam, out Color core)
		{
			if (string.Equals(cardId, "VEGETAMOD-VEGETA_GALICK_GUN", StringComparison.OrdinalIgnoreCase) || string.Equals(cardId, "VEGETAMOD-VEGETA_FATHER_SON_GALICK_GUN", StringComparison.OrdinalIgnoreCase))
			{
				beam = Purple;
				core = PurpleCore;
			}
			else if (string.Equals(cardId, "VEGETAMOD-VEGETA_FINAL_SHINE_ATTACK", StringComparison.OrdinalIgnoreCase))
			{
				beam = Green;
				core = GreenCore;
			}
			else
			{
				beam = DefaultBeam;
				core = DefaultCore;
			}
		}

		public static void Galick(Player player, CardPlay cardPlay, Node visualsRoot, Sprite2D model)
		{
			try
			{
				Node2D val = (Node2D)(object)((visualsRoot is Node2D) ? visualsRoot : null);
				if (val == null || model == null)
				{
					return;
				}
				Creature target = VegetaFxKit.MainTarget(player, cardPlay);
				if (cardPlay.Target != null)
				{
					VegetaFormVisuals.RefreshFacingToTarget(player.Creature, cardPlay.Target);
				}
				Vector2 val2 = VegetaFxKi.BeamOrigin(model, (player != null) ? player.Creature : null);
				Vector2 mouth;
				if (!VegetaGreatApeBeam.TryMouthOrigin(model, (player != null) ? player.Creature : null, out mouth))
				{
					val2 = VegetaChargeOrb.InFront(model, VegetaFrames.ShownPath(model), val2, VegetaStripBeams.GalickBall);   // the ball in front of his palms, not on them
				}
				else if (VegetaFrames.ShownPath(model) == VegetaMod.VegetaCode.Characters.VegetaGreatApeVisuals.IdlePath)
				{
					val2 += new Vector2(VegetaStripBeams.GalickBall * 0.85f * (model.FlipH ? -1f : 1f), 0f);   // the Great Ape: just outside his jaws, so his face stays clear
				}
				Vector2 to = VegetaFxKi.BeamEnd(model, target, val2, player);
				CardModel card = cardPlay.Card;
				Color beam;
				Color core;
				Colours((card != null) ? ((AbstractModel)card).Id.Entry : null, out beam, out core);
				VegetaStripBeams.SmoothGalick(val, val2, to, beam, model);
			}
			catch (Exception ex)
			{
				GD.PrintErr("[Vegeta][Vfx] GalickGun beam failed: " + ex);
			}
		}

		public static bool GalickShader(Node2D anchor, Vector2 from, Vector2 to, Color beam, Color core)
		{
			return VegetaStripBeams.GalickShader(anchor, from, to, beam, core);
		}

		public static void GalickFromTexture(Node2D anchor, Vector2 from, Vector2 to, Texture2D tex)
		{
			VegetaKiArt.TexturedGalick(anchor, from, to, tex);
		}

		public static void GalickPlain(Node2D anchor, Vector2 from, Vector2 to)
		{
			VegetaKiArt.PlainGalick(anchor, from, to);
		}

		static VegetaFxBeam()
		{
			DefaultBeam = new Color(0.25f, 0.62f, 1f, 1f);
			DefaultCore = new Color(0.88f, 0.97f, 1f, 1f);
			Purple = new Color(0.62f, 0.22f, 1f, 1f);
			PurpleCore = new Color(0.95f, 0.85f, 1f, 1f);
			Green = new Color(0.18f, 1f, 0.32f, 1f);
			GreenCore = new Color(0.85f, 1f, 0.82f, 1f);
		}
	}
}
